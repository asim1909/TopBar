namespace TopBar.Services;

/// <summary>Publishes local wall-clock minutes on the subscribing UI context.</summary>
public sealed class MinuteClock(TimeProvider time) : IDisposable
{
    private CancellationTokenSource? _session;
    private bool _disposed;

    public DateTime Now => time.GetLocalNow().DateTime;

    public static TimeSpan UntilNextMinute(DateTime local) =>
        TimeSpan.FromTicks(TimeSpan.TicksPerMinute - local.Ticks % TimeSpan.TicksPerMinute);

    /// <summary>Subscribe or resync after resuming or a system time change. Replaces the old wait.</summary>
    public async Task ObserveAsync(Action<DateTime> publish, CancellationToken token = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Pause();
        using var session = CancellationTokenSource.CreateLinkedTokenSource(token);
        _session = session;
        try
        {
            while (!session.IsCancellationRequested)
            {
                var current = Now;
                // Begin the wait before publishing so a slow UI cannot skip midnight.
                var wait = Task.Delay(UntilNextMinute(current), time, session.Token);
                publish(current);
                await wait;
            }
        }
        catch (OperationCanceledException) when (session.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(_session, session))
                _session = null;
        }
    }

    public void Pause()
    {
        var previous = _session;
        _session = null;
        previous?.Cancel();
    }

    public void Dispose()
    {
        _disposed = true;
        Pause();
    }
}
