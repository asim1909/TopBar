using CommunityToolkit.Mvvm.Input;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace TopBar.Focus;

public sealed partial class FocusHub
{
    private WasapiOut? _output;
    private SceneStream? _stream;

    public int Scene
    {
        get;
        set
        {
            if (value is < 0 or > 2 || !SetProperty(ref field, value)) return;
            if (_stream != null) _stream.Scene = value;
            OnPropertyChanged(nameof(SceneName));
            OnPropertyChanged(nameof(AudioStatus));
        }
    }
    public string SceneName => Scene switch { 1 => "Window rain", 2 => "Deep tide", _ => "Mellow keys" };
    public string AudioStatus => IsPlaying ? $"Playing {SceneName}" : "Choose a sound";
    public string AudioGlyph => IsPlaying ? "\uE71A" : "\uE768";
    public string AudioLabel => IsPlaying ? "Stop" : "Play";
    public bool IsPlaying
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value)) return;
            OnPropertyChanged(nameof(AudioLabel));
            OnPropertyChanged(nameof(AudioStatus));
            OnPropertyChanged(nameof(AudioGlyph));
        }
    }

    public double Volume
    {
        get;
        set
        {
            if (double.IsFinite(value) && SetProperty(ref field, Math.Clamp(value, 0, 100)) && _stream != null)
                _stream.Level = (float)(field / 100);
        }
    } = 40;

    [RelayCommand]
    private void ToggleAudio()
    {
        if (_disposed) return;
        if (IsPlaying)
        {
            StopAudio();
            return;
        }
        try
        {
            _output = new WasapiOut(AudioClientShareMode.Shared, latency: 80);
            _stream = new SceneStream { Scene = Scene, Level = (float)(Volume / 100) };
            _output.PlaybackStopped += PlaybackStopped;
            _output.Init(_stream.ToWaveProvider());
            _output.Play();
            IsPlaying = true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            StopAudio();
            Notification?.Invoke("Audio unavailable", "Check your output device and press Play again.");
        }
    }

    private void PlaybackStopped(object? sender, StoppedEventArgs e)
    {
        _pulse.Dispatcher.InvokeAsync(() =>
        {
            if (_disposed || !ReferenceEquals(sender, _output)) return;
            StopAudio();
            if (e.Exception != null)
                Notification?.Invoke("Playback interrupted", "Check your output device and press Play again.");
        });
    }

    private void StopAudio()
    {
        var player = _output;
        _output = null;
        _stream = null;
        IsPlaying = false;
        if (player == null) return;
        player.PlaybackStopped -= PlaybackStopped;
        try { player.Dispose(); }
        catch (System.Runtime.InteropServices.COMException) { /* The output endpoint was removed. */ }
    }
}
