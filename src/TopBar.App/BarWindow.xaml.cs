using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using TopBar.Core;
using TopBar.Infrastructure;
using TopBar.Services;
using TopBar.Widgets;

namespace TopBar.App;

public partial class BarWindow : Window
{
    private readonly BarViewModel _bar;
    private readonly MinuteClock _minutes;
    private readonly ClockViewModel _clock;
    private readonly BarMotion _motion;
    private ForegroundReturn? _foreground;
    private readonly DispatcherTimer _dwell = new() { Interval = TimeSpan.FromMilliseconds(180) };

    public BarWindow(BarViewModel bar, MinuteClock minutes, ClockViewModel clock)
    {
        _bar = bar;
        _clock = clock;
        _minutes = minutes;
        InitializeComponent();
        DataContext = clock;
        OpenButton.DataContext = bar;
        _motion = new BarMotion(Shell, Rest, CompactLayer, Details);
        ConnectPanels();
        _dwell.Tick += (_, _) =>
        {
            _dwell.Stop();
            if (Shell.IsMouseOver && !Options.IsOpen) _bar.Dwell();
        };
        _bar.PropertyChanged += BarStateChanged;
        IsVisibleChanged += (_, _) =>
        {
            if (_disposed) return;
            RestartClock();
            if (IsVisible) ReadPower();
            else _powerPoll.Stop();
            _media.SetVisible(IsVisible && (!_settings.Disabled.Contains(Widget.Media) || !_settings.Disabled.Contains(Widget.Quick)));
        };
        Deactivated += (_, _) =>
        {
            if (!Options.IsOpen) _bar.Collapse();
        };
        SystemParameters.StaticPropertyChanged += ParametersChanged;
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        SystemEvents.TimeChanged += ClockChanged;
        SystemEvents.UserPreferenceChanged += PaletteChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(Position);
        Position();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _source = (HwndSource)PresentationSource.FromVisual(this);
        _source.AddHook(WindowMessage);
        _productivity.Attach(this);
        _foreground = new ForegroundReturn(_source);
        _foreground.Attach();
        ApplyPreferences();
    }

    private void Position()
    {
        if (_source != null)
        {
            Desktop.Place(_source.Handle, _settings.Display, Width, Height, _settings.X, _settings.Y,
                System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX);
            return;
        }
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + 8;
    }

    private void DisplayChanged(object? sender, EventArgs e) => Dispatcher.InvokeAsync(Position);
    private void ClockChanged(object? sender, EventArgs e) => Dispatcher.InvokeAsync(RestartClock);

    private void PowerChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) Dispatcher.InvokeAsync(RestartClock);
        Dispatcher.InvokeAsync(() => { if (IsVisible) ReadPower(); });
    }

    private void ParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea))
            Dispatcher.InvokeAsync(Position);
        if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            Dispatcher.InvokeAsync(() => _motion.Show(_bar.State, instant: true));
    }

    private async void RestartClock()
    {
        if (IsVisible)
            await _minutes.ObserveAsync(_clock.Refresh);
        else
            _minutes.Pause();
    }

    private void BarStateChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(BarViewModel.State)) return;
        _dwell.Stop();
        _hideTimer.Stop();
        var state = _bar.State;
        if (state == BarState.Hidden)
        {
            Hide();
            _painted = null;
            _motion.Show(BarState.Idle, instant: true);
            return;
        }

        var expanded = state == BarState.Expanded;
        OpenButton.Visibility = expanded ? Visibility.Hidden : Visibility.Visible;
        OpenButton.IsEnabled = !expanded;
        OpenButton.IsHitTestVisible = !expanded;
        Details.IsHitTestVisible = expanded;
        Details.IsEnabled = expanded;
        RenderState();
        if (expanded)
        {
            if (!IsVisible) Show();
            if (_lead != null) SelectPage(_lead.Page, false);
            Activate();
            if (IsActive) CollapseButton.Focus();
        }
        else if (IsKeyboardFocusWithin)
        {
            Keyboard.ClearFocus();
            FocusManager.SetFocusedElement(this, null);
        }
    }

    private void PointerEntered(object sender, MouseEventArgs e)
    {
        _hideTimer.Stop();
        if (!Options.IsOpen && !_dragging && _bar.Enter()) _dwell.Start();
    }

    private void PointerLeft(object sender, MouseEventArgs e)
    {
        _dwell.Stop();
        _bar.Leave();
        RenderState();
    }

    private void HandleKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !Options.IsOpen)
        {
            Dismiss();
            e.Handled = true;
        }
        else if (e.Key == Key.Apps || (e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift))
        {
            OpenMenu(this, e);
            e.Handled = true;
        }
    }

    private void ShowOptions(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Options.PlacementTarget = Shell;
        Options.Placement = PlacementMode.MousePoint;
        Options.IsOpen = true;
    }

    private void OpenMenu(object sender, RoutedEventArgs e)
    {
        Options.PlacementTarget = _bar.State == BarState.Expanded ? MoreButton : Shell;
        Options.Placement = PlacementMode.Bottom;
        Options.IsOpen = true;
    }

    private void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        _dwell.Stop();
        var expanded = _bar.State == BarState.Expanded;
        ToggleItem.Header = expanded ? "_Collapse" : "_Open TopBar";
        ToggleItem.Tag = expanded ? "\uE70E" : "\uE70D";
    }

    private void OnMenuClosed(object sender, RoutedEventArgs e)
    {
        if (!IsActive) _bar.Collapse();
    }

    private void Dismiss()
    {
        _bar.Collapse();
        _foreground?.Restore();
    }

    private void Fold(object sender, RoutedEventArgs e) => Dismiss();
    private void HideToTray(object sender, RoutedEventArgs e) => _bar.Hide();
    private void Quit(object sender, RoutedEventArgs e) => Close();

    private void TogglePanel(object sender, RoutedEventArgs e)
    {
        if (_bar.State == BarState.Expanded) Dismiss();
        else _bar.Open();
    }

    protected override void OnClosed(EventArgs e)
    {
        _bar.PropertyChanged -= BarStateChanged;
        SystemParameters.StaticPropertyChanged -= ParametersChanged;
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        SystemEvents.TimeChanged -= ClockChanged;
        SystemEvents.PowerModeChanged -= PowerChanged;
        _dwell.Stop();
        SystemEvents.UserPreferenceChanged -= PaletteChanged;
        if (_source is { IsDisposed: false })
        {
            Desktop.ChangeHotkey(_source.Handle, '\0');
            _source.RemoveHook(WindowMessage);
        }
        DisposePanels();
        _foreground?.Dispose();
        _minutes.Dispose();
        base.OnClosed(e);
    }
}
