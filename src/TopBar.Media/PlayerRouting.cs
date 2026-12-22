namespace TopBar.Media;

internal static class PlayerRouting
{
    // A pin is intentional, even when paused. In automatic mode, a paused
    // Windows default must never mask another session that is playing.
    internal static int Choose(bool[] playing, int pin, int current, int previous)
    {
        bool Available(int index) => index >= 0 && index < playing.Length;
        if (Available(pin)) return pin;
        if (Available(current) && playing[current]) return current;
        if (Available(previous) && playing[previous]) return previous;
        int active = Array.IndexOf(playing, true);
        if (active >= 0) return active;
        if (Available(current)) return current;
        if (Available(previous)) return previous;
        return playing.Length > 0 ? 0 : -1;
    }

    // Identify only what Windows reports. A browser ID never identifies
    // a particular website, and a song title is not a reliable app name.
    internal static string Name(string? sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId)) return "Media player";
        var app = System.IO.Path.GetFileName(sourceId.Trim()).Split('!')[0];
        if (app.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) app = app[..^4];
        if (sourceId.Contains('!')) app = app.Split('_')[0];
        string id = string.Concat(app.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        if (id.Length == 0) return "Media player";
        if (id is "spotify" or "spotifyabspotifymusic" or "spotifyspotify") return "Spotify";
        if (id is "applemusic" or "appleincapplemusic") return "Apple Music";
        if (id is "youtubemusic" or "googleyoutubemusic" or "musicyoutubecom" or
            "comgoogleandroidappsyoutubemusic") return "YouTube Music";
        if (id is "chrome" or "googlechrome" || app.StartsWith("Chrome.", StringComparison.OrdinalIgnoreCase))
            return "Google Chrome";
        if (id is "msedge" or "microsoftmicrosoftedge" or "microsoftedge" ||
            app.StartsWith("MSEdge.", StringComparison.OrdinalIgnoreCase))
            return "Microsoft Edge";
        if (id is "firefox" or "mozillafirefox" || app.StartsWith("Firefox.", StringComparison.OrdinalIgnoreCase))
            return "Mozilla Firefox";
        if (id is "brave" or "bravesoftwarebravebrowser") return "Brave";
        return app;
    }
}
