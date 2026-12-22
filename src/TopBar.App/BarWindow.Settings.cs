using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using TopBar.Core;
using TopBar.Infrastructure;

namespace TopBar.App;

public partial class BarWindow
{
    private Preferences _settings = Preferences.Load();
    private bool _editing;
    private HwndSource? _source;
    public event Action<bool>? TrayVisibility;
    public bool ShowTray => _settings.ShowTray;
    private bool MotionEnabled => !_settings.ReduceMotion && SystemParameters.ClientAreaAnimation;

    private void SettingsClicked(object sender, RoutedEventArgs e) => ShowPreferences();

    public void ShowPreferences()
    {
        if (_editing) return;
        _editing = true;
        _bar.Collapse();
        try
        {
            var next = _settings.Copy();
            next.BreakReminders = _focus.BreakReminders;
            var dialog = new SettingsWindow(next, _productivity) { WindowStartupLocation = WindowStartupLocation.CenterScreen };
            if (dialog.ShowDialog() != true) return;
            next.Validate();
            if (next.RunAtLogin != _settings.RunAtLogin)
                Desktop.SetLogin(next.RunAtLogin);
            _settings = next;
            ApplyPreferences();
            _settings.Save();
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            LocalLog.Error("preferences", ex);
            MessageBox.Show("Some changes could not be saved. Check that TopBar has access to your profile and is running from TopBar.exe.",
                "TopBar settings", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { _editing = false; }
    }

    private void ApplyPreferences()
    {
        if (_source == null) return;
        if (!Desktop.ChangeHotkey(_source.Handle, _settings.Shortcut.FirstOrDefault()))
        {
            _settings.Shortcut = "";
            _settings.ShowTray = true;
            Notify("Shortcut unavailable", "Choose another key in Settings.");
        }
        _motion.Speed = _settings.Speed;
        _motion.Reduce = _settings.ReduceMotion;
        Shell.MaxRadius = _settings.Radius;
        Shell.Opacity = _settings.Opacity;
        Width = 480 * _settings.Scale;
        Height = 304 * _settings.Scale;
        Shell.LayoutTransform = new ScaleTransform(_settings.Scale, _settings.Scale);
        _focus.BreakReminders = _settings.BreakReminders;
        if (_settings.Disabled.Contains(Widget.Clipboard)) _productivity.HistoryEnabled = false;
        if (_settings.Disabled.Contains(Widget.Sound) && _focus.IsPlaying) _focus.ToggleAudioCommand.Execute(null);
        if (_settings.Disabled.Contains(Widget.Focus) && _focus.IsActive) _focus.ResetCommand.Execute(null);
        TrayVisibility?.Invoke(_settings.ShowTray);
        ApplyColors();
        BuildNavigation();
        Position();
        EvaluateVisibility();
        _fullscreen.IsEnabled = _settings.HideFullscreen;
        if (!_settings.AutoHide) _hideTimer.Stop();
        _media.SetMediaEnabled(!_settings.Disabled.Contains(Widget.Media));
        _media.SetVisible(IsVisible && (!_settings.Disabled.Contains(Widget.Media) || !_settings.Disabled.Contains(Widget.Quick)));
        RefreshActivity();
    }

    private void ApplyColors()
    {
        var light = _settings.Theme == "Light";
        if (_settings.Theme == "System")
            light = new Windows.UI.ViewManagement.UISettings().GetColorValue(
                Windows.UI.ViewManagement.UIColorType.Background).R > 127;
        string[] keys = ["Surface","Primary","Muted","Track","Accent","AccentInk","Inset","Edge","Divider"];
        string[] colors = light ?
            ["#FAFBFC","#161A1C","#515962","#CAD4D8","#09634E","#FFFFFF","#E8ECEF","#CCD4D8","#DBE0E4"] :
            ["#101113","#F8F9FA","#B5BBC3","#3D4146","#97EFCC","#0C211B","#222427","#35373B","#2B2D31"];
        for (int i = 0; i < keys.Length; i++)
            Resources[keys[i]] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
        if (_settings.UseAccent)
        {
            var ui = new Windows.UI.ViewManagement.UISettings();
            var accent = ui.GetColorValue(light ? Windows.UI.ViewManagement.UIColorType.AccentDark2 :
                Windows.UI.ViewManagement.UIColorType.AccentLight2);
            Resources["Accent"] = new SolidColorBrush(Color.FromRgb(accent.R, accent.G, accent.B));
        }
        if (SystemParameters.HighContrast)
        {
            Resources["Surface"] = Resources["Inset"] = SystemColors.WindowBrush;
            Resources["Primary"] = Resources["Muted"] = SystemColors.WindowTextBrush;
            Resources["Accent"] = SystemColors.HighlightBrush;
            Resources["AccentInk"] = SystemColors.HighlightTextBrush;
            Shell.Opacity = 1;
        }
        foreach (var child in new[] { Rest, Peek, TodayPanel })
            foreach (var face in FindDials(child)) face.InvalidateVisual();
    }

    private static IEnumerable<Dial> FindDials(DependencyObject root)
    {
        if (root is Dial dial) yield return dial;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in FindDials(VisualTreeHelper.GetChild(root, i))) yield return child;
    }

    private void PaletteChanged(object sender, UserPreferenceChangedEventArgs args) =>
        Dispatcher.InvokeAsync(ApplyColors);

    private nint WindowMessage(nint hwnd, int message, nint wparam, nint lparam, ref bool handled)
    {
        if (message == 0x0312 && wparam == Desktop.HotkeyId && !_editing)
        {
            if (_bar.State == BarState.Expanded) Dismiss();
            else _bar.Open();
            handled = true;
        }
        return 0;
    }
}
