using Xunit;

namespace TopBar.Focus.Tests;

public sealed class FocusHubTests
{
    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public void Skip(double seconds) => _ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }

    [Fact]
    public void DelayedTicksAndPauseUseElapsedTimeAndPreserveFractions()
    {
        var time = new ManualTime();
        using var hub = new FocusHub(time);
        hub.ToggleTimerCommand.Execute(null);
        time.Skip(30.75);
        hub.ToggleTimerCommand.Execute(null);
        Assert.True(hub.IsPaused);
        Assert.True(hub.IsActive);
        Assert.Equal("24:30", hub.Remaining);
        Assert.Equal(30.75 / 1500, hub.Progress, 8);
        time.Skip(610);
        hub.ToggleTimerCommand.Execute(null);
        time.Skip(0.25);
        hub.Refresh();
        Assert.Equal("24:29", hub.Remaining);
        hub.ResetCommand.Execute(null);
        Assert.False(hub.IsActive);
        Assert.Equal("25:00", hub.Remaining);
        Assert.Equal(0d, hub.Progress);
    }

    [Fact]
    public void PomodoroQueuesBreakWithoutStartingAndLongBreakEveryFourthSession()
    {
        var time = new ManualTime();
        using var hub = new FocusHub(time);
        var completions = new List<string>();
        hub.Notification += (name, _) => completions.Add(name);
        for (var i = 1; i <= 4; i++)
        {
            hub.ToggleTimerCommand.Execute(null);
            time.Skip(1509);
            hub.Refresh();
            hub.Refresh();
            Assert.False(hub.IsActive);
            Assert.Equal(i == 4 ? "15:00" : "05:00", hub.Remaining);
            Assert.Equal("Focus complete", completions[^1]);
            hub.ToggleTimerCommand.Execute(null);
            time.Skip(900);
            hub.Refresh();
            Assert.Equal("25:00", hub.Remaining);
            Assert.Equal(2 * i, completions.Count);
        }
    }

    [Fact]
    public void DisablingBreakRemindersKeepsCompletionAndAllowsRestart()
    {
        var time = new ManualTime();
        using var hub = new FocusHub(time) { BreakReminders = false };
        int count = 0;
        hub.Notification += (_, _) => count++;
        hub.ToggleTimerCommand.Execute(null);
        time.Skip(1500);
        hub.Refresh();
        Assert.Equal(1, count);
        Assert.Equal("00:00", hub.Remaining);
        Assert.Equal(1d, hub.Progress);
        hub.ToggleTimerCommand.Execute(null);
        Assert.True(hub.IsRunning);
        Assert.Equal("25:00", hub.Remaining);
    }

    [Theory]
    [InlineData(-4, "01:00")]
    [InlineData(76, "76:00")]
    [InlineData(210, "180:00")]
    public void CustomTimerClampsDurationAndLocksWhileActive(int minutes, string expected)
    {
        var time = new ManualTime();
        using var hub = new FocusHub(time) { Mode = 3, CustomMinutes = minutes };
        Assert.Equal(expected, hub.Remaining);
        hub.ToggleTimerCommand.Execute(null);
        hub.CustomMinutes = 12;
        hub.Mode = 1;
        Assert.Equal(3, hub.Mode);
        Assert.Equal(expected, hub.Remaining);
        time.Skip(180 * 60);
        hub.Refresh();
        Assert.False(hub.IsActive);
        Assert.Equal("00:00", hub.Remaining);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void SynthGeneratesFiniteStereoAndCanMuteWithoutWritingPastTheRequestedSpan(int scene)
    {
        var stream = new SceneStream { Scene = scene, Level = 1 };
        var samples = new float[96004];
        samples[1] = samples[^2] = 5f;
        Assert.Equal(96000, stream.Read(samples, 2, 96000));
        Assert.Equal(5f, samples[1]);
        Assert.Equal(5f, samples[^2]);
        double energy = 0;
        bool stereo = false;
        for (int i = 2; i < samples.Length - 2; i++)
        {
            Assert.True(float.IsFinite(samples[i]) && Math.Abs(samples[i]) < 1);
            energy += samples[i] * samples[i];
            if (i % 2 == 0 && samples[i] != samples[i + 1]) stereo = true;
        }
        Assert.True(stereo && energy > 1);
        stream.Level = 0;
        stream.Read(samples, 2, 96000);
        Assert.Equal(0f, samples[^3]);
    }
}
