namespace TopBar.Infrastructure;

/// <summary>Second launches ask the first dispatcher to reopen the panel, including from the tray.</summary>
public sealed class SingleInstance : IDisposable
{
    private readonly EventWaitHandle _signal;
    private RegisteredWaitHandle? _registration;

    public SingleInstance()
    {
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset,
            @"Local\TopBar.1B403D78-BA99-4DF8-AD2A-E405A138AE50", out var first);
        IsFirst = first;
        if (!first)
            _signal.Set();
    }

    public bool IsFirst { get; }

    public void Listen(Action open) =>
        _registration = ThreadPool.RegisterWaitForSingleObject(_signal,
            (_, _) => open(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _registration?.Unregister(null);
        _signal.Dispose();
    }
}
