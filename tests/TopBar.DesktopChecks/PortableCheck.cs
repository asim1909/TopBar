using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace TopBar.DesktopChecks;

internal static class PortableCheck
{
    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(System.Drawing.Point point);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")]
    private static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);

    // Run only on a clean desktop with default preferences. No hooks or screen capture.
    public static int Measure(string path)
    {
        if (Process.GetProcessesByName("TopBar").Length > 0)
            throw new InvalidOperationException("Close TopBar before profiling.");
        var centre = new System.Drawing.Point(GetSystemMetrics(0) / 2, 20);
        var start = Stopwatch.StartNew();
        using var app = Process.Start(path)!;
        nint window = 0;
        try
        {
            while (start.Elapsed < TimeSpan.FromSeconds(30))
            {
                if (app.HasExited) throw new InvalidOperationException($"Early exit {app.ExitCode}");
                var handle = WindowFromPoint(centre);
                GetWindowThreadProcessId(handle, out var owner);
                if (owner == app.Id)
                {
                    window = handle;
                    break;
                }
                Thread.Sleep(20);
            }
            if (window == 0) throw new TimeoutException("The pill never became hit-testable.");
            Console.WriteLine($"First hit-testable pill at {start.ElapsedMilliseconds} ms");
            Thread.Sleep(4000);
            app.Refresh();
            var before = app.TotalProcessorTime;
            start.Restart();
            Thread.Sleep(15000);
            app.Refresh();
            var cpu = app.TotalProcessorTime - before;
            var elapsed = start.Elapsed.TotalSeconds;
            var percent = 100 * cpu.TotalSeconds / elapsed;
            Console.WriteLine($"Idle sample {elapsed:F2}s, {cpu.TotalMilliseconds:F2} ms CPU, " +
                $"{percent:F3}% of one core, {percent / Environment.ProcessorCount:F3}% of host, " +
                $"working set {app.WorkingSet64 / 1048576d:F2} MiB, private bytes {app.PrivateMemorySize64 / 1048576d:F2} MiB");
            using var second = Process.Start(path)!;
            if (!second.WaitForExit(10000) || second.ExitCode != 0 || app.HasExited)
                throw new InvalidOperationException("Single-instance handoff failed.");
        }
        finally
        {
            if (window != 0 && !app.HasExited)
            {
                GetWindowThreadProcessId(window, out var owner);
                if (owner == app.Id) PostMessage(window, 0x0010, 0, 0); // Close only this test's instance.
            }
        }
        if (!app.WaitForExit(10000) || app.ExitCode != 0)
            throw new InvalidOperationException("TopBar did not shut down cleanly.");
        Console.WriteLine("PASS Portable launch, single instance and exit");
        return 0;
    }
}
