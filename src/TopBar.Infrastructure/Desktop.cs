using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace TopBar.Infrastructure;

public static class Desktop
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hwnd, out Bounds rect);
    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern nint GetShellWindow();
    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(nint hwnd, int id);

    public static string[] Displays => Screen.AllScreens.Select(s => s.DeviceName).ToArray();

    private static Screen ScreenFor(string name) =>
        Screen.AllScreens.FirstOrDefault(s => s.DeviceName == name) ?? Screen.PrimaryScreen ?? Screen.AllScreens[0];

    public static void Place(nint hwnd, string name, double width, double height, int x, int y, double scale)
    {
        var area = ScreenFor(name).WorkingArea;
        var w = (int)Math.Round(width * scale);
        var left = Math.Clamp(area.Left + (area.Width - w) / 2 + (int)Math.Round(x * scale),
            area.Left, Math.Max(area.Left, area.Right - w));
        var top = Math.Clamp(area.Top + (int)Math.Round(y * scale), area.Top,
            Math.Max(area.Top, area.Bottom - (int)Math.Round(height * scale)));
        SetWindowPos(hwnd, 0, left, top, 0, 0, 0x0015); // No resize, z-order change or activation.
    }

    public static bool CoversDisplay(string name)
    {
        var window = GetForegroundWindow();
        if (window == 0 || window == GetShellWindow() || !GetWindowRect(window, out var rect))
            return false;
        var screen = ScreenFor(name);
        var b = screen.Bounds;
        if (rect.Left > b.Left || rect.Top > b.Top || rect.Right < b.Right || rect.Bottom < b.Bottom)
            return false;
        if (IsZoomed(window) && screen.WorkingArea != b && (rect.Top < b.Top || rect.Left < b.Left))
            return false;
        // Shell desktop workers also cover a monitor.
        return !IsDesktopClass(window);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hwnd, System.Text.StringBuilder name, int maxCount);
    private static bool IsDesktopClass(nint hwnd)
    {
        var name = new System.Text.StringBuilder(128);
        GetClassName(hwnd, name, 128);
        return name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd";
    }

    public const int HotkeyId = 0x5442;

    public static bool ChangeHotkey(nint hwnd, char key)
    {
        UnregisterHotKey(hwnd, HotkeyId);
        return key == '\0' || RegisterHotKey(hwnd, HotkeyId, 0x4003, key); // Ctrl+Alt, no repeat.
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool StartsAtLogin => Registry.CurrentUser.OpenSubKey(RunKey) is { } key && HasEntry(key);

    private static bool HasEntry(RegistryKey key)
    {
        using (key) return key.GetValue("TopBar") != null;
    }

    public static void SetLogin(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (!enabled)
            key.DeleteValue("TopBar", false);
        else if (Environment.ProcessPath is { } path && Path.GetFileName(path).Equals("TopBar.exe", StringComparison.OrdinalIgnoreCase))
            key.SetValue("TopBar", $"\"{path}\"");
        else
            throw new InvalidOperationException("Launch TopBar.exe to enable startup.");
    }
}
