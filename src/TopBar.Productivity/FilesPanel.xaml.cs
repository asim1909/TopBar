using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TopBar.Productivity;

public partial class FilesPanel : UserControl
{
    private Point? _origin;

    public FilesPanel() => InitializeComponent();

    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement row && row.CaptureMouse())
        {
            _origin = e.GetPosition(this);
            e.Handled = true;
        }
    }

    private void DragRow(object sender, MouseEventArgs e)
    {
        if (_origin is not Point origin || e.LeftButton != MouseButtonState.Pressed ||
            sender is not FrameworkElement { IsMouseCaptured: true, DataContext: ShelfItem item } row) return;

        var delta = e.GetPosition(this) - origin;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        EndDrag(row, e);
        if (DataContext is ProductivityHub hub) hub.DragFile(this, item);
    }

    private void EndDrag(object sender, MouseEventArgs e)
    {
        _origin = null;
        if (sender is FrameworkElement { IsMouseCaptured: true } row) row.ReleaseMouseCapture();
    }
}
