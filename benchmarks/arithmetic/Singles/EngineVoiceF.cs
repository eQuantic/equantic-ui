// Written by singles.py from Kernels/EngineVoice.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>
/// An engine's sound computed sample by sample: four cylinders fire into a pipe and a box, which are delay
/// lines, through five filters, with noise for the air.
/// </summary>
public sealed class EngineVoiceF(float rate)
{
    private const int Line = 4096;

    private readonly float[] _fires = [0.0f, 0.25f, 0.5f, 0.75f];
    private readonly float[] _last = new float[4];
    private readonly float[] _pipe = new float[Line];
    private readonly float[] _box = new float[Line];
    private readonly BandF _low = new(rate, 1200.0f, 0.75f);
    private readonly BandF _high = new(rate, 3000.0f, 0.7f);
    private readonly BandF _air = new(rate, 420.0f, 1.6f);
    private readonly BandF _gas = new(rate, 1500.0f, 0.8f);
    private readonly BandF _rasp = new(rate, 900.0f, 0.8f);

    private uint _seed = 1234567;
    private int _at;
    private float _phase;
    private float _speed = 900.0f;
    private float _before;
    private float _level;

    public float Sum { get; private set; }

    private float Noise()
    {
        _seed ^= _seed << 13;
        _seed ^= _seed >> 17;
        _seed ^= _seed << 5;
        return _seed / 2147483648.0f - 1.0f;
    }

    /// <summary>Fills a block, as the sound's thread asks for one.</summary>
    public void Fill(float[] block, float speed, float load)
    {
        for (var i = 0; i < block.Length; i++)
        {
            _speed += (speed - _speed) * 0.0008f;
            _phase += _speed / 120.0f / rate;
            if (_phase >= 1.0f) _phase -= 1.0f;

            var pulse = 0.0f;
            for (var c = 0; c < 4; c++)
            {
                var since = _phase - _fires[c];
                if (since < 0.0f) since += 1.0f;
                var beat = since < 0.12f ? MathF.Sin(since / 0.12f * MathF.PI) * (0.35f + 0.65f * load) : 0.0f;
                _last[c] += (beat - _last[c]) * 0.35f;
                pulse += _last[c];
            }

            var noise = Noise();
            var gas = _gas.Run(noise) * pulse * 0.4f;
            var back = _pipe[(_at - 240) & (Line - 1)];
            var front = pulse + gas - back * 0.55f;
            _pipe[_at] = front;
            var room = _box[(_at - 611) & (Line - 1)] * 0.4f + _box[(_at - 890) & (Line - 1)] * 0.25f;
            _box[_at] = back + room * 0.6f;
            _at = (_at + 1) & (Line - 1);

            var tone = _low.Run(front + room) + _high.Run(back) * 0.4f + _air.Run(noise) * 0.1f * load;
            tone += _rasp.Run(tone * tone) * 0.3f;
            _level += (tone - _level) * 0.002f;
            var out1 = MathF.Tanh((tone - _level) * 1.6f);
            block[i] = out1 * 0.7f + _before * 0.3f;
            _before = out1;
        }

        Sum += MathF.Abs(block[0]) + MathF.Abs(block[block.Length - 1]);
    }
}
