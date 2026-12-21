using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace TopBar.App;

/// <summary>Remember only a window handle during an explicit activation. No global input hooks.</summary>
internal sealed class ForegroundReturn(HwndSource source) : IDisposable
{
    private const int WmActivate = 0x0006;
    private nint _previous;

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);

    public void Attach() => source.AddHook(Observe);

    private nint Observe(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == WmActivate)
            _previous = (wParam & 0xffff) != 0 ? lParam : 0;
        return 0;
    }

    public void Restore()
    {
        var target = _previous;
        _previous = 0;
        // An outside click already chose a destination. Never override that choice.
        if (target != 0 && target != source.Handle && GetForegroundWindow() == source.Handle
            && IsWindowVisible(target) && !IsIconic(target))
            SetForegroundWindow(target);
    }

    public void Dispose()
    {
        if (!source.IsDisposed) source.RemoveHook(Observe);
    }
}
