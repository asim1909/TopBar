using Xunit;

namespace TopBar.Media.Tests;

public sealed class PlaybackPositionTests
{
    private static readonly DateTimeOffset Report = new(2026, 2, 3, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true, 1, 5, "0:15", .25)]
    [InlineData(true, 2, 10, "0:30", .5)]
    [InlineData(true, -1, 20, "0:00", 0)]
    [InlineData(true, 1, 90, "1:00", 1)]
    [InlineData(true, double.NaN, 10, "0:10", 1d / 6)]
    [InlineData(true, 1, -30, "0:10", 1d / 6)]
    [InlineData(false, 1, 90, "0:10", 1d / 6)]
    public void AccountsForRatePauseRangeAndNonZeroOrigin(
        bool playing, double rate, int age, string elapsed, double fraction)
    {
        var projection = PlaybackPosition.At(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(80),
            TimeSpan.FromSeconds(30), Report, Report.AddSeconds(age), rate, playing);

        Assert.Equal(new PlaybackPosition(fraction, elapsed, "1:00"), projection);
    }

    [Fact]
    public void InvalidTimestampsDoNotAddDecadesToTheReportedPosition()
    {
        var projection = PlaybackPosition.At(TimeSpan.Zero, TimeSpan.FromHours(2),
            TimeSpan.FromSeconds(3605), DateTimeOffset.MinValue, Report, 1, true);

        Assert.Equal("1:00:05", projection?.Elapsed);
        Assert.Equal("2:00:00", projection?.Duration);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StreamsWithoutDurationHaveNoProgress(int duration)
    {
        Assert.Null(PlaybackPosition.At(TimeSpan.Zero, TimeSpan.FromSeconds(duration), TimeSpan.Zero,
            Report, Report, 1, true));
    }
}
