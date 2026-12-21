using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace TopBar.Media;

public sealed partial class MediaHub
{
    private MMDeviceEnumerator? _audio;
    private MMDevice? _speakers;
    private MMDevice? _microphone;
    private DeviceChangeListener? _deviceListener;
    private double _volume;
    private int _deviceChanged;

    public bool HasOutput { get; private set => SetProperty(ref field, value); }
    public bool HasMicrophone { get; private set => SetProperty(ref field, value); }
    public string OutputName { get; private set => SetProperty(ref field, value); } = "No audio output";
    public string InputName { get; private set => SetProperty(ref field, value); } = "No communications microphone";
    public string InputAction { get; private set => SetProperty(ref field, value); } = "Unavailable";
    public bool IsMuted { get; private set => SetProperty(ref field, value); }
    public string DeviceMessage { get; private set => SetProperty(ref field, value); } = "";

    public double Volume
    {
        get => _volume;
        set
        {
            if (_speakers == null || !double.IsFinite(value)) return;
            double next = Math.Clamp(Math.Round(value), 0, 100);
            if (next == _volume) return;
            try
            {
                _speakers.AudioEndpointVolume.MasterVolumeLevelScalar = (float)(next / 100);
                SetProperty(ref _volume, next);
                DeviceMessage = "";
            }
            catch (Exception e) when (IsDeviceError(e)) { QueueDeviceRefresh(); }
        }
    }

    public void AdjustVolume(int deltaPercent) => Volume += deltaPercent;

    private void ConnectAudio()
    {
        if (_audio != null || !_visible || _disposed) return;
        try
        {
            _audio = new MMDeviceEnumerator();
            _deviceListener = new DeviceChangeListener(QueueDeviceRefresh);
            _audio.RegisterEndpointNotificationCallback(_deviceListener);
            RefreshDevices();
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            DeviceMessage = "Audio service unavailable.";
            DisconnectAudio();
        }
    }

    // Core Audio issues callbacks from its own threads. Always return immediately.
    private void QueueDeviceRefresh()
    {
        if (Interlocked.Exchange(ref _deviceChanged, 1) != 0) return;
        _ui.InvokeAsync(() =>
        {
            Interlocked.Exchange(ref _deviceChanged, 0);
            if (_visible && !_disposed) RefreshDevices();
        });
    }

    private void RefreshDevices()
    {
        if (_audio == null) return;
        ReleaseEndpoints();
        try
        {
            _speakers = _audio.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            _speakers.AudioEndpointVolume.OnVolumeNotification += VolumeChanged;
            OutputName = _speakers.FriendlyName;
            ReadOutput();
        }
        catch (Exception e) when (IsDeviceError(e)) { HasOutput = false; }
        try
        {
            _microphone = _audio.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);
            _microphone.AudioEndpointVolume.OnVolumeNotification += MicrophoneChanged;
            InputName = _microphone.FriendlyName;
            ReadMicrophone();
        }
        catch (Exception e) when (IsDeviceError(e)) { HasMicrophone = false; }
    }

    private void VolumeChanged(AudioVolumeNotificationData _) => Dispatch(ReadOutput);
    private void MicrophoneChanged(AudioVolumeNotificationData _) => Dispatch(ReadMicrophone);

    private void ReadOutput()
    {
        if (_speakers == null) return;
        try
        {
            var endpoint = _speakers.AudioEndpointVolume;
            SetProperty(ref _volume, Math.Round(endpoint.MasterVolumeLevelScalar * 100), nameof(Volume));
            IsMuted = endpoint.Mute;
            HasOutput = true;
        }
        catch (Exception e) when (IsDeviceError(e)) { HasOutput = false; }
    }

    private void ReadMicrophone()
    {
        if (_microphone == null) return;
        try
        {
            InputAction = _microphone.AudioEndpointVolume.Mute ? "Unmute mic" : "Mute mic";
            HasMicrophone = true;
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            HasMicrophone = false;
            InputAction = "Unavailable";
        }
    }

    [RelayCommand]
    private void MuteOutput()
    {
        if (_speakers == null || !HasOutput) return;
        try
        {
            var endpoint = _speakers.AudioEndpointVolume;
            endpoint.Mute = !endpoint.Mute;
            ReadOutput();
            DeviceMessage = "";
        }
        catch (Exception e) when (IsDeviceError(e)) { DeviceMessage = "Cannot mute this output."; }
    }

    [RelayCommand]
    private void MuteMicrophone()
    {
        if (_microphone == null || !HasMicrophone) return;
        try
        {
            var endpoint = _microphone.AudioEndpointVolume;
            // Mute is endpoint-wide. No recording client or capture stream is created.
            endpoint.Mute = !endpoint.Mute;
            ReadMicrophone();
            DeviceMessage = "";
        }
        catch (Exception e) when (IsDeviceError(e)) { DeviceMessage = "Cannot change microphone mute."; }
    }

    [RelayCommand]
    private void OpenSettings(string page)
    {
        string uri = page switch
        {
            "display" => "ms-settings:display",
            "bluetooth" => "ms-settings:bluetooth",
            _ => "ms-settings:sound"
        };
        try
        {
            using var settings = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            DeviceMessage = "";
        }
        catch (Exception e) when (IsDeviceError(e)) { DeviceMessage = "Cannot open Windows Settings."; }
    }

    private void ReleaseEndpoints()
    {
        if (_speakers is { } output)
        {
            IgnoreUnavailable(() => output.AudioEndpointVolume.OnVolumeNotification -= VolumeChanged);
            IgnoreUnavailable(output.Dispose);
            _speakers = null;
        }
        if (_microphone is { } input)
        {
            IgnoreUnavailable(() => input.AudioEndpointVolume.OnVolumeNotification -= MicrophoneChanged);
            IgnoreUnavailable(input.Dispose);
            _microphone = null;
        }
        HasOutput = HasMicrophone = false;
        InputAction = "Unavailable";
        InputName = "No communications microphone";
        OutputName = "No audio output";
    }

    private void DisconnectAudio()
    {
        if (_deviceListener != null && _audio != null)
            IgnoreUnavailable(() => _audio.UnregisterEndpointNotificationCallback(_deviceListener));
        _deviceListener = null;
        ReleaseEndpoints();
        if (_audio != null) IgnoreUnavailable(_audio.Dispose);
        _audio = null;
    }

    private sealed class DeviceChangeListener(Action update) : IMMNotificationClient
    {
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string deviceId) => update();
        public void OnDeviceStateChanged(string deviceId, DeviceState newState) => update();
        public void OnDeviceRemoved(string deviceId) => update();
        public void OnDeviceAdded(string deviceId) => update();
        public void OnPropertyValueChanged(string deviceId, PropertyKey key) { }
    }
}
