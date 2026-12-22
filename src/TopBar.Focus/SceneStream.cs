using NAudio.Wave;

namespace TopBar.Focus;

/// <summary>Locally synthesised stereo audio. No sample files, streaming or microphone input.</summary>
internal sealed class SceneStream : ISampleProvider
{
    private const int Rate = 48000;
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(Rate, 2);
    public volatile float Level;
    public volatile int Scene;
    private int _current;
    private float _gain;
    private readonly Keys _keys = new();
    private readonly JazzTrio _jazz = new(Rate);
    private readonly Weather _left = new(89), _right = new(417);
    private double _swell;

    public int Read(float[] buffer, int offset, int count)
    {
        var level = Level;
        var scene = Scene;
        int end = offset + count - count % 2;
        for (int i = offset; i < end; i += 2)
        {
            // Slew gain to suppress discontinuities during volume changes and scene switches.
            if (scene != _current && _gain < 0.0001f) _current = scene;
            float target = _current == scene ? level * level : 0;
            _gain += Math.Clamp(target - _gain, -0.00065f, 0.0004f);
            double left, right;
            if (_current == 0)
                (left, right) = _keys.Next();
            else if (_current == 3)
                (left, right) = _jazz.Next();
            else
            {
                double swell = .74 + .18 * Math.Sin(_swell) + .08 * Math.Sin(_swell * 1.6);
                _swell += Math.Tau / (Rate * 10.7);
                left = _left.Next(_current == 1, swell);
                right = _right.Next(_current == 1, swell);
            }
            buffer[i] = (float)Math.Clamp(left * _gain, -.96, .96);
            buffer[i + 1] = (float)Math.Clamp(right * _gain, -.96, .96);
        }
        return end - offset;
    }

    private sealed class Weather(int seed)
    {
        private readonly Random _noise = new(seed);
        private double _base, _body, _air, _drop, _phase, _pitch;

        public double Next(bool rain, double swell)
        {
            var white = _noise.NextDouble() * 2 - 1;
            // Difference of low-pass filters rolls off both DC and high-frequency hiss.
            _base += .005 * (white - _base);
            _body += .047 * (white - _body);
            _air += .44 * (white - _air);
            if (!rain)
                return ((_body - _base) * 1.65 + (_air - _body) * .032) * swell;

            if (_noise.NextDouble() < .00034)
            {
                _phase = 0;
                _pitch = .075 + .23 * _noise.NextDouble();
                _drop = .045 + .09 * _noise.NextDouble();
            }
            _phase += _pitch;
            _drop *= .9975;
            return (_air - _body) * .19 + (_body - _base) * (.44 + .3 * swell) + Math.Sin(_phase) * _drop;
        }
    }

    private sealed class Keys
    {
        // Eight slow bars. Voices overlap the bar boundary and two cross-fed taps supply the tail.
        private static readonly int[][] Score =
        [
            [41, 53, 60, 64, 69, 67, 64, 60], [36, 52, 59, 64, 67, 62, 59,  0],
            [38, 53, 57, 60, 64, 69, 65, 60], [40, 55, 59, 62, 67, 64, 62,  0],
            [41, 53, 60, 64, 67, 72, 69, 64], [45, 52, 60, 64, 71, 67, 64, 60],
            [38, 53, 57, 64, 65, 60, 57,  0], [43, 53, 60, 62, 69, 67, 62,  0]
        ];
        private const int Step = Rate * 30 / 68;
        private readonly Voice[] _voices = new Voice[16];
        private readonly double[] _delayL = new double[Step * 3 / 2], _delayR = new double[Step * 2];
        private int _l, _r, _position, _beat;

        private struct Voice
        {
            public double Phase, Pitch, Gain, Decay, Pan;
            public int Age;
        }

        public (double, double) Next()
        {
            if (_position++ == 0)
            {
                int slot = _beat % 8;
                int key = Score[_beat / 8][slot];
                if (key != 0)
                {
                    _voices[_beat % _voices.Length] = new Voice
                    {
                        Pitch = Math.Tau * 440 * Math.Pow(2, (key - 69) / 12d) / Rate,
                        Gain = slot == 0 ? .21 : slot == 4 ? .15 : .1,
                        Decay = Math.Exp(-1d / (Rate * (slot == 0 ? 1.3 : .9))),
                        Pan = slot == 0 ? 0 : .32 * Math.Sin(_beat * 2.2)
                    };
                }
                _beat = (_beat + 1) % (Score.Length * 8);
            }
            if (_position == Step) _position = 0;

            double l = 0, r = 0;
            foreach (ref var voice in _voices.AsSpan())
            {
                if (voice.Gain < .00004) continue;
                voice.Phase += voice.Pitch;
                voice.Gain *= voice.Decay;
                double phase = voice.Phase;
                double note = Math.Sin(phase) + .18 * Math.Sin(2.002 * phase) + .05 * Math.Sin(3 * phase);
                double amplitude = voice.Gain * Math.Min(1, ++voice.Age / 960d);
                l += note * amplitude * (1 - voice.Pan);
                r += note * amplitude * (1 + voice.Pan);
            }
            var echoL = _delayL[_l];
            var echoR = _delayR[_r];
            _delayL[_l] = l + .33 * echoR;
            _delayR[_r] = r + .33 * echoL;
            if (++_l == _delayL.Length) _l = 0;
            if (++_r == _delayR.Length) _r = 0;
            return (l + .24 * echoL, r + .24 * echoR);
        }
    }
}
