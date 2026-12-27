namespace GameArithmetic.Kernels;

/// <summary>The figures both vehicles share: the same car, written in two styles.</summary>
public static class Chassis
{
    public const double Mass = 1200.0;
    public const double Gravity = 9.81;
    public const double HalfWidth = 0.78;
    public const double Front = 1.25;
    public const double Rear = -1.3;
    public const double Hang = -0.25;
    public const double Radius = 0.32;
    public const double Rest = 0.35;
    public const double Stiffness = 42000.0;
    public const double Damping = 3600.0;
    public const double Grip = 1.15;
    public const double WheelInertia = 1.4;
    /// <summary>How sharply the tyre answers a slip, which the wheel's step divides by so it stays steady at 240 Hz.</summary>
    public const double Bite = 1.6 * 9.0 * Radius * Radius / WheelInertia;
    public const double PitchInertia = 1900.0;
    public const double YawInertia = 2100.0;
    public const double RollInertia = 520.0;
    public const double Drag = 0.62;
}
