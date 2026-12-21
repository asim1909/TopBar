using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TopBar.App;

public sealed class Pill : Border
{
    private int _maxRadius = 26;
    public int MaxRadius
    {
        get => _maxRadius;
        set { _maxRadius = value; Round(RenderSize); }
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        Round(info.NewSize);
    }

    private void Round(Size size)
    {
        double radius = Math.Min(_maxRadius, size.Height * .5);
        CornerRadius = new CornerRadius(radius);
        Clip = new RectangleGeometry(new Rect(size), radius, radius);
    }
}
