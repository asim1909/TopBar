using System.Windows.Controls;

namespace TopBar.Media;

public partial class QuickPanel : UserControl
{
    public QuickPanel()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) => RefreshIfVisible();
        DataContextChanged += (_, _) => RefreshIfVisible();
    }

    private void RefreshIfVisible()
    {
        if (IsVisible && DataContext is MediaHub hub) hub.RefreshDisplay();
    }
}
