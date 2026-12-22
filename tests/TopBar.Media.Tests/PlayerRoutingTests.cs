using Xunit;

namespace TopBar.Media.Tests;

public sealed class PlayerRoutingTests
{
    [Theory]
    [InlineData("010", -1, 0, 0, 1)] // Paused Windows player and playing browser
    [InlineData("010", 0, 1, 1, 0)]  // An explicit pause remains pinned
    [InlineData("010", 4, 0, 0, 1)]  // A closed pin no longer suppresses music
    [InlineData("111", -1, 1, 2, 1)]
    [InlineData("110", -1, 2, 1, 1)]
    [InlineData("000", -1, 2, 1, 2)]
    [InlineData("000", -1, -1, 1, 1)]
    [InlineData("00", -1, -1, -1, 0)]
    [InlineData("", -1, -1, -1, -1)]
    public void PrefersExplicitSelectionThenPlayingSessions(string states, int pinned, int current,
        int previous, int expected)
    {
        var playing = states.Select(s => s == '1').ToArray();
        Assert.Equal(expected, PlayerRouting.Choose(playing, pinned, current, previous));
    }

    [Theory]
    [InlineData(@"C:\Applications\Spotify.exe", "Spotify")]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", "Spotify")]
    [InlineData("AppleInc.AppleMusic_nzyj5cx40ttqa!App", "Apple Music")]
    [InlineData("music.youtube.com", "YouTube Music")]
    [InlineData("YouTube Music.exe", "YouTube Music")]
    [InlineData("chrome.exe", "Google Chrome")]
    [InlineData("Chrome.12AB34CD", "Google Chrome")]
    [InlineData("MSEdge", "Microsoft Edge")]
    [InlineData("Microsoft.MicrosoftEdge_8wekyb3d8bbwe!MicrosoftEdge", "Microsoft Edge")]
    [InlineData("Mozilla.Firefox_xyz!Browser", "Mozilla Firefox")]
    [InlineData("Brave.exe", "Brave")]
    [InlineData("Local_Player.exe", "Local_Player")]
    [InlineData("MySpotifyVisualizer.exe", "MySpotifyVisualizer")]
    [InlineData(null, "Media player")]
    public void IdentifiesOnlyWhatTheApplicationIdDiscloses(string? source, string expected) =>
        Assert.Equal(expected, PlayerRouting.Name(source));
}
