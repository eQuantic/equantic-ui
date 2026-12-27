namespace GameArithmetic.Kernels;

/// <summary>One wheel: where it hangs from the body, whether it steers and drives, and how fast it turns.</summary>
public sealed class Wheel(Vec3 mount, bool steers, bool drives)
{
    public Vec3 Mount { get; } = mount;
    public bool Steers { get; } = steers;
    public bool Drives { get; } = drives;
    public double Spin { get; set; }
    public double Load { get; set; }
}
