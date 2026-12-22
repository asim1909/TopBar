using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using TopBar.Core;
using TopBar.Infrastructure;
using TopBar.Productivity;

namespace TopBar.App;

public partial class SettingsWindow : Window
{
    private const string Repository = "https://github.com/asim1909/TopBar";
    private readonly Preferences _prefs;
    private readonly ObservableCollection<WidgetRow> _widgets;

    public SettingsWindow(Preferences prefs, ProductivityHub productivity)
    {
        InitializeComponent();
        _prefs = prefs;
        DataContext = prefs;
        SessionOptions.DataContext = productivity;
        if (prefs.Disabled.Contains(Widget.Clipboard))
        {
            HistoryConsent.IsEnabled = false;
            ConsentHint.Visibility = Visibility.Visible;
        }
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);

        var shortcuts = new List<Option> { new("Off", "") };
        for (var letter = 'A'; letter <= 'Z'; letter++)
            shortcuts.Add(new($"Ctrl + Alt + {letter}", letter.ToString()));
        ShortcutOptions.ItemsSource = shortcuts;
        ShortcutOptions.SelectedValue = prefs.Shortcut;

        var displays = new List<Option> { new("Primary display", "") };
        foreach (var display in Desktop.Displays)
            displays.Add(new(display.Replace(@"\\.\DISPLAY", "Display "), display));
        if (!displays.Any(option => option.Value == prefs.Display))
            displays.Add(new($"{prefs.Display} (disconnected)", prefs.Display));
        MonitorOptions.ItemsSource = displays;
        MonitorOptions.SelectedValue = prefs.Display;

        _widgets = new(prefs.Order.Select(widget => new WidgetRow(widget, !prefs.Disabled.Contains(widget))));
        UpdateArrows();
        WidgetList.ItemsSource = _widgets;
        VersionLabel.Text = $"Version {typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3)}  ·  MIT license";
        Navigation.SelectedIndex = 0;
    }

    private void ChangeSection(object sender, SelectionChangedEventArgs e)
    {
        if (Navigation.SelectedIndex < 0) return;
        for (var i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
    }

    private void ResetPosition(object sender, RoutedEventArgs e)
    {
        HorizontalSlider.SetCurrentValue(Slider.ValueProperty, 0d);
        VerticalSlider.SetCurrentValue(Slider.ValueProperty, 8d);
    }

    private void MoveUp(object sender, RoutedEventArgs e) => Move((Button)sender, -1);
    private void MoveDown(object sender, RoutedEventArgs e) => Move((Button)sender, 1);

    private void Move(Button button, int direction)
    {
        if (button.DataContext is not WidgetRow row) return;
        var index = _widgets.IndexOf(row);
        if (index < 0 || index + direction < 0 || index + direction >= _widgets.Count) return;
        _widgets.Move(index, index + direction);
        UpdateArrows();
        button.BringIntoView();
    }

    private void UpdateArrows()
    {
        for (var i = 0; i < _widgets.Count; i++)
        {
            _widgets[i].CanMoveUp = i > 0;
            _widgets[i].CanMoveDown = i + 1 < _widgets.Count;
        }
    }

    private void SaveChanges(object sender, RoutedEventArgs e)
    {
        _prefs.Shortcut = ShortcutOptions.SelectedValue as string ?? "";
        _prefs.Display = MonitorOptions.SelectedValue as string ?? "";
        _prefs.Order = _widgets.Select(row => row.Widget).ToList();
        _prefs.Disabled = _widgets.Where(row => row.Optional && !row.Enabled).Select(row => row.Widget).ToList();
        DialogResult = true;
    }

    private void OpenProject(object sender, RoutedEventArgs e)
    {
        var url = Repository + ((Button)sender).Tag;
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, $"Couldn’t open the browser. Visit {url}", "TopBar",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private sealed record Option(string Label, string Value);

    private sealed class WidgetRow(Widget widget, bool enabled) : ObservableObject
    {
        public Widget Widget { get; } = widget;
        public string Label => Widget switch
        {
            Widget.Quick => "Quick controls",
            Widget.Files => "File shelf",
            Widget.System => "System monitor",
            _ => Widget.ToString()
        };
        public bool Optional => Widget != Widget.Today;
        public bool Enabled { get; set; } = enabled;
        public bool CanMoveUp { get; set => SetProperty(ref field, value); }
        public bool CanMoveDown { get; set => SetProperty(ref field, value); }
    }
}
