// Written by singles.py from Kernels/Turn.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>An orientation, as a unit quaternion.</summary>
public readonly record struct TurnF(float X, float Y, float Z, float W)
{
    public Vec3F Rotate(Vec3F v)
    {
        var axis = new Vec3F(X, Y, Z);
        var twice = axis.Cross(v) * 2.0f;
        return v + twice * W + axis.Cross(twice);
    }

    public Vec3F Unrotate(Vec3F v) => new TurnF(-X, -Y, -Z, W).Rotate(v);

    /// <summary>The orientation after spinning at <paramref name="spin"/> for <paramref name="time"/>.</summary>
    public TurnF Spun(Vec3F spin, float time)
    {
        var half = time * 0.5f;
        var x = X + half * (spin.X * W + spin.Y * Z - spin.Z * Y);
        var y = Y + half * (spin.Y * W + spin.Z * X - spin.X * Z);
        var z = Z + half * (spin.Z * W + spin.X * Y - spin.Y * X);
        var w = W - half * (spin.X * X + spin.Y * Y + spin.Z * Z);
        var scale = 1.0f / MathF.Sqrt(x * x + y * y + z * z + w * w);
        return new TurnF(x * scale, y * scale, z * scale, w * scale);
    }
}
