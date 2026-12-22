using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TopBar.Focus;

/// <summary>One timer shared across panels, compact status and desktop notifications.</summary>
public sealed partial class FocusHub : ObservableObject, IDisposable
{
    private const int Focus = 0, ShortBreak = 1, LongBreak = 2, Custom = 3;
    private readonly TimeProvider _time;
    private readonly DispatcherTimer _pulse = new(DispatcherPriority.Normal);
    private TimeSpan _atStart;
    private long _started;
    private int _sessions;
    private bool _disposed;

    public FocusHub() : this(TimeProvider.System) { }

    internal FocusHub(TimeProvider time)
    {
        _time = time;
        _pulse.Tick += Tick;
        Reset();
    }

    public event Action<string, string>? Notification;
    public IReadOnlyList<string> Modes { get; } = ["Focus", "Coffee break", "Long break", "Custom"];
    public bool BreakReminders { get; set => SetProperty(ref field, value); } = true;
    public int Mode
    {
        get;
        set
        {
            if (IsActive || value is < Focus or > Custom || !SetProperty(ref field, value)) return;
            OnPropertyChanged(nameof(ModeLabel));
            OnPropertyChanged(nameof(IsBreak));
            Reset();
        }
    }
    public string ModeLabel => Modes[Mode];
    public bool IsBreak => Mode is ShortBreak or LongBreak;
    public bool BreakReady { get; private set => SetProperty(ref field, value); }

    [RelayCommand]
    private void BackToFocus()
    {
        if (!IsBreak || _disposed) return;
        Reset();
        Mode = Focus;
    }
    public int CustomMinutes
    {
        get;
        set
        {
            if (IsActive || !SetProperty(ref field, Math.Clamp(value, 1, 180))) return;
            if (Mode == Custom) Reset();
        }
    } = 10;

    public string Remaining { get; private set => SetProperty(ref field, value); } = "";
    public bool IsRunning { get; private set => SetProperty(ref field, value); }
    public bool IsPaused { get; private set => SetProperty(ref field, value); }
    public bool IsActive => IsRunning || IsPaused;
    public bool CanConfigure => !IsActive;
    public bool ShowEditor => Mode == Custom && CanConfigure;
    public double Progress { get; private set => SetProperty(ref field, value); }
    public string ToggleLabel => IsRunning ? "Pause" : IsPaused ? "Resume" : Progress == 1 ? "Restart" : "Start";
    public string TimerGlyph => IsRunning ? "\uE769" : "\uE768";
    public string SessionSummary => _sessions switch
    {
        0 => "No sessions yet",
        1 => "1 session done",
        _ => $"{_sessions} sessions done"
    };
    public string Status => IsPaused ? "Paused" : IsRunning ? "In progress" :
        Progress == 1 ? "Complete" : Mode is ShortBreak or LongBreak ? "Time to recharge" : "Ready to focus";

    private TimeSpan Duration => TimeSpan.FromMinutes(Mode switch
    {
        ShortBreak => 5,
        LongBreak => 15,
        Custom => CustomMinutes,
        _ => 25
    });

    [RelayCommand]
    private void Adjust(string direction) => CustomMinutes += direction == "+" ? 1 : -1;

    [RelayCommand]
    private void ToggleTimer()
    {
        if (_disposed) return;
        if (IsRunning)
        {
            Tick(this, EventArgs.Empty);
            if (!IsRunning) return;
            _atStart = TimeLeft();
            if (_atStart <= TimeSpan.Zero)
            {
                Finish();
                return;
            }
            SetState(running: false, paused: true);
            return;
        }
        if (!IsPaused) _atStart = Duration;
        BreakReady = false;
        _started = _time.GetTimestamp();
        Display(_atStart);
        SetState(running: true, paused: false);
        Schedule(_atStart);
    }

    [RelayCommand]
    private void Reset()
    {
        BreakReady = false;
        _atStart = Duration;
        Display(_atStart);
        SetState(running: false, paused: false);
    }

    private TimeSpan TimeLeft() => _atStart - _time.GetElapsedTime(_started);

    private void SetState(bool running, bool paused)
    {
        _pulse.Stop();
        IsRunning = running;
        IsPaused = paused;
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(CanConfigure));
        OnPropertyChanged(nameof(ShowEditor));
        OnPropertyChanged(nameof(ToggleLabel));
        OnPropertyChanged(nameof(TimerGlyph));
        OnPropertyChanged(nameof(Status));
    }

    // Only wake on the next displayed second. Elapsed time never depends on callback count.
    private void Schedule(TimeSpan left)
    {
        var ticks = ((left.Ticks - 1) % TimeSpan.TicksPerSecond) + 1;
        _pulse.Interval = TimeSpan.FromMilliseconds(Math.Ceiling(ticks / (double)TimeSpan.TicksPerMillisecond));
        _pulse.Start();
    }

    private void Tick(object? sender, EventArgs e) => Refresh();

    internal void Refresh()
    {
        if (!IsRunning || _disposed) return;
        var left = TimeLeft();
        if (left <= TimeSpan.Zero)
        {
            Finish();
            return;
        }
        Display(left);
        Schedule(left);
    }

    private void Display(TimeSpan left)
    {
        int seconds = (int)Math.Ceiling(left.TotalSeconds);
        Remaining = $"{seconds / 60:00}:{seconds % 60:00}";
        Progress = 1 - left / Duration;
    }

    private void Finish()
    {
        var title = ModeLabel + " complete";
        Display(TimeSpan.Zero);
        SetState(running: false, paused: false);
        var body = "Your countdown has finished.";
        if (Mode == Focus)
        {
            _sessions++;
            OnPropertyChanged(nameof(SessionSummary));
            if (BreakReminders)
            {
                Mode = _sessions % 4 == 0 ? LongBreak : ShortBreak;
                BreakReady = true;
                body = $"Take a {(int)Duration.TotalMinutes}-minute break when you're ready.";
            }
        }
        else if (Mode is ShortBreak or LongBreak)
        {
            Mode = Focus;
            body = "Ready for another focus session?";
        }
        Notification?.Invoke(title, body);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _pulse.Stop();
        _pulse.Tick -= Tick;
        StopAudio();
    }
}
