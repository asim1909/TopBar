namespace TopBar.Media;

/// <summary>Projects Windows media timeline data without polling the player.</summary>
internal readonly record struct PlaybackPosition(double Fraction, string Elapsed, string Duration)
{
    public static PlaybackPosition? At(TimeSpan start, TimeSpan end, TimeSpan position,
        DateTimeOffset reportedAt, DateTimeOffset now, double rate, bool playing)
    {
        if (end <= start) return null;
        double duration = end.TotalSeconds - start.TotalSeconds;
        if (duration <= 0) return null;
        double elapsed = position.TotalSeconds - start.TotalSeconds;
        if (playing && reportedAt > DateTimeOffset.UnixEpoch && reportedAt < now && double.IsFinite(rate))
            elapsed += (now - reportedAt).TotalSeconds * rate;

        elapsed = Math.Clamp(elapsed, 0, duration);
        return new PlaybackPosition(elapsed / duration, Format(elapsed), Format(duration));
    }

    private static string Format(double seconds)
    {
        long s = (long)seconds;
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }
}
