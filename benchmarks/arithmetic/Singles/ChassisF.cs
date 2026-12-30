// Written by singles.py from Kernels/Chassis.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>The figures both vehicles share: the same car, written in two styles.</summary>
public static class ChassisF
{
    public const float Mass = 1200.0f;
    public const float Gravity = 9.81f;
    public const float HalfWidth = 0.78f;
    public const float Front = 1.25f;
    public const float Rear = -1.3f;
    public const float Hang = -0.25f;
    public const float Radius = 0.32f;
    public const float Rest = 0.35f;
    public const float Stiffness = 42000.0f;
    public const float Damping = 3600.0f;
    public const float Grip = 1.15f;
    public const float WheelInertia = 1.4f;
    /// <summary>How sharply the tyre answers a slip, which the wheel's step divides by so it stays steady at 240 Hz.</summary>
    public const float Bite = 1.6f * 9.0f * Radius * Radius / WheelInertia;
    public const float PitchInertia = 1900.0f;
    public const float YawInertia = 2100.0f;
    public const float RollInertia = 520.0f;
    public const float Drag = 0.62f;
}
