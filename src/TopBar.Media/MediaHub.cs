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
        _sessions = [];
        _pinned = null;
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

    private void PlaybackChanged(Session sender, object args) => Dispatch(() =>
    {
        if (sender == _selected) RefreshPlayback();
    });

    private void RefreshSessions()
    {
        if (_manager == null || !_visible) return;
        try
        {
            _sessions = _manager.GetSessions().ToArray();
            CanSwitch = _sessions.Length > 1;
            if (_pinned != null && !_sessions.Contains(_pinned)) _pinned = null;
            var next = _pinned ?? _manager.GetCurrentSession() ?? _sessions.FirstOrDefault();
            if (next != null && next == _selected)
            {
                RefreshPlayback();
                return;
            }

            DetachPlayer();
            if (next == null)
            {
                Hint = "Start playback in a compatible app or browser.";
                return;
            }
            _selected = next;
            HasSession = true;
            var source = next.SourceAppUserModelId;
            string friendly = System.IO.Path.GetFileName(source.Split('!')[0]).Split('_')[0];
            if (friendly.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) friendly = friendly[..^4];
            Player = string.IsNullOrWhiteSpace(friendly) ? "Media" : friendly;
            next.PlaybackInfoChanged += PlaybackChanged;
            next.TimelinePropertiesChanged += PlaybackChanged;
            next.MediaPropertiesChanged += TrackChanged;
            RefreshPlayback();
            LoadTrack(next);
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            DetachPlayer();
            Hint = "Windows could not read this player.";
        }
    }

    [RelayCommand]
    private void SwitchPlayer()
    {
        if (_sessions.Length < 2) return;
        _pinned = _sessions[(Array.IndexOf(_sessions, _selected) + 1) % _sessions.Length];
        RefreshSessions();
    }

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
            IgnoreUnavailable(() => previous.PlaybackInfoChanged -= PlaybackChanged);
            IgnoreUnavailable(() => previous.TimelinePropertiesChanged -= PlaybackChanged);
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
