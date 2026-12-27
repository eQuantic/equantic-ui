namespace GameArithmetic.Kernels;

/// <summary>
/// A car on four springs with tyre forces, written with vectors as C# is written: each step makes some
/// two hundred of them, which cost .NET nothing on the stack and are objects in a browser.
/// </summary>
public sealed class VectorVehicle
{
    private static readonly Vec3 Up = new(0.0, 1.0, 0.0);

    private readonly Ground _ground;
    private readonly double[] _slope = new double[2];
    private readonly Wheel[] _wheels =
    [
        new(new Vec3(-Chassis.HalfWidth, Chassis.Hang, Chassis.Front), true, false),
        new(new Vec3(Chassis.HalfWidth, Chassis.Hang, Chassis.Front), true, false),
        new(new Vec3(-Chassis.HalfWidth, Chassis.Hang, Chassis.Rear), false, true),
        new(new Vec3(Chassis.HalfWidth, Chassis.Hang, Chassis.Rear), false, true),
    ];

    private Vec3 _place;
    private Vec3 _speed;
    private Vec3 _spin;
    private Turn _turn = new(0.0, 0.0, 0.0, 1.0);

    public VectorVehicle(Ground ground, double x, double z)
    {
        _ground = ground;
        _place = new Vec3(x, ground.Read(x, z, _slope) + 0.85, z);
    }

    public double Sum => _place.X + _place.Y + _place.Z + _speed.X + _speed.Y + _speed.Z + _turn.W;

    public void Step(double time, double throttle, double brake, double steer)
    {
        var force = Up * (-Chassis.Mass * Chassis.Gravity) - _speed * (Chassis.Drag * Math.Sqrt(_speed.Dot(_speed)));
        var torque = new Vec3(0.0, 0.0, 0.0);
        foreach (var wheel in _wheels)
        {
            var arm = _turn.Rotate(wheel.Mount);
            var at = _place + arm;
            var gap = at.Y - _ground.Read(at.X, at.Z, _slope);
            var squash = Chassis.Rest + Chassis.Radius - gap;
            var push = wheel.Drives ? throttle * 900.0 : 0.0;
            if (squash <= 0.0)
            {
                wheel.Load = 0.0;
                wheel.Spin += push / Chassis.WheelInertia * time;
                continue;
            }

            var normal = new Vec3(-_slope[0], 1.0, -_slope[1]).Normalized();
            var velocity = _speed + _spin.Cross(arm);
            wheel.Load = Math.Max(0.0, Chassis.Stiffness * squash - Chassis.Damping * velocity.Dot(normal));

            var angle = wheel.Steers ? steer : 0.0;
            var facing = _turn.Rotate(new Vec3(Math.Sin(angle), 0.0, Math.Cos(angle)));
            var forward = (facing - normal * facing.Dot(normal)).Normalized();
            var side = normal.Cross(forward);
            var along = velocity.Dot(forward);
            var across = velocity.Dot(side);

            var pace = Math.Max(Math.Abs(along), 3.0);
            var slip = (wheel.Spin * Chassis.Radius - along) / pace;
            var drift = Math.Atan2(across, Math.Abs(along) + 0.5);
            var limit = Chassis.Grip * wheel.Load;
            var pull = limit * Math.Sin(1.6 * Math.Atan(9.0 * slip));
            var hold = -limit * Math.Sin(1.4 * Math.Atan(8.0 * drift));
            var total = Math.Sqrt(pull * pull + hold * hold);
            if (total > limit)
            {
                pull *= limit / total;
                hold *= limit / total;
            }

            var contact = normal * wheel.Load + forward * pull + side * hold;
            force += contact;
            torque += (arm - normal * (Chassis.Radius * 0.5)).Cross(contact);

            var stop = Math.Clamp(wheel.Spin * 400.0, -brake * 1400.0, brake * 1400.0);
            wheel.Spin += (push - stop - pull * Chassis.Radius) / Chassis.WheelInertia * time / (1.0 + limit * Chassis.Bite / pace * time);
        }

        _speed += force * (time / Chassis.Mass);
        var inside = _turn.Unrotate(torque);
        var gain = new Vec3(inside.X / Chassis.PitchInertia, inside.Y / Chassis.YawInertia, inside.Z / Chassis.RollInertia);
        _spin = (_spin + _turn.Rotate(gain) * time) * (1.0 - 0.6 * time);
        _place += _speed * time;
        _turn = _turn.Spun(_spin, time);
    }
}
