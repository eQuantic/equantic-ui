namespace GameArithmetic.Kernels;

/// <summary>A state-variable filter, one sample at a time.</summary>
public sealed class Band
{
    private readonly double _a1;
    private readonly double _a2;
    private readonly double _a3;
    private double _first;
    private double _second;

    public Band(double rate, double cut, double sharpness)
    {
        var g = Math.Tan(Math.PI * cut / rate);
        var k = 1.0 / sharpness;
        _a1 = 1.0 / (1.0 + g * (g + k));
        _a2 = g * _a1;
        _a3 = g * _a2;
    }

    public double Run(double sample)
    {
        var high = sample - _second;
        var band = _a1 * _first + _a2 * high;
        var low = _second + _a2 * _first + _a3 * high;
        _first = 2.0 * band - _first;
        _second = 2.0 * low - _second;
        return low;
    }
}
