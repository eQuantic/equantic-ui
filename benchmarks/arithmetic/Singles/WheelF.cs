// Written by singles.py from Kernels/Wheel.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>One wheel: where it hangs from the body, whether it steers and drives, and how fast it turns.</summary>
public sealed class WheelF(Vec3F mount, bool steers, bool drives)
{
    public Vec3F Mount { get; } = mount;
    public bool Steers { get; } = steers;
    public bool Drives { get; } = drives;
    public float Spin { get; set; }
    public float Load { get; set; }
}
