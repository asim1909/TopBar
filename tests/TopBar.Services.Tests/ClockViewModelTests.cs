using System.Globalization;
using TopBar.Widgets;
using Xunit;

namespace TopBar.Services.Tests;

public class ClockViewModelTests
{
    private static CultureInfo ClockCulture(string timePattern, DayOfWeek firstDay = DayOfWeek.Sunday)
    {
        var culture = new CultureInfo("en-US", useUserOverride: false);
        culture.DateTimeFormat.ShortTimePattern = timePattern;
        culture.DateTimeFormat.FirstDayOfWeek = firstDay;
        return culture;
    }

    [Theory]
    [InlineData(0, 0, "12:00", "AM", 0, 0)]
    [InlineData(12, 0, "12:00", "PM", 0, 0)]
    [InlineData(15, 30, "3:30", "PM", 105, 180)]
    [InlineData(23, 59, "11:59", "PM", 359.5, 354)]
    public void TwelveHourTimeAndHandsAgree(int hour, int minute, string expectedTime,
        string expectedPeriod, double hourAngle, double minuteAngle)
    {
        var now = new DateTime(2026, 12, 22, hour, minute, 45);
        var clock = new ClockViewModel(now, ClockCulture("h:mm tt"));

        Assert.Equal(expectedTime, clock.Time);
        Assert.Equal(expectedPeriod, clock.Period);
        Assert.Equal(hourAngle, clock.HourAngle);
        Assert.Equal(minuteAngle, clock.MinuteAngle);
        Assert.Equal("Tue, 22 Dec", clock.ShortDate);
        Assert.Equal("Tuesday, 22 December", clock.FullDate);
    }

    [Fact]
    public void TwentyFourHourFormatUsesLocalSeparatorAndOmitsPeriod()
    {
        var culture = ClockCulture("HH:mm");
        culture.DateTimeFormat.TimeSeparator = ".";
        var clock = new ClockViewModel(new DateTime(2026, 1, 1, 5, 7, 0), culture);

        Assert.Equal("05.07", clock.Time);
        Assert.Empty(clock.Period);
    }

    [Theory]
    [InlineData(DayOfWeek.Sunday, 4, "28", "3")]
    [InlineData(DayOfWeek.Monday, 3, "29", "4")]
    [InlineData(DayOfWeek.Saturday, 5, "27", "2")]
    public void WeekSpansYearsAndStartsOnConfiguredDay(DayOfWeek firstDay, int todayIndex,
        string firstNumber, string lastNumber)
    {
        var culture = ClockCulture("H:mm", firstDay);
        var now = new DateTime(2026, 1, 1);
        var clock = new ClockViewModel(now, culture);

        Assert.Equal(7, clock.Week.Count);
        Assert.Equal(culture.DateTimeFormat.GetShortestDayName(firstDay), clock.Week[0].Label);
        Assert.Equal(firstNumber, clock.Week[0].Number);
        Assert.Equal(lastNumber, clock.Week[^1].Number);
        var today = Assert.Single(clock.Week, day => day.IsToday);
        Assert.Same(clock.Week[todayIndex], today);
        Assert.Equal(now.ToString("D", culture), today.AccessibleDate);
    }

    [Fact]
    public void RefreshOnlyNotifiesChangedPropertiesAndRollsOverAtMidnight()
    {
        var start = new DateTime(2024, 2, 28, 23, 58, 0);
        var clock = new ClockViewModel(start, ClockCulture("h:mm tt"));
        var originalWeek = clock.Week;
        var changes = new HashSet<string?>();
        clock.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        clock.Refresh(start.AddSeconds(59));
        Assert.Empty(changes);

        clock.Refresh(start.AddMinutes(1));
        Assert.True(changes.SetEquals([nameof(clock.Time), nameof(clock.HourAngle), nameof(clock.MinuteAngle)]));
        Assert.Same(originalWeek, clock.Week);

        changes.Clear();
        clock.Refresh(start.AddMinutes(2));
        Assert.Contains(nameof(clock.Week), changes);
        Assert.Contains(nameof(clock.Period), changes);
        Assert.Contains(nameof(clock.FullDate), changes);
        Assert.Contains(nameof(clock.ShortDate), changes);
        Assert.Equal("AM", clock.Period);
        Assert.Equal("Thursday, 29 February", clock.FullDate);
        Assert.Equal("29", Assert.Single(clock.Week, day => day.IsToday).Number);
    }
}
