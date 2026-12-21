using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace TopBar.App;

public sealed class FeedbackButton : Button
{
    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsPressedChanged(e);
        UpdateFeedback(100);
    }

    protected override void OnMouseEnter(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        UpdateFeedback(120);
    }

    protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        UpdateFeedback(120);
    }

    private void UpdateFeedback(int duration)
    {
        if (GetTemplateChild("Feedback") is not Border feedback) return;
        double target = IsPressed ? .18 : IsMouseOver && IsEnabled ? .08 : 0;
        var start = feedback.Opacity;
        feedback.BeginAnimation(OpacityProperty, null);
        feedback.Opacity = target;
        if (SystemParameters.ClientAreaAnimation)
            feedback.BeginAnimation(OpacityProperty, new DoubleAnimation(start, target,
                TimeSpan.FromMilliseconds(duration)) { FillBehavior = FillBehavior.Stop });
    }
}
