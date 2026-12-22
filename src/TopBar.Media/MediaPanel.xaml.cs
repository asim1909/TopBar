using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace TopBar.Media;

public partial class MediaPanel : UserControl
{
    private MediaHub? _active;

    public MediaPanel()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) => Connect(IsVisible ? DataContext as MediaHub : null);
        DataContextChanged += (_, _) => Connect(IsVisible ? DataContext as MediaHub : null);
        Unloaded += (_, _) => Connect(null);
    }

    private void Connect(MediaHub? hub)
    {
        if (hub == _active) return;
        if (_active != null)
        {
            _active.PropertyChanged -= OnTrackChanged;
            _active.ShowPlayer(false);
        }
        _active = hub;
        if (_active == null) return;
        _active.PropertyChanged += OnTrackChanged;
        _active.ShowPlayer(true);
    }

    private void SourceMenuClosed(object sender, RoutedEventArgs e) => ((ContextMenu)sender).Items.Clear();

    private void ChooseSource(object sender, RoutedEventArgs e)
    {
        if (_active is not { } hub || sender is not Button button) return;
        var menu = button.ContextMenu;
        menu.Items.Clear();
        foreach (var choice in hub.Sources())
        {
            var item = new MenuItem
            {
                Header = new TextBlock { Text = choice.Label, MaxWidth = 275, TextTrimming = TextTrimming.CharacterEllipsis },
                Tag = choice.Selected ? "\uE73E" : "\uE8D6",
                IsChecked = choice.Selected,
                IsCheckable = true
            };
            System.Windows.Automation.AutomationProperties.SetName(item, choice.Label);
            item.Click += (_, _) => hub.SelectSource(choice);
            menu.Items.Add(item);
        }
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OnTrackChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(MediaHub.Artwork) || _active?.Artwork == null) return;
        Cover.BeginAnimation(OpacityProperty, null);
        if (SystemParameters.ClientAreaAnimation)
            Cover.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
            {
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
    }
}
