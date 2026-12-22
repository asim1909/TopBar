using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TopBar.App;
using TopBar.Core;
using TopBar.Services;
using TopBar.Widgets;

namespace TopBar.DesktopChecks;

/// <summary>Interactive checks against a real WPF window. Only its own visual tree is exported.</summary>
internal static class Program
{
    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(System.Drawing.Point point);
    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--profile", var path]) return PortableCheck.Measure(path);
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.DispatcherUnhandledException += (_, e) =>
        {
            Console.Error.WriteLine(e.Exception);
            e.Handled = true;
            application.Shutdown(1);
        };
        application.Startup += async (_, _) =>
        {
            try
            {
                await Verify(args.FirstOrDefault());
                application.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                application.Shutdown(1);
            }
        };
        return application.Run();
    }

    private static async Task Verify(string? output)
    {
        var model = new BarViewModel();
        var minutes = new MinuteClock(TimeProvider.System);
        var clock = new ClockViewModel(minutes.Now, CultureInfo.CurrentCulture);
        var window = new BarWindow(model, minutes, clock);
        var pill = (FrameworkElement)window.FindName("Shell");
        var foreground = GetForegroundWindow();
        window.Show();
        await Task.Delay(450);
        var handle = new WindowInteropHelper(window).Handle;
        Console.WriteLine($"DPI {VisualTreeHelper.GetDpi(window).PixelsPerInchX}, animations {SystemParameters.ClientAreaAnimation}");
        Check(GetForegroundWindow() == foreground, "Showing the pill preserves foreground focus");
        Check(Math.Abs(window.Left + window.Width / 2 - SystemParameters.WorkArea.Left -
            SystemParameters.WorkArea.Width / 2) < 1, "Centred on primary work area");
        bool Hit(double x, double y)
        {
            var p = window.PointToScreen(new Point(x, y));
            return WindowFromPoint(new System.Drawing.Point((int)p.X, (int)p.Y)) == handle;
        }
        Check(Hit(240, 16), "Centre accepts clicks");
        Check(!Hit(2, 2) && !Hit(240, 80) && !Hit(169, 1), "Transparent pixels pass clicks");
        CheckSize(pill, 144, 34);
        Save(pill, output, "Idle");
        model.Enter();
        model.Dwell();
        await Task.Delay(380);
        CheckSize(pill, 236, 42);
        Save(pill, output, "Compact");
        Check(GetForegroundWindow() == foreground, "Preview preserves focus");
        Invoke(window, "OpenButton");
        await Task.Delay(520);
        CheckSize(pill, 480, 304);
        Check(model.State == BarState.Expanded && Hit(240, 120), "Click command opens panel");
        Save(pill, output, "Expanded");
        var tabs = ((StackPanel)window.FindName("Navigation")).Children.OfType<Button>().ToList();
        Check(tabs.Count == 8, "All eight default tools available");
        foreach (var tab in tabs.Skip(1).Append(tabs[0]))
        {
            var peer = new ButtonAutomationPeer(tab);
            ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
            await Task.Delay(tab.Name == "QuickTab" ? 1500 : tab.Name == "SystemTab" ? 2500 : 450);
            await window.Dispatcher.InvokeAsync(window.UpdateLayout, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Check(System.Windows.Automation.AutomationProperties.GetItemStatus(tab) == "Selected", tab.Name);
            Save(pill, output, tab.Name);
        }
        Invoke(window, "PrimaryAction");
        await Task.Delay(450);
        var panel = (ContentControl)window.FindName("Panel");
        var timer = (TopBar.Focus.FocusHub)((FrameworkElement)panel.Content).DataContext;
        Check(timer.IsRunning, "Start focus from Today");
        Invoke(window, "CollapseButton");
        await Task.Delay(500);
        CheckSize(pill, 290, 48);
        Save(pill, output, "FocusCompact");
        Invoke(window, "MiniPlay");
        await Task.Delay(250);
        Check(timer.IsPaused, "Pause from the compact bar");
        Invoke(window, "MiniPlay");
        await Task.Delay(250);
        Check(timer.IsRunning, "Resume from the compact bar");
        Invoke(window, "MiniLeft");
        await Task.Delay(400);
        Check(!timer.IsActive && timer.Remaining == "25:00", "Stop and reset");
        timer.Mode = 1;
        timer.ToggleTimerCommand.Execute(null);
        await Task.Delay(400);
        CheckSize(pill, 290, 48);
        Save(pill, output, "CoffeeBreak");
        Invoke(window, "MiniLeft");
        await Task.Delay(400);
        Check(!timer.IsBreak && !timer.IsActive, "Return from coffee break");
        CheckSize(pill, 144, 34);
        model.Open();
        await Task.Delay(95);
        Console.WriteLine($"During expansion at approximately 95 ms: {pill.ActualWidth:F1} × {pill.ActualHeight:F1}");
        model.Collapse();
        await Task.Delay(65);
        model.Open();
        await Task.Delay(420);
        CheckSize(pill, 480, 304);
        model.Hide();
        Check(!window.IsVisible, "Hide removes the window");
        model.Open();
        await Task.Delay(430);
        Check(window.IsVisible && model.State == BarState.Expanded, "Restore from tray command");
        window.Close();
        Check(!window.IsVisible, "Close releases window");
    }

    private static void Invoke(Window window, string name)
    {
        var button = (Button)window.FindName(name);
        var peer = new ButtonAutomationPeer(button);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
    }

    private static void CheckSize(FrameworkElement pill, int width, int height) =>
        Check(Math.Abs(pill.ActualWidth - width) < 1 && Math.Abs(pill.ActualHeight - height) < 1,
            $"Expected {width} × {height}, measured {pill.ActualWidth:F1} × {pill.ActualHeight:F1}");

    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException(detail);
        Console.WriteLine("PASS " + detail);
    }

    private static void Save(FrameworkElement pill, string? path, string state)
    {
        if (path == null) return;
        Directory.CreateDirectory(path);
        var drawing = new DrawingVisual();
        using (var dc = drawing.RenderOpen())
            dc.DrawRectangle(new VisualBrush(pill), null, new Rect(pill.RenderSize));
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(pill.ActualWidth * 2),
            (int)Math.Ceiling(pill.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(path, state + ".png"));
        png.Save(file);
    }
}
