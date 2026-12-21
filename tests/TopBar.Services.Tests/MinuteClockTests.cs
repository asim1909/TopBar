using Xunit;

namespace TopBar.Services.Tests;

public sealed class MinuteClockTests
{
    [Theory]
    [InlineData(0, 60000)]
    [InlineData(12345, 47655)]
    [InlineData(59999, 1)]
    public void WaitAlignsWithNextMinuteEvenAtMidnight(int elapsed, int expected)
    {
        var local = new DateTime(2026, 5, 31, 23, 59, 0).AddMilliseconds(elapsed);
        Assert.Equal(TimeSpan.FromMilliseconds(expected), MinuteClock.UntilNextMinute(local));
    }

    [Fact]
    public async Task HiddenClockDoesNotPublish()
    {
        using var clock = new MinuteClock(TimeProvider.System);
        await clock.ObserveAsync(_ => Assert.Fail("Unexpected update"), new CancellationToken(true));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 6, 30, 20, 15, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.CreateCustomTimeZone(
            "Local", TimeSpan.FromMinutes(330), "Local", "Local");
    }

    [Fact]
    public void UsesTheProvidedLocalZoneAcrossMidnight()
    {
        using var clock = new MinuteClock(new FixedClock());
        Assert.Equal(new DateTime(2026, 7, 1, 1, 45, 0), clock.Now);
    }

    [Fact]
    public async Task ResyncEndsOnlyThePreviousSubscription()
    {
        using var clock = new MinuteClock(new FixedClock());
        var first = clock.ObserveAsync(_ => { });
        var second = clock.ObserveAsync(_ => { });
        await first.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(second.IsCompleted);
        clock.Pause();
        await second.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task DisposalRejectsNewSubscribers()
    {
        var clock = new MinuteClock(new FixedClock());
        clock.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => clock.ObserveAsync(_ => { }));
    }

    [Fact]
    public async Task StopInterruptsTheWait()
    {
        using var source = new CancellationTokenSource();
        var count = 0;
        using var clock = new MinuteClock(new FixedClock());
        var run = clock.ObserveAsync(_ => count++, source.Token);
        source.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(1, count);
    }
}
