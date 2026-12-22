using System.Windows;
using System.Windows.Media.Animation;
using TopBar.Core;

namespace TopBar.App;

/// <summary>Transitions replace prior clocks and sample their current, on-screen values.</summary>
internal sealed class BarMotion(Pill shell, FrameworkElement rest, FrameworkElement peek, FrameworkElement details)
{
    public double Speed { get; set; } = 1;
    public bool Reduce { get; set; }
    public double CompactWidth { get; set; } = 236;

    public void Show(BarState state, bool instant = false)
    {
        var (width, height, duration) = state switch
        {
            BarState.Expanded => (480d, 304d, 280),
            BarState.Compact when CompactWidth > 236 => (CompactWidth, 48d, 160),
            BarState.Compact => (236d, 42d, 150),
            _ => (144d, 34d, 220)
        };
        duration = (int)(duration / Speed);
        if (instant || Reduce || !SystemParameters.ClientAreaAnimation)
            duration = 0;

        Animate(shell, FrameworkElement.WidthProperty, width, duration);
        Animate(shell, FrameworkElement.HeightProperty, height, duration);
        Fade(rest, state == BarState.Idle, duration);
        Fade(peek, state == BarState.Compact, duration);
        Fade(details, state == BarState.Expanded, duration);
    }

    private static void Fade(FrameworkElement layer, bool show, int duration)
    {
        if (!show && layer.Visibility == Visibility.Hidden) return;
        if (show) layer.Visibility = Visibility.Visible;
        var delay = show ? duration / 4 : 0;
        int fade = show ? Math.Min(180, duration - delay) : Math.Min(95, duration / 2);
        Animate(layer, UIElement.OpacityProperty, show ? 1 : 0, fade, delay, () =>
        {
            if (!show && layer.Opacity == 0)
                layer.Visibility = Visibility.Hidden;
        });
    }

    private static void Animate(FrameworkElement target, DependencyProperty property, double value,
                                int milliseconds, int delay = 0, Action? finished = null)
    {
        double current = (double)target.GetValue(property);
        target.BeginAnimation(property, null);
        target.SetCurrentValue(property, value);
        if (milliseconds == 0 || Math.Abs(current - value) < 0.001)
        {
            finished?.Invoke();
            return;
        }

        // An initial key at zero avoids flashing the base value during a delayed crossfade.
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(current, TimeSpan.Zero));
        if (delay > 0)
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(current, TimeSpan.FromMilliseconds(delay)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(value, TimeSpan.FromMilliseconds(milliseconds + delay),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        if (finished != null) animation.Completed += (_, _) => finished();
        target.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
    }
}
