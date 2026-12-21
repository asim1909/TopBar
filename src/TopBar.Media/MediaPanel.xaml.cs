using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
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
