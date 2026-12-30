// Written by singles.py from Kernels/Band.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>A state-variable filter, one sample at a time.</summary>
public sealed class BandF
{
    private readonly float _a1;
    private readonly float _a2;
    private readonly float _a3;
    private float _first;
    private float _second;

    public BandF(float rate, float cut, float sharpness)
    {
        var g = MathF.Tan(MathF.PI * cut / rate);
        var k = 1.0f / sharpness;
        _a1 = 1.0f / (1.0f + g * (g + k));
        _a2 = g * _a1;
        _a3 = g * _a2;
    }

    public float Run(float sample)
    {
        var high = sample - _second;
        var band = _a1 * _first + _a2 * high;
        var low = _second + _a2 * _first + _a3 * high;
        _first = 2.0f * band - _first;
        _second = 2.0f * low - _second;
        return low;
    }
}
