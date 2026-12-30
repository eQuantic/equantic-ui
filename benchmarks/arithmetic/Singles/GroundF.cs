// Written by singles.py from Kernels/Ground.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>A ground kept as a grid of heights, read between its points: what a course is to a wheel.</summary>
public sealed class GroundF
{
    public const int Side = 257;
    public const float Cell = 4.0f;

    private readonly float[] _heights = new float[Side * Side];

    public GroundF()
    {
        for (var row = 0; row < Side; row++)
            for (var column = 0; column < Side; column++)
                _heights[row * Side + column] =
                    3.0f * MathF.Sin(column * 0.07f) * MathF.Cos(row * 0.05f) + 0.15f * MathF.Sin(column * 0.9f + row * 0.7f);
    }

    /// <summary>The height at a place, and into <paramref name="slope"/> how much it climbs along each axis.</summary>
    public float Read(float x, float z, float[] slope)
    {
        var across = x / Cell + Side / 2;
        var down = z / Cell + Side / 2;
        var column = Math.Clamp((int)MathF.Floor(across), 0, Side - 2);
        var row = Math.Clamp((int)MathF.Floor(down), 0, Side - 2);
        var u = across - column;
        var v = down - row;
        var at = row * Side + column;
        var a = _heights[at];
        var b = _heights[at + 1];
        var c = _heights[at + Side];
        var d = _heights[at + Side + 1];
        slope[0] = ((b - a) * (1.0f - v) + (d - c) * v) / Cell;
        slope[1] = ((c - a) * (1.0f - u) + (d - b) * u) / Cell;
        return (a * (1.0f - u) + b * u) * (1.0f - v) + (c * (1.0f - u) + d * u) * v;
    }
}
