using Xunit;

namespace TopBar.Focus.Tests;

public class BreakTests
{
    private sealed class Clock : TimeProvider
    {
        public long Seconds { get; set; }
        public override long TimestampFrequency => 1;
        public override long GetTimestamp() => Seconds;
    }

    [Fact]
    public void CompletionLeavesCoffeeBreakReadyUntilTheUserActs()
    {
        var time = new Clock();
        using var hub = new FocusHub(time);
        hub.ToggleTimerCommand.Execute(null);
        time.Seconds = 1501;
        hub.Refresh();
        Assert.True(hub.BreakReady);
        Assert.True(hub.IsBreak);
        Assert.False(hub.IsRunning);
        Assert.Equal("Coffee break", hub.ModeLabel);
        time.Seconds += 90;
        hub.Refresh();
        Assert.Equal("05:00", hub.Remaining);
        hub.ToggleTimerCommand.Execute(null);
        Assert.False(hub.BreakReady);
        Assert.True(hub.IsRunning);
        time.Seconds += 18;
        hub.Refresh();
        Assert.Equal("04:42", hub.Remaining);
        hub.BackToFocusCommand.Execute(null);
        Assert.False(hub.IsActive);
        Assert.False(hub.IsBreak);
        Assert.Equal("25:00", hub.Remaining);
        Assert.Equal("1 session done", hub.SessionSummary);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void CanLeavePausedBreakWithoutCompletingASession(int mode)
    {
        using var hub = new FocusHub(new Clock()) { Mode = mode };
        hub.ToggleTimerCommand.Execute(null);
        hub.ToggleTimerCommand.Execute(null);
        hub.BackToFocusCommand.Execute(null);
        Assert.False(hub.IsActive);
        Assert.False(hub.BreakReady);
        Assert.Equal("Focus", hub.ModeLabel);
        Assert.Equal("No sessions yet", hub.SessionSummary);
    }
}
