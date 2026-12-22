using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.Media.Control;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace TopBar.Media;

/// <summary>One instance belongs to the UI dispatcher and feeds the player, quick panel and pill.</summary>
public sealed partial class MediaHub : ObservableObject, IDisposable
{
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly DispatcherTimer _ticker = new() { Interval = TimeSpan.FromSeconds(1) };
    private Manager? _manager;
    private Session? _selected;
    private Session? _pinned;
    private Session[] _sessions = [];
    private CancellationTokenSource? _trackLoad;
    private GlobalSystemMediaTransportControlsSessionTimelineProperties? _timeline;
    private double _rate = 1;
    private bool _visible = true;
    private bool _panelVisible;
    private bool _mediaEnabled = true;
    private bool _connecting;
    private bool _disposed;

    public MediaHub()
    {
        _ticker.Tick += (_, _) => UpdateTime();
        // Defer device discovery until the first render.
        _ui.InvokeAsync(Initialize, DispatcherPriority.Background);
    }

    public string Title { get; private set => SetProperty(ref field, value); } = "";
    public string Artist { get; private set => SetProperty(ref field, value); } = "";
    public string Player { get; private set => SetProperty(ref field, value); } = "Media";
    public string Hint { get; private set => SetProperty(ref field, value); } = "Looking for media…";
    public ImageSource? Artwork { get; private set => SetProperty(ref field, value); }
    public bool IsPlaying { get; private set => SetProperty(ref field, value); }
    public bool HasSession { get; private set => SetProperty(ref field, value); }
    public string SourceMode { get; private set => SetProperty(ref field, value); } = "Auto";
    public bool CanSwitch { get; private set => SetProperty(ref field, value); }
    public bool CanToggle { get; private set => SetProperty(ref field, value); }
    public bool CanSkip { get; private set => SetProperty(ref field, value); }
    public bool CanGoBack { get; private set => SetProperty(ref field, value); }
    public double Progress { get; private set => SetProperty(ref field, value); }
    public bool HasTimeline { get; private set => SetProperty(ref field, value); }
    public string Elapsed { get; private set => SetProperty(ref field, value); } = "";
    public string Duration { get; private set => SetProperty(ref field, value); } = "";

    private void Initialize()
    {
        if (_disposed) return;
        if (_visible) ConnectAudio();
        ConnectPlayer();
    }

    public void SetMediaEnabled(bool enabled)
    {
        if (_disposed || enabled == _mediaEnabled) return;
        _mediaEnabled = enabled;
        if (_mediaEnabled) ConnectPlayer();
        else DisconnectPlayer();
    }

    private void DisconnectPlayer()
    {
        DetachPlayer();
        ObserveSessions([]);
        _pinned = null;
        SourceMode = "Auto";
        CanSwitch = false;
        if (_manager is { } manager)
        {
            IgnoreUnavailable(() => manager.SessionsChanged -= SessionsChanged);
            IgnoreUnavailable(() => manager.CurrentSessionChanged -= SessionsChanged);
        }
        _manager = null;
    }

    private async void ConnectPlayer()
    {
        if (_disposed || !_visible || !_mediaEnabled || _connecting || _manager != null) return;
        _connecting = true;
        try
        {
            var manager = await Manager.RequestAsync().AsTask(_lifetime.Token);
            if (_disposed || !_mediaEnabled || !_visible) return;
            _manager = manager;
            manager.SessionsChanged += SessionsChanged;
            manager.CurrentSessionChanged += SessionsChanged;
            if (_visible) RefreshSessions();
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            if (!_disposed) Hint = "Windows media access is unavailable.";
        }
        finally { _connecting = false; }
    }

    public void SetVisible(bool visible)
    {
        if (_disposed || _visible == visible) return;
        _visible = visible;
        if (visible)
        {
            ConnectAudio();
            ConnectPlayer();
            RefreshSessions();
        }
        else
        {
            DisconnectAudio();
            DisconnectPlayer();
            _ticker.Stop();
        }
    }

    internal void ShowPlayer(bool visible)
    {
        _panelVisible = visible;
        UpdateTime();
    }

    private void Dispatch(Action revised)
    {
        if (_ui.HasShutdownStarted) return;
        _ui.InvokeAsync(() =>
        {
            if (!_disposed && _visible) revised();
        }, DispatcherPriority.Background);
    }

