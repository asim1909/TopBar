using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TopBar.Core;
using TopBar.Focus;
using TopBar.Infrastructure;
using TopBar.Media;
using TopBar.Productivity;

namespace TopBar.App;

public partial class BarWindow
{
    private readonly FocusHub _focus = new();
    private readonly MediaHub _media = new();
    private readonly ProductivityHub _productivity = new();
    private readonly DispatcherTimer _noticeTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly DispatcherTimer _fullscreen = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _powerPoll = new() { Interval = TimeSpan.FromMinutes(1) };
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly Dictionary<Widget, FeedbackButton> _navigation = [];
    private readonly Dictionary<Widget, UserControl> _panels = [];
    private Widget _selected = Widget.Today;
    private Activity? _lead;
    private (string Title, string Text)? _notice;
    private Battery? _battery;
    private bool _dragging;
    private bool _disposed;
    private BarState? _painted;
    private static readonly string[] Labels = ["Today", "Focus", "Soundscapes", "Media", "File shelf", "Clipboard", "Performance", "Quick controls"];
    private static readonly string[] Icons = ["\uE787", "\uE916", "\uEC4F", "\uE8D6", "\uE8B7", "\uE77F", "\uE9D9", "\uE9E9"];

    private void ConnectPanels()
    {
        _focus.Notification += Notify;
        _focus.PropertyChanged += UpdateActivity;
        _media.PropertyChanged += UpdateActivity;
        _productivity.PropertyChanged += UpdateActivity;
        _fullscreen.Tick += (_, _) => EvaluateVisibility();
        _powerPoll.Tick += (_, _) => ReadPower();
        _noticeTimer.Tick += (_, _) => ClearNotice();
        _resumeTimeout.Tick += (_, _) =>
        {
            _resumeTimeout.Stop();
            _keepPlayer = false;
            RefreshActivity();
        };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            if (!_editing && !Options.IsOpen && !Shell.IsMouseOver &&
                _bar.State == BarState.Idle && _notice == null && _lead == null && !_dragging)
                _bar.Hide();
        };
        ReadPower();
    }

    private void BuildNavigation()
    {
        Navigation.Children.Clear();
        _navigation.Clear();
        _panels.Remove(Widget.System);
        foreach (var page in _settings.Order.Except(_settings.Disabled))
        {
            var button = new FeedbackButton
            {
                Content = Icons[(int)page], ToolTip = Labels[(int)page],
                Style = (Style)FindResource("Action"), FontSize = 16, Width = 38,
                Margin = new Thickness(0,0,5,0), Tag = page, Name = page + "Tab"
            };
            AutomationProperties.SetName(button, Labels[(int)page]);
            ToolTipService.SetInitialShowDelay(button, 300);
            button.Click += (_, _) => SelectPage(page);
            Navigation.Children.Add(button);
            _navigation.Add(page, button);
        }
        SelectPage(_navigation.ContainsKey(_selected) ? _selected : Widget.Today, false);
    }

    private UserControl MakePanel(Widget page) => page switch
    {
        Widget.Focus => new FocusPanel { DataContext = _focus },
        Widget.Sound => new SoundPanel { DataContext = _focus },
        Widget.Media => new MediaPanel { DataContext = _media },
        Widget.Quick => new QuickPanel { DataContext = _media },
        Widget.Files => new FilesPanel { DataContext = _productivity },
        Widget.Clipboard => new ClipboardPanel { DataContext = _productivity },
        Widget.System => new MonitorPanel(_settings.RefreshSeconds),
        _ => throw new ArgumentOutOfRangeException(nameof(page))
    };

    private void SelectPage(Widget page, bool animate = true)
    {
        if (!_navigation.ContainsKey(page)) page = Widget.Today;
        _selected = page;
        foreach (var (id, button) in _navigation)
        {
            button.SetResourceReference(ForegroundProperty, page == id ? "Accent" : "Muted");
            if (id == page) button.SetResourceReference(BackgroundProperty, "Inset");
            else button.Background = Brushes.Transparent;
            AutomationProperties.SetItemStatus(button, id == page ? "Selected" : "");
        }
        var home = page == Widget.Today;
        Today.Visibility = home ? Visibility.Visible : Visibility.Collapsed;
        Panel.Visibility = home ? Visibility.Collapsed : Visibility.Visible;
        if (!home)
        {
            if (!_panels.TryGetValue(page, out var view)) _panels.Add(page, view = MakePanel(page));
            Panel.Content = view;
        }
        if (animate && MotionEnabled)
            (home ? (FrameworkElement)Today : Panel).BeginAnimation(OpacityProperty,
                new DoubleAnimation(.15, 1, TimeSpan.FromMilliseconds(180 / _settings.Speed))
                { EasingFunction = new CubicEase(), FillBehavior = FillBehavior.Stop });
    }

    private void UpdateActivity(object? sender, PropertyChangedEventArgs e)
    {
        if (sender == _focus && e.PropertyName is not (nameof(FocusHub.IsActive) or nameof(FocusHub.Progress)
            or nameof(FocusHub.IsBreak) or nameof(FocusHub.BreakReady)
            or nameof(FocusHub.SceneName) or nameof(FocusHub.IsPlaying))) return;
        if (sender == _media && e.PropertyName is not (nameof(MediaHub.IsPlaying) or nameof(MediaHub.Title)
            or nameof(MediaHub.Player) or nameof(MediaHub.Artist) or nameof(MediaHub.Artwork) or nameof(MediaHub.HasSession)
            or nameof(MediaHub.CanToggle) or nameof(MediaHub.CanSkip) or nameof(MediaHub.CanGoBack))) return;
        if (sender == _productivity && e.PropertyName != nameof(ProductivityHub.FileCount)) return;
        RefreshActivity();
    }

    private void RefreshActivity()
    {
        if (_disposed) return;
        var active = new List<Activity>();
        if (_focus.IsActive || _focus.BreakReady)
        {
            var label = _focus.BreakReady ? "Start break" : _focus.IsPaused ? "Paused" : _focus.ModeLabel;
            active.Add(new(Widget.Focus, _focus.Remaining, label, 3, _focus.Progress));
        }
        if (!_media.HasSession || _media.IsPlaying)
        {
            _keepPlayer = false;
            _resumeTimeout.Stop();
        }
        if (ShowDesktopMusic)
            active.Add(new(Widget.Media, SongName, SongByline, _media.IsPlaying ? 2 : 1));
        if (_focus.IsPlaying)
            active.Add(new(Widget.Sound, _focus.SceneName, "Soundscape", 2));
        if (_productivity.FileCount > 0)
            active.Add(new(Widget.Files, "File shelf", $"{_productivity.FileCount} saved", 1));
        _lead = Activities.Lead(active, _settings.Order.Except(_settings.Disabled).ToList());
        bool show = _notice != null || _lead != null;
        Live.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        Peek.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        LiveTitle.Text = _notice?.Title ?? _lead?.Heading ?? "";
        LiveDetail.Text = _notice?.Text ?? _lead?.Detail ?? "";
        var artwork = _notice == null && _lead?.Page == Widget.Media ? _media.Artwork : null;
        Thumb.Source = artwork;
        LiveIcon.Text = artwork != null ? "" : _notice != null ? "\uE7F4" : Icons[(int)(_lead?.Page ?? Widget.Today)];
        LiveProgress.Width = _notice == null ? Math.Clamp(_lead?.Progress ?? 0, 0, 1) * 204 : 0;
        UpdateTransport(_notice == null ? _lead : null);
        PrimaryAction.Visibility = _lead != null || _navigation.ContainsKey(Widget.Focus) ? Visibility.Visible : Visibility.Hidden;
        PrimaryAction.Content = _lead == null ? "Start a focus session" : $"Open {Labels[(int)_lead.Page]}";
        foreach (var (page, button) in _navigation)
            if (page != _selected)
                button.SetResourceReference(ForegroundProperty, active.Any(a => a.Page == page) ? "Accent" : "Muted");
        RenderState();
    }

    private void RenderState()
    {
        var state = _bar.State;
        if (state == BarState.Hidden) return;
        CompactLayer.IsHitTestVisible = state != BarState.Expanded && !_dragging;
        var visual = _dragging ? BarState.Expanded :
            state == BarState.Idle && (_notice != null || _lead != null) ? BarState.Compact : state;
        if (_painted != visual)
        {
            _motion.Show(visual);
            _painted = visual;
        }
        Notice.Visibility = _notice != null && state == BarState.Expanded ? Visibility.Visible : Visibility.Collapsed;
        if (_settings.AutoHide && state == BarState.Idle && !_hideTimer.IsEnabled && _notice == null && _lead == null)
            _hideTimer.Start();
    }

    private void StartActivity(object sender, RoutedEventArgs e)
    {
        SelectPage(_lead?.Page ?? Widget.Focus);
        if (_lead == null && _selected == Widget.Focus)
        {
            _focus.Mode = 0;
            _focus.ToggleTimerCommand.Execute(null);
        }
    }

    private void Notify(string title, string body)
    {
        if (_disposed) return;
        _notice = (title, body);
        NoticeHeading.Text = title;
        NoticeText.Text = body;
        _noticeTimer.Stop();
        _noticeTimer.Start();
        RefreshActivity();
    }

    private void DismissNotice(object sender, System.Windows.Input.MouseButtonEventArgs e) => ClearNotice();

    private void ClearNotice()
    {
        _notice = null;
        _noticeTimer.Stop();
        RefreshActivity();
    }

    private void ReadPower()
    {
        var previous = _battery;
        _battery = Measurements.BatteryStatus();
        _powerPoll.IsEnabled = IsVisible && _battery != null;
        BatteryText.Text = _battery is not { } b ? "" : $"{(b.Charging ? "⚡ " : "")}{b.Percent}%";
        if (previous != null && _battery is { } battery)
        {
            if (battery.PluggedIn != previous.PluggedIn)
                Notify(battery.PluggedIn ? "Power connected" : "On battery", $"{battery.Percent}% remaining");
            else if (!battery.PluggedIn && battery.Percent <= 15 && previous.Percent > 15)
                Notify("Low battery", $"{battery.Percent}% remaining");
        }
    }

    private void EvaluateVisibility()
    {
        if (_disposed || _editing || _bar.State == BarState.Hidden) return;
        var hide = _settings.HideFullscreen && !IsActive && Desktop.CoversDisplay(_settings.Display);
        if (hide && IsVisible) Hide();
        else if (!hide && !IsVisible && IsLoaded) Show();
    }

    private void Wheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if ((_bar.State == BarState.Expanded && _selected is Widget.Quick or Widget.Media)
            || (_bar.State != BarState.Expanded && (_transportPage == Widget.Media ||
                _companionPage == Widget.Media && Companion.IsMouseOver)))
        {
            _media.AdjustVolume(Math.Sign(e.Delta) * 2);
            e.Handled = true;
        }
    }

    private void DragOverBar(object sender, DragEventArgs e)
    {
        if (!_navigation.ContainsKey(Widget.Files) || !e.Data.GetDataPresent(DataFormats.FileDrop) ||
            (e.AllowedEffects & DragDropEffects.Copy) == 0) return;
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
        _dragging = true;
        _dwell.Stop();
        DropHint.Visibility = Visibility.Visible;
        RenderState();
    }

    private void DragLeftBar(object sender, DragEventArgs e)
    {
        var p = e.GetPosition(Shell);
        if (p.X < 0 || p.Y < 0 || p.X >= Shell.ActualWidth || p.Y >= Shell.ActualHeight || !e.Data.GetDataPresent(DataFormats.FileDrop))
            StopDrag();
        else Dispatcher.InvokeAsync(() => { if (!Shell.IsMouseOver) StopDrag(); }, DispatcherPriority.Background);
    }

    private void StopDrag()
    {
        _dragging = false;
        DropHint.Visibility = Visibility.Collapsed;
        RenderState();
    }

    private void FilesDropped(object sender, DragEventArgs e)
    {
        StopDrag();
        if (!_navigation.ContainsKey(Widget.Files) || (e.AllowedEffects & DragDropEffects.Copy) == 0 ||
            e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        _productivity.AddFiles(paths);
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
        _bar.Open();
        SelectPage(Widget.Files);
    }

    private void DisposePanels()
    {
        _disposed = true;
        _resumeTimeout.Stop();
        _noticeTimer.Stop();
        _powerPoll.Stop();
        _hideTimer.Stop();
        _fullscreen.Stop();
        _focus.Notification -= Notify;
        _focus.PropertyChanged -= UpdateActivity;
        _media.PropertyChanged -= UpdateActivity;
        _productivity.PropertyChanged -= UpdateActivity;
        _media.Dispose();
        _focus.Dispose();
        _productivity.Dispose();
    }
}
