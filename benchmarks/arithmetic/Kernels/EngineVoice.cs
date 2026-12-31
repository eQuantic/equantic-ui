namespace GameArithmetic.Kernels;

/// <summary>
/// An engine's sound computed sample by sample: four cylinders fire into a pipe and a box, which are delay
/// lines, through five filters, with noise for the air.
/// </summary>
public sealed class EngineVoice(double rate)
{
    private const int Line = 4096;

    private readonly double[] _fires = [0.0, 0.25, 0.5, 0.75];
    private readonly double[] _last = new double[4];
    private readonly double[] _pipe = new double[Line];
    private readonly double[] _box = new double[Line];
    private readonly Band _low = new(rate, 1200.0, 0.75);
    private readonly Band _high = new(rate, 3000.0, 0.7);
    private readonly Band _air = new(rate, 420.0, 1.6);
    private readonly Band _gas = new(rate, 1500.0, 0.8);
    private readonly Band _rasp = new(rate, 900.0, 0.8);

    private uint _seed = 1234567;
    private int _at;
    private double _phase;
    private double _speed = 900.0;
    private double _before;
    private double _level;

    public double Sum { get; private set; }

    private double Noise()
    {
        _seed ^= _seed << 13;
        _seed ^= _seed >> 17;
        _seed ^= _seed << 5;
        return _seed / 2147483648.0 - 1.0;
    }

    /// <summary>Fills a block, as the sound's thread asks for one.</summary>
    public void Fill(double[] block, double speed, double load)
    {
        for (var i = 0; i < block.Length; i++)
        {
            _speed += (speed - _speed) * 0.0008;
            _phase += _speed / 120.0 / rate;
            if (_phase >= 1.0) _phase -= 1.0;

            var pulse = 0.0;
            for (var c = 0; c < 4; c++)
            {
                var since = _phase - _fires[c];
                if (since < 0.0) since += 1.0;
                var beat = since < 0.12 ? Math.Sin(since / 0.12 * Math.PI) * (0.35 + 0.65 * load) : 0.0;
                _last[c] += (beat - _last[c]) * 0.35;
                pulse += _last[c];
            }

            var noise = Noise();
            var gas = _gas.Run(noise) * pulse * 0.4;
            var back = _pipe[(_at - 240) & (Line - 1)];
            var front = pulse + gas - back * 0.55;
            _pipe[_at] = front;
            var room = _box[(_at - 611) & (Line - 1)] * 0.4 + _box[(_at - 890) & (Line - 1)] * 0.25;
            _box[_at] = back + room * 0.6;
            _at = (_at + 1) & (Line - 1);

            var tone = _low.Run(front + room) + _high.Run(back) * 0.4 + _air.Run(noise) * 0.1 * load;
            tone += _rasp.Run(tone * tone) * 0.3;
            _level += (tone - _level) * 0.002;
            var out1 = Math.Tanh((tone - _level) * 1.6);
            block[i] = out1 * 0.7 + _before * 0.3;
            _before = out1;
        }

        Sum += Math.Abs(block[0]) + Math.Abs(block[block.Length - 1]);
    }
}