    private void SessionsChanged(Manager sender, object args) => Dispatch(RefreshSessions);
    private void TrackChanged(Session sender, object args) => Dispatch(() =>
    {
        if (sender == _selected) LoadTrack(sender);
    });

    private void TimelineChanged(Session sender, object args) => Dispatch(() =>
    {
        if (sender == _selected) RefreshPlayback();
    });

    private void PlaybackChanged(Session sender, object args) => Dispatch(() =>
    {
        if (_sessions.Contains(sender)) RoutePlayer();
    });

    // Listen to every player, including paused sessions. A browser may start playing
    // without Windows changing its current session, or while another app is pinned.
    private void ObserveSessions(Session[] next)
    {
        foreach (var previous in _sessions.Except(next))
            IgnoreUnavailable(() => previous.PlaybackInfoChanged -= PlaybackChanged);
        foreach (var added in next.Except(_sessions))
            IgnoreUnavailable(() => added.PlaybackInfoChanged += PlaybackChanged);
        _sessions = next;
    }

    private void RefreshSessions()
    {
        if (_manager == null || !_visible || !_mediaEnabled) return;
        try
        {
            ObserveSessions(_manager.GetSessions().ToArray());
            RoutePlayer();
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            ObserveSessions([]);
            DetachPlayer();
            _pinned = null;
            SourceMode = "Auto";
            CanSwitch = false;
            Hint = "Windows could not list the players.";
        }
    }

    private void RoutePlayer()
    {
        if (_manager == null || !_visible || !_mediaEnabled) return;
        CanSwitch = _sessions.Length != 0;
        int pin = Array.IndexOf(_sessions, _pinned);
        if (pin < 0) _pinned = null;
        SourceMode = pin < 0 ? "Auto" : "Pinned";
        int current = -1;
        try { current = Array.IndexOf(_sessions, _manager.GetCurrentSession()); }
        catch (Exception e) when (IsDeviceError(e)) { /* Keep the other available players. */ }
        int choice = PlayerRouting.Choose(_sessions.Select(Playing).ToArray(), pin, current,
            Array.IndexOf(_sessions, _selected));
        if (choice < 0)
        {
            DetachPlayer();
            Hint = "Play a song in Spotify, YouTube Music or a browser that shares media with Windows.";
            return;
        }

        Session next = _sessions[choice];
        if (next == _selected)
        {
            RefreshPlayback();
            return;
        }

        DetachPlayer();
        _selected = next;
        Player = PlayerName(next);
        HasSession = true;
        Hint = "Reading track details…";
        IgnoreUnavailable(() => next.TimelinePropertiesChanged += TimelineChanged);
        IgnoreUnavailable(() => next.MediaPropertiesChanged += TrackChanged);
        RefreshPlayback();
        LoadTrack(next);
    }

    private static bool Playing(Session session)
    {
        try { return session.GetPlaybackInfo()?.PlaybackStatus == Status.Playing; }
        catch (Exception e) when (IsDeviceError(e)) { return false; }
    }

    private static string PlayerName(Session session)
    {
        try { return PlayerRouting.Name(session.SourceAppUserModelId); }
        catch (Exception e) when (IsDeviceError(e)) { return "Media player"; }
    }

    internal IEnumerable<SourceChoice> Sources()
    {
        yield return new SourceChoice(null, "Auto · Follow playback", _pinned == null);
        var names = _sessions.Select(PlayerName).ToArray();
        for (int i = 0; i < _sessions.Length; i++)
        {
            var name = names[i];
            if (names.Count(n => n == name) > 1)
                name += $" ({names.Take(i + 1).Count(n => n == name)})";
            if (Playing(_sessions[i])) name += " · Playing";
            yield return new SourceChoice(_sessions[i], name, _sessions[i] == _pinned);
        }
    }

    internal void SelectSource(SourceChoice choice)
    {
        if (_disposed || !_visible || !_mediaEnabled) return;
        // The source might have closed while the menu was open.
        _pinned = choice.Session != null && _sessions.Contains(choice.Session) ? choice.Session : null;
        RoutePlayer();
    }

    internal sealed record SourceChoice(Session? Session, string Label, bool Selected);

