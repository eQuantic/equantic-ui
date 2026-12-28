// Written by singles.py from Kernels/Vec3.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>A direction or a place, as an app writes one: a value with operators.</summary>
public readonly record struct Vec3F(float X, float Y, float Z)
{
    public static Vec3F operator +(Vec3F a, Vec3F b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Vec3F operator -(Vec3F a, Vec3F b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Vec3F operator *(Vec3F a, float scale) => new(a.X * scale, a.Y * scale, a.Z * scale);

    public float Dot(Vec3F other) => X * other.X + Y * other.Y + Z * other.Z;

    public Vec3F Cross(Vec3F other) =>
        new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);

    public Vec3F Normalized() => this * (1.0f / MathF.Sqrt(Dot(this)));
}
