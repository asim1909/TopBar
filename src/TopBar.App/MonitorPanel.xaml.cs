using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using TopBar.Infrastructure;

namespace TopBar.App;

public partial class MonitorPanel : UserControl
{
    private readonly TimeSpan _interval;
    private CancellationTokenSource? _session;
    private bool _pulsing;

    public MonitorPanel(int refreshSeconds)
    {
        InitializeComponent();
        _interval = TimeSpan.FromSeconds(Math.Clamp(refreshSeconds, 1, 60));
        RefreshLabel.Text = $"Updates every {_interval.TotalSeconds:0} s";
        Loaded += (_, _) => Reconcile();
        Unloaded += (_, _) => Stop();
        IsVisibleChanged += (_, _) => Reconcile();
    }

    private void Stop()
    {
        _session?.Cancel();
        _session = null;
        SetPulse(false);
    }

    private async void Reconcile()
    {
        if (!IsLoaded || !IsVisible)
        {
            Stop();
            return;
        }
        if (_session != null) return;

        using var session = new CancellationTokenSource();
        _session = session;
        var token = session.Token;
        var meter = new Measurements();
        var cpu = new Queue<double>();
        var memory = new Queue<double>();
        Display(new Usage(null, null, null, null), null, cpu, memory);
        using var timer = new PeriodicTimer(_interval);
        try
        {
            do
            {
                var result = await Task.Run(() => (Usage: meter.Sample(), Power: Measurements.BatteryStatus()), token);
                token.ThrowIfCancellationRequested();
                Display(result.Usage, result.Power, cpu, memory);
            }
            while (await timer.WaitForNextTickAsync(token));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            if (token.IsCancellationRequested) return;
            LocalLog.Error("monitor", error);
            Display(new Usage(null, null, null, null), null, cpu, memory);
        }
        finally
        {
            if (ReferenceEquals(session, _session)) _session = null;
        }
    }

    private void Display(Usage usage, Battery? battery, Queue<double> cpu, Queue<double> memory)
    {
        Draw(cpu, usage.Cpu, CpuValue, CpuLine, CpuFill);
        Draw(memory, usage.Memory, RamValue, RamLine, RamFill);
        DownValue.Text = Speed(usage.Down);
        UpValue.Text = Speed(usage.Up);
        Power.Visibility = battery == null ? Visibility.Collapsed : Visibility.Visible;
        SetPulse(battery?.Charging == true && SystemParameters.ClientAreaAnimation);
        if (battery == null) return;
        Charge.Width = 18 * battery.Percent / 100d;
        var state = battery.Charging ? "Charging" : battery.PluggedIn ? "Plugged in" : "On battery";
        PowerLabel.Text = $"{battery.Percent}%  ·  {state}";
    }

    private void SetPulse(bool active)
    {
        if (active == _pulsing) return;
        _pulsing = active;
        Charge.BeginAnimation(OpacityProperty, active
            ? new DoubleAnimation(1, .45, TimeSpan.FromMilliseconds(1100))
                { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }
            : null);
    }

    private static string Speed(double? bytesPerSecond)
    {
        if (bytesPerSecond is not { } speed) return "—";
        ReadOnlySpan<string> units = ["B/s", "KB/s", "MB/s", "GB/s", "TB/s"];
        int index = 0;
        while (speed >= 1000 && index < units.Length - 1)
        {
            index++;
            speed /= 1000;
        }
        return $"{speed:0.#} {units[index]}";
    }

    private static void Draw(Queue<double> samples, double? current, TextBlock label, Polyline line, Polygon fill)
    {
        const int capacity = 34;
        label.Text = current.HasValue ? $"{current:0}%" : "—";
        if (current is { } value)
        {
            if (samples.Count == capacity) samples.Dequeue();
            samples.Enqueue(value);
        }
        else samples.Clear();

        // Keep a fixed x scale. Empty time slots are genuinely empty.
        var points = new PointCollection();
        double start = 178 - (samples.Count - 1) * 176d / (capacity - 1);
        foreach (var sample in samples)
            points.Add(new Point(start + points.Count * 176d / (capacity - 1), 46 - sample * .44));
        line.Points = points;
        var area = points.Clone();
        if (area.Count != 0)
        {
            area.Add(new Point(178, 46));
            area.Add(new Point(start, 46));
        }
        fill.Points = area;
    }
}
