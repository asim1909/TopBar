using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TopBar.Widgets;

public sealed record DayItem(string Label, string Number, bool IsToday, string AccessibleDate);

public sealed class ClockViewModel : ObservableObject
{
    private readonly CultureInfo _culture;
    private readonly string _timeFormat;
    private readonly bool _showPeriod;
    private DateTime? _displayedDate;

    public ClockViewModel(DateTime now, CultureInfo culture)
    {
        _culture = CultureInfo.ReadOnly(culture);

        // Keep the user's hour cycle, padding and separator. The period has its own text style.
        var pattern = _culture.DateTimeFormat.ShortTimePattern;
        var hour = pattern.Contains('h') ? 'h' : 'H';
        var digits = pattern.Contains(new string(hour, 2), StringComparison.Ordinal) ? 2 : 1;
        _timeFormat = new string(hour, digits) + ":mm";
        _showPeriod = pattern.Contains('t');
        Refresh(now);
    }

    public string Time { get; private set => SetProperty(ref field, value); } = string.Empty;
    public string Period { get; private set => SetProperty(ref field, value); } = string.Empty;
    public string ShortDate { get; private set => SetProperty(ref field, value); } = string.Empty;
    public string FullDate { get; private set => SetProperty(ref field, value); } = string.Empty;
    public double HourAngle { get; private set => SetProperty(ref field, value); }
    public double MinuteAngle { get; private set => SetProperty(ref field, value); }
    public IReadOnlyList<DayItem> Week { get; private set => SetProperty(ref field, value); } = [];

    public void Refresh(DateTime now)
    {
        Time = now.ToString(_timeFormat, _culture);
        Period = _showPeriod ? now.ToString("tt", _culture) : string.Empty;
        HourAngle = (now.Hour % 12) * 30 + now.Minute * 0.5;
        MinuteAngle = now.Minute * 6;

        if (_displayedDate == now.Date)
            return;

        _displayedDate = now.Date;
        ShortDate = now.ToString("ddd, d MMM", _culture);
        FullDate = now.ToString("dddd, d MMMM", _culture);
        Week = BuildWeek(now.Date);
    }

    private DayItem[] BuildWeek(DateTime today)
    {
        var format = _culture.DateTimeFormat;
        var todayIndex = (today.DayOfWeek - format.FirstDayOfWeek + 7) % 7;
        var days = new DayItem[7];
        for (var i = 0; i < days.Length; i++)
        {
            var date = today.AddDays(i - todayIndex);
            days[i] = new DayItem(
                format.GetShortestDayName(date.DayOfWeek),
                date.ToString("%d", _culture),
                i == todayIndex,
                date.ToString("D", _culture));
        }

        return days;
    }
}
