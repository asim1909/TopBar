using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TopBar.App;

public sealed class Pill : Border
{
    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        double radius = Math.Min(26, info.NewSize.Height * .5);
        CornerRadius = new CornerRadius(radius);
        Clip = new RectangleGeometry(new Rect(info.NewSize), radius, radius);
    }
}
