using System.Management;

namespace TopBar.Media;

public sealed partial class MediaHub
{
    private readonly SemaphoreSlim _monitorLock = new(1);
    private double _brightness;
    private string? _monitorName;
    private int _brightnessRevision;

    public bool HasBrightness { get; private set => SetProperty(ref field, value); }
    public string DisplayHint { get; private set => SetProperty(ref field, value); } = "Checking brightness…";

    public double Brightness
    {
        get => _brightness;
        set
        {
            if (!HasBrightness || _monitorName == null || !double.IsFinite(value)) return;
            double next = Math.Clamp(Math.Round(value), 0, 100);
            if (SetProperty(ref _brightness, next))
                WriteBrightness(_monitorName, (byte)next, ++_brightnessRevision);
        }
    }

    internal async void RefreshDisplay()
    {
        if (_disposed) return;
        int revision = _brightnessRevision;
        var token = _lifetime.Token;
        try
        {
            await _monitorLock.WaitAsync(token);
            (string name, byte level)? display;
            try { display = await Task.Run(ReadPanel, token); }
            finally { _monitorLock.Release(); }
            if (_disposed || revision != _brightnessRevision) return;
            _monitorName = display?.name;
            HasBrightness = display.HasValue;
            DisplayHint = HasBrightness ? "Brightness" : "Adjust brightness in Display settings";
            if (display.HasValue)
                SetProperty(ref _brightness, display.Value.level, nameof(Brightness));
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            if (_disposed || revision != _brightnessRevision) return;
            HasBrightness = false;
            DisplayHint = "Adjust brightness in Display settings";
        }
    }

    private async void WriteBrightness(string monitor, byte level, int revision)
    {
        var token = _lifetime.Token;
        try
        {
            // A drag may emit many values. Only write the last one to the driver.
            await Task.Delay(160, token);
            if (revision != _brightnessRevision) return;
            await _monitorLock.WaitAsync(token);
            try
            {
                if (revision != _brightnessRevision) return;
                bool accepted = await Task.Run(() => SetPanel(monitor, level), token);
                if (!accepted) throw new InvalidOperationException("Display rejected brightness.");
            }
            finally { _monitorLock.Release(); }
            if (!_disposed && revision == _brightnessRevision) RefreshDisplay();
        }
        catch (Exception e) when (IsDeviceError(e))
        {
            if (_disposed || revision != _brightnessRevision) return;
            HasBrightness = false;
            DisplayHint = "Use Display settings to adjust brightness";
        }
    }

    private static ManagementObjectSearcher Query(string name) => new(
        new ManagementScope(@"\\.\root\wmi"),
        new ObjectQuery($"SELECT * FROM {name} WHERE Active = TRUE"),
        new EnumerationOptions { Timeout = TimeSpan.FromSeconds(3), ReturnImmediately = true });

    private static (string, byte)? ReadPanel()
    {
        using var query = Query("WmiMonitorBrightness");
        using var panels = query.Get();
        foreach (ManagementObject panel in panels)
        {
            using (panel)
                if (panel["InstanceName"] is string name && panel["CurrentBrightness"] is byte level)
                    return (name, level);
        }
        return null;
    }

    private static bool SetPanel(string monitor, byte level)
    {
        using var query = Query("WmiMonitorBrightnessMethods");
        using var methods = query.Get();
        foreach (ManagementObject method in methods)
        {
            using (method)
            {
                if (!string.Equals(method["InstanceName"] as string, monitor, StringComparison.OrdinalIgnoreCase))
                    continue;
                return method.InvokeMethod("WmiSetBrightness", [0u, level]) is uint result && result == 0;
            }
        }
        return false;
    }
}
