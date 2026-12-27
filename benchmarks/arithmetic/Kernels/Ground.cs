namespace GameArithmetic.Kernels;

/// <summary>A ground kept as a grid of heights, read between its points: what a course is to a wheel.</summary>
public sealed class Ground
{
    public const int Side = 257;
    public const double Cell = 4.0;

    private readonly double[] _heights = new double[Side * Side];

    public Ground()
    {
        for (var row = 0; row < Side; row++)
            for (var column = 0; column < Side; column++)
                _heights[row * Side + column] =
                    3.0 * Math.Sin(column * 0.07) * Math.Cos(row * 0.05) + 0.15 * Math.Sin(column * 0.9 + row * 0.7);
    }

    /// <summary>The height at a place, and into <paramref name="slope"/> how much it climbs along each axis.</summary>
    public double Read(double x, double z, double[] slope)
    {
        var across = x / Cell + Side / 2;
        var down = z / Cell + Side / 2;
        var column = Math.Clamp((int)Math.Floor(across), 0, Side - 2);
        var row = Math.Clamp((int)Math.Floor(down), 0, Side - 2);
        var u = across - column;
        var v = down - row;
        var at = row * Side + column;
        var a = _heights[at];
        var b = _heights[at + 1];
        var c = _heights[at + Side];
        var d = _heights[at + Side + 1];
        slope[0] = ((b - a) * (1.0 - v) + (d - c) * v) / Cell;
        slope[1] = ((c - a) * (1.0 - u) + (d - b) * u) / Cell;
        return (a * (1.0 - u) + b * u) * (1.0 - v) + (c * (1.0 - u) + d * u) * v;
    }
}
