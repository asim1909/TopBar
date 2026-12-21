using System.Windows;
using System.Windows.Media;

namespace TopBar.App;

/// <summary>A minute-precision analog face. No rendering callback runs between clock updates.</summary>
public sealed class Dial : FrameworkElement
{
    public static readonly DependencyProperty HourProperty = AngleProperty(nameof(Hour));
    public static readonly DependencyProperty MinuteProperty = AngleProperty(nameof(Minute));

    private static DependencyProperty AngleProperty(string name) =>
        DependencyProperty.Register(name, typeof(double), typeof(Dial),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Hour { get => (double)GetValue(HourProperty); set => SetValue(HourProperty, value); }
    public double Minute { get => (double)GetValue(MinuteProperty); set => SetValue(MinuteProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        var radius = Math.Min(ActualWidth, ActualHeight) * .5;
        if (radius <= 0) return;
        bool big = radius >= 20;
        Brush accent = (Brush)FindResource("Accent");
        Brush ink = (Brush)FindResource("Primary");
        Brush muted = (Brush)FindResource("Muted");
        Brush track = (Brush)FindResource("Track");

        var centre = new Point(ActualWidth / 2, ActualHeight / 2);
        Point At(double angle, double length)
        {
            double rad = angle * Math.PI / 180;
            return new(centre.X + Math.Sin(rad) * radius * length, centre.Y - Math.Cos(rad) * radius * length);
        }
        static Pen Stroke(Brush brush, double width) =>
            new(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        var rim = radius - 1;
        dc.DrawEllipse(null, Stroke(big ? track : accent, big ? 1.6 : 1.5), centre, rim, rim);
        if (big)
        {
            var ticks = Stroke(muted, 1.35);
            var quarters = Stroke(ink, 1.8);
            for (int i = 0; i < 12; i++)
            {
                bool quarter = i % 3 == 0;
                dc.DrawLine(quarter ? quarters : ticks, At(30 * i, .81), At(30 * i, quarter ? .70 : .76));
            }

            if (Minute > 0)
            {
                var arc = new StreamGeometry();
                using (var context = arc.Open())
                {
                    context.BeginFigure(At(0, rim / radius), false, false);
                    context.ArcTo(At(Minute, rim / radius), new Size(rim, rim),
                        0, Minute > 180, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, Stroke(accent, 2), arc);
            }
        }

        dc.DrawLine(Stroke(ink, big ? 3.2 : 1.6), centre, At(Hour, big ? .4 : .35));
        dc.DrawLine(Stroke(accent, big ? 2.1 : 1.5), centre, At(Minute, .62));
        if (big)
            dc.DrawEllipse(accent, null, centre, 2.25, 2.25);
    }
}
