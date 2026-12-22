namespace TopBar.Focus;

/// <summary>An eight-bar miniature for electric piano, walking bass and brushes.</summary>
internal sealed class JazzTrio(int rate)
{
    private const int Tempo = 90;

    // One row per bar. Zero in the melody leaves a rest on that swung eighth.
    private static readonly int[][] Bass =
    [
        [41, 45, 48, 37], [38, 42, 45, 44], [43, 46, 50, 37], [36, 40, 43, 44],
        [45, 40, 36, 37], [38, 42, 45, 44], [43, 41, 38, 37], [36, 43, 38, 40]
    ];
    private static readonly int[][] Voicings =
    [
        [57, 60, 64, 67], [54, 60, 63, 69], [53, 58, 62, 69], [52, 58, 62, 69],
        [55, 60, 64, 71], [54, 60, 64, 69], [53, 58, 62, 69], [52, 58, 62, 69]
    ];
    private static readonly int[][] Melody =
    [
        [72, 0, 0, 76, 79, 0, 76, 72], [0, 0, 75, 74, 72, 0, 0, 69],
        [70, 0, 74, 0, 0, 77, 81, 0], [79, 76, 0, 0, 74, 0, 0, 72],
        [71, 0, 0, 72, 76, 0, 79, 76], [0, 74, 78, 0, 81, 0, 0, 0],
        [77, 0, 74, 70, 0, 0, 69, 70], [72, 0, 0, 74, 76, 0, 0, 67]
    ];

    private readonly int _beatLength = rate * 60 / Tempo;
    private readonly Random _brush = new(412);
    private readonly Tine[] _tones = new Tine[24];
    private int _beat, _frame, _voice;
    private double _bassPitch, _bassLevel, _brushLevel, _previousNoise;
    private readonly double _pluckDecay = Math.Exp(-1 / (rate * .34));
    private readonly double _brushDecay = Math.Exp(-1 / (rate * .051));
    private readonly double _pianoDecay = Math.Exp(-1 / (rate * .41));

    private struct Tine
    {
        public double Pitch, Phase, Pan, Velocity, Envelope;
        public int Age;
    }

    public (double Left, double Right) Next()
    {
        // The walking line is straight. The keys and brushes land on the last triplet of each beat.
        if (_frame == 0) Strike(false);
        if (_frame == _beatLength * 2 / 3) Strike(true);

        double t = _bassPitch * _frame;
        double bass = (Math.Sin(t) + .32 * Math.Sin(2 * t) + .105 * Math.Sin(3 * t)) * _bassLevel;
        bass *= Math.Min(1, Math.Min(_frame, _beatLength - _frame) / (rate * .012));
        _bassLevel *= _pluckDecay;

        var noise = _brush.NextDouble() * 2 - 1;
        var hiss = (noise - _previousNoise) * _brushLevel;
        _previousNoise = noise;
        _brushLevel *= _brushDecay;

        double l = bass + .73 * hiss, r = bass + hiss;
        foreach (ref var tone in _tones.AsSpan())
        {
            if (tone.Envelope < .0007) continue;
            tone.Phase += tone.Pitch;
            tone.Envelope *= _pianoDecay;
            // The bell-like upper partials recede faster than the fundamental.
            double index = .52 * tone.Envelope * tone.Envelope;
            double key = Math.Sin(tone.Phase + index * Math.Sin(2.006 * tone.Phase));
            key *= tone.Velocity * tone.Envelope * Math.Min(1, ++tone.Age / (rate * .009));
            l += key * (1 - tone.Pan);
            r += key * (1 + tone.Pan);
        }

        if (++_frame >= _beatLength)
        {
            _frame = 0;
            _beat = (_beat + 1) % (Bass.Length * 4);
        }
        return (l, r);
    }

    private void Strike(bool offbeat)
    {
        int bar = _beat / 4, quarter = _beat % 4;
        int eighth = 2 * quarter + (offbeat ? 1 : 0);
        if (!offbeat)
        {
            _bassPitch = Pitch(Bass[bar][quarter]);
            _bassLevel = quarter == 0 ? .216 : .19;
        }
        _brushLevel = offbeat ? .008 : quarter is 1 or 3 ? .022 : .012;
        if ((bar % 2 == 0 && eighth is 0 or 5) || (bar % 2 != 0 && eighth is 1 or 4))
        {
            for (int i = 0; i < 4; i++)
                Key(Voicings[bar][i], .046, (i - 1.5) * .21 - .14);
        }
        int melody = Melody[bar][eighth];
        if (melody != 0) Key(melody, offbeat ? .068 : .091, .23);
    }

    private double Pitch(int note) => Math.Tau * 440 * Math.Pow(2, (note - 69) / 12d) / rate;

    private void Key(int note, double velocity, double pan)
    {
        _tones[_voice] = new Tine { Pitch = Pitch(note), Velocity = velocity, Pan = pan, Envelope = 1 };
        _voice = (_voice + 1) % _tones.Length;
    }
}
