using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace TopBar.Infrastructure;

public sealed record Battery(int Percent, bool PluggedIn, bool Charging);
public sealed record Usage(double? Cpu, double? Memory, double? Down, double? Up);

public sealed class Measurements
{
    private (ulong Idle, ulong Total)? _cpu;
    private (long Received, long Sent, long Ticks)? _network;

    public static Battery? BatteryStatus()
    {
        var p = SystemInformation.PowerStatus;
        var flags = p.BatteryChargeStatus;
        if (flags == BatteryChargeStatus.Unknown || flags.HasFlag(BatteryChargeStatus.NoSystemBattery)
            || p.BatteryLifePercent is < 0 or > 1) return null;
        return new((int)Math.Round(p.BatteryLifePercent * 100), p.PowerLineStatus == PowerLineStatus.Online,
            flags.HasFlag(BatteryChargeStatus.Charging));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryInfo
    {
        public uint Size, Load;
        public ulong TotalRam, FreeRam, TotalPage, FreePage, TotalVirtual, FreeVirtual, FreeExtended;
    }
    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MemoryInfo info);

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

    public Usage Sample()
    {
        double? cpu = null, down = null, up = null;
        if (GetSystemTimes(out var idle, out var kernel, out var user))
        {
            var total = kernel + user;
            if (_cpu is { } previous && total > previous.Total && idle >= previous.Idle)
                cpu = Math.Clamp(100d - (idle - previous.Idle) * 100d / (total - previous.Total), 0, 100);
            _cpu = (idle, total);
        }
        var memory = new MemoryInfo { Size = (uint)Marshal.SizeOf<MemoryInfo>() };
        double? ram = GlobalMemoryStatusEx(ref memory) ? memory.Load : null;
        try
        {
            long received = 0, sent = 0;
            var ticks = Stopwatch.GetTimestamp();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up ||
                    nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var io = nic.GetIPStatistics();
                received += io.BytesReceived;
                sent += io.BytesSent;
            }
            if (_network is { } last && received >= last.Received && sent >= last.Sent && ticks > last.Ticks)
            {
                double seconds = Stopwatch.GetElapsedTime(last.Ticks, ticks).TotalSeconds;
                down = (received - last.Received) / seconds;
                up = (sent - last.Sent) / seconds;
            }
            _network = (received, sent, ticks);
        }
        catch (NetworkInformationException) { _network = null; }
        return new Usage(cpu, ram, down, up);
    }
}
