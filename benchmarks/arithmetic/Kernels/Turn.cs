namespace GameArithmetic.Kernels;

/// <summary>An orientation, as a unit quaternion.</summary>
public readonly record struct Turn(double X, double Y, double Z, double W)
{
    public Vec3 Rotate(Vec3 v)
    {
        var axis = new Vec3(X, Y, Z);
        var twice = axis.Cross(v) * 2.0;
        return v + twice * W + axis.Cross(twice);
    }

    public Vec3 Unrotate(Vec3 v) => new Turn(-X, -Y, -Z, W).Rotate(v);

    /// <summary>The orientation after spinning at <paramref name="spin"/> for <paramref name="time"/>.</summary>
    public Turn Spun(Vec3 spin, double time)
    {
        var half = time * 0.5;
        var x = X + half * (spin.X * W + spin.Y * Z - spin.Z * Y);
        var y = Y + half * (spin.Y * W + spin.Z * X - spin.X * Z);
        var z = Z + half * (spin.Z * W + spin.X * Y - spin.Y * X);
        var w = W - half * (spin.X * X + spin.Y * Y + spin.Z * Z);
        var scale = 1.0 / Math.Sqrt(x * x + y * y + z * z + w * w);
        return new Turn(x * scale, y * scale, z * scale, w * scale);
    }
}
