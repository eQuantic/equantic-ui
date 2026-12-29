// Written by singles.py from Kernels/VectorVehicle.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>
/// A car on four springs with tyre forces, written with vectors as C# is written: each step makes some
/// two hundred of them, which cost .NET nothing on the stack and are objects in a browser.
/// </summary>
public sealed class VectorVehicleF
{
    private static readonly Vec3F Up = new(0.0f, 1.0f, 0.0f);

    private readonly GroundF _ground;
    private readonly float[] _slope = new float[2];
    private readonly WheelF[] _wheels =
    [
        new(new Vec3F(-ChassisF.HalfWidth, ChassisF.Hang, ChassisF.Front), true, false),
        new(new Vec3F(ChassisF.HalfWidth, ChassisF.Hang, ChassisF.Front), true, false),
        new(new Vec3F(-ChassisF.HalfWidth, ChassisF.Hang, ChassisF.Rear), false, true),
        new(new Vec3F(ChassisF.HalfWidth, ChassisF.Hang, ChassisF.Rear), false, true),
    ];

    private Vec3F _place;
    private Vec3F _speed;
    private Vec3F _spin;
    private TurnF _turn = new(0.0f, 0.0f, 0.0f, 1.0f);

    public VectorVehicleF(GroundF ground, float x, float z)
    {
        _ground = ground;
        _place = new Vec3F(x, ground.Read(x, z, _slope) + 0.85f, z);
    }

    public float Sum => _place.X + _place.Y + _place.Z + _speed.X + _speed.Y + _speed.Z + _turn.W;

    public void Step(float time, float throttle, float brake, float steer)
    {
        var force = Up * (-ChassisF.Mass * ChassisF.Gravity) - _speed * (ChassisF.Drag * MathF.Sqrt(_speed.Dot(_speed)));
        var torque = new Vec3F(0.0f, 0.0f, 0.0f);
        foreach (var wheel in _wheels)
        {
            var arm = _turn.Rotate(wheel.Mount);
            var at = _place + arm;
            var gap = at.Y - _ground.Read(at.X, at.Z, _slope);
            var squash = ChassisF.Rest + ChassisF.Radius - gap;
            var push = wheel.Drives ? throttle * 900.0f : 0.0f;
            if (squash <= 0.0f)
            {
                wheel.Load = 0.0f;
                wheel.Spin += push / ChassisF.WheelInertia * time;
                continue;
            }

            var normal = new Vec3F(-_slope[0], 1.0f, -_slope[1]).Normalized();
            var velocity = _speed + _spin.Cross(arm);
            wheel.Load = MathF.Max(0.0f, ChassisF.Stiffness * squash - ChassisF.Damping * velocity.Dot(normal));

            var angle = wheel.Steers ? steer : 0.0f;
            var facing = _turn.Rotate(new Vec3F(MathF.Sin(angle), 0.0f, MathF.Cos(angle)));
            var forward = (facing - normal * facing.Dot(normal)).Normalized();
            var side = normal.Cross(forward);
            var along = velocity.Dot(forward);
            var across = velocity.Dot(side);

            var pace = MathF.Max(MathF.Abs(along), 3.0f);
            var slip = (wheel.Spin * ChassisF.Radius - along) / pace;
            var drift = MathF.Atan2(across, MathF.Abs(along) + 0.5f);
            var limit = ChassisF.Grip * wheel.Load;
            var pull = limit * MathF.Sin(1.6f * MathF.Atan(9.0f * slip));
            var hold = -limit * MathF.Sin(1.4f * MathF.Atan(8.0f * drift));
            var total = MathF.Sqrt(pull * pull + hold * hold);
            if (total > limit)
            {
                pull *= limit / total;
                hold *= limit / total;
            }

            var contact = normal * wheel.Load + forward * pull + side * hold;
            force += contact;
            torque += (arm - normal * (ChassisF.Radius * 0.5f)).Cross(contact);

            var stop = Math.Clamp(wheel.Spin * 400.0f, -brake * 1400.0f, brake * 1400.0f);
            wheel.Spin += (push - stop - pull * ChassisF.Radius) / ChassisF.WheelInertia * time / (1.0f + limit * ChassisF.Bite / pace * time);
        }

        _speed += force * (time / ChassisF.Mass);
        var inside = _turn.Unrotate(torque);
        var gain = new Vec3F(inside.X / ChassisF.PitchInertia, inside.Y / ChassisF.YawInertia, inside.Z / ChassisF.RollInertia);
        _spin = (_spin + _turn.Rotate(gain) * time) * (1.0f - 0.6f * time);
        _place += _speed * time;
        _turn = _turn.Spun(_spin, time);
    }
}