    private async void LoadTrack(Session player)
    {
        _trackLoad?.Cancel();
        using var request = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _trackLoad = request;
        bool metadataLoaded = false;
        try
        {
            var track = await player.TryGetMediaPropertiesAsync().AsTask(request.Token);
            if (request.IsCancellationRequested || player != _selected) return;
            Title = track.Title?.Trim() ?? "";
            Artist = track.Artist?.Trim() ?? "";
            Hint = Title.Length == 0 ? "This player does not share a title." : "";
            Artwork = null;
            metadataLoaded = true;
            if (track.Thumbnail == null) return;
            var cover = await CoverReader.ReadAsync(track.Thumbnail, request.Token);
            if (!request.IsCancellationRequested && player == _selected)
                Artwork = cover;
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            if (!request.IsCancellationRequested && player == _selected && !metadataLoaded)
            {
                Artist = Title = "";
                Artwork = null;
                Hint = "Track details unavailable.";
            }
        }
        finally
        {
            if (_trackLoad == request) _trackLoad = null;
        }
    }

    private void RefreshPlayback()
    {
        if (_selected == null) return;
        try
        {
            var playback = _selected.GetPlaybackInfo();
            var controls = playback.Controls;
            IsPlaying = playback.PlaybackStatus == Status.Playing;
            CanToggle = controls.IsPlayPauseToggleEnabled ||
                (IsPlaying ? controls.IsPauseEnabled : controls.IsPlayEnabled);
            CanSkip = controls.IsNextEnabled;
            CanGoBack = controls.IsPreviousEnabled;
            _rate = playback.PlaybackRate ?? 1;
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            IsPlaying = CanToggle = CanSkip = CanGoBack = false;
        }
        try { _timeline = _selected.GetTimelineProperties(); }
        catch (Exception e) when (IsDeviceError(e)) { _timeline = null; }
        UpdateTime();
    }

    private void UpdateTime()
    {
        PlaybackPosition? projection = _panelVisible && _visible && !_disposed && _timeline is { } line
            ? PlaybackPosition.At(line.StartTime, line.EndTime, line.Position, line.LastUpdatedTime,
                DateTimeOffset.UtcNow, _rate, IsPlaying)
            : null;
        _ticker.IsEnabled = projection.HasValue && IsPlaying;
        HasTimeline = projection.HasValue;
        Progress = projection?.Fraction ?? 0;
        Elapsed = projection?.Elapsed ?? "";
        Duration = projection?.Duration ?? "";
    }

    [RelayCommand]
    private async Task Transport(string action)
    {
        if (_selected is not { } player || _disposed) return;
        try
        {
            var operation = action switch
            {
                "Next" => player.TrySkipNextAsync(),
                "Previous" => player.TrySkipPreviousAsync(),
                _ when player.GetPlaybackInfo().Controls.IsPlayPauseToggleEnabled => player.TryTogglePlayPauseAsync(),
                _ => IsPlaying ? player.TryPauseAsync() : player.TryPlayAsync()
            };
            bool accepted = await operation.AsTask(_lifetime.Token);
            if (_selected != player) return;
            Hint = accepted ? "" : "The player declined this action.";
            RefreshPlayback();
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            if (!_disposed && _selected == player) Hint = "Player unavailable.";
        }
    }

    private void DetachPlayer()
    {
        _trackLoad?.Cancel();
        if (_selected is { } previous)
        {
            IgnoreUnavailable(() => previous.TimelinePropertiesChanged -= TimelineChanged);
            IgnoreUnavailable(() => previous.MediaPropertiesChanged -= TrackChanged);
        }
        _selected = null;
        _timeline = null;
        Artwork = null;
        Player = "Media";
        Artist = Title = "";
        IsPlaying = HasSession = CanSkip = CanToggle = CanGoBack = false;
        UpdateTime();
    }

    // WinRT and driver HRESULTs project to multiple managed exception types.
    private static bool IsDeviceError(Exception e) =>
        e is not (OutOfMemoryException or AccessViolationException or StackOverflowException);

    private static void IgnoreUnavailable(Action cleanup)
    {
        try { cleanup(); }
        catch (Exception e) when (IsDeviceError(e)) { }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lifetime.Cancel();
        _ticker.Stop();
        DisconnectAudio();
        DisconnectPlayer();
        _lifetime.Dispose();
    }
}
