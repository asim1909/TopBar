using Xunit;

namespace TopBar.Focus.Tests;

public sealed class SceneTests
{
    [Fact]
    public void SelectingAllScenesChangesTheLabelWithoutStartingPlayback()
    {
        using var hub = new FocusHub();
        string[] names = ["Study", "Rain", "Calm", "Jazz"];
        for (var i = 0; i < names.Length; i++)
        {
            hub.Scene = i;
            Assert.Equal(names[i], hub.SceneName);
            Assert.False(hub.IsPlaying);
        }
        hub.Scene = 4;
        Assert.Equal("Jazz", hub.SceneName);
    }

    [Fact]
    public void JazzRhythmIsIndependentOfAudioBufferSize()
    {
        var single = new SceneStream { Scene = 3, Level = .75f };
        var chunks = new SceneStream { Scene = 3, Level = .75f };
        float[] a = new float[144000], b = new float[a.Length];
        single.Read(a, 0, a.Length);
        for (int start = 0; start < b.Length; start += 1024)
            chunks.Read(b, start, Math.Min(1024, b.Length - start));

        Assert.True(a.AsSpan().SequenceEqual(b));
    }

    [Fact]
    public void WalkingBassMovesFromFToAOnSecondQuarterNote()
    {
        var stream = new SceneStream { Scene = 3, Level = 1 };
        float[] audio = new float[128000];
        stream.Read(audio, 0, audio.Length);

        const double f = 87.307, a = 110;
        Assert.True(Strength(0, f) > 3 * Strength(0, a));
        Assert.True(Strength(1, a) > 3 * Strength(1, f));

        // Project each note's sustain on both expected fundamental frequencies.
        double Strength(int beat, double hz)
        {
            double x = 0, y = 0;
            for (int i = 3600; i < 25200; i++)
            {
                var sample = audio[2 * (beat * 32000 + i)];
                var phase = Math.Tau * hz * i / 48000;
                x += sample * Math.Cos(phase);
                y += sample * Math.Sin(phase);
            }
            return Math.Sqrt(x * x + y * y);
        }
    }
}
