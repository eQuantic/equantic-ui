namespace GameArithmetic.Kernels;

/// <summary>
/// The same car as <see cref="VectorVehicle"/>, step for step, written with loose numbers and arrays: what
/// someone writes once vectors have proved too slow.
/// </summary>
public sealed class FlatVehicle
{
    private readonly Ground _ground;
    private readonly double[] _slope = new double[2];
    private readonly double[] _mountX = [-Chassis.HalfWidth, Chassis.HalfWidth, -Chassis.HalfWidth, Chassis.HalfWidth];
    private readonly double[] _mountZ = [Chassis.Front, Chassis.Front, Chassis.Rear, Chassis.Rear];
    private readonly double[] _wheelSpin = new double[4];

    private double _px, _py, _pz;
    private double _vx, _vy, _vz;
    private double _wx, _wy, _wz;
    private double _qx, _qy, _qz, _qw = 1.0;

    public FlatVehicle(Ground ground, double x, double z)
    {
        _ground = ground;
        _px = x;
        _py = ground.Read(x, z, _slope) + 0.85;
        _pz = z;
    }

    public double Sum => _px + _py + _pz + _vx + _vy + _vz + _qw;

    public void Step(double time, double throttle, double brake, double steer)
    {
        // The body's axes, once a step, instead of a rotation for each vector.
        double rx = 1.0 - 2.0 * (_qy * _qy + _qz * _qz), ry = 2.0 * (_qx * _qy + _qz * _qw), rz = 2.0 * (_qx * _qz - _qy * _qw);
        double ux = 2.0 * (_qx * _qy - _qz * _qw), uy = 1.0 - 2.0 * (_qx * _qx + _qz * _qz), uz = 2.0 * (_qy * _qz + _qx * _qw);
        double fx = 2.0 * (_qx * _qz + _qy * _qw), fy = 2.0 * (_qy * _qz - _qx * _qw), fz = 1.0 - 2.0 * (_qx * _qx + _qy * _qy);

        var drag = Chassis.Drag * Math.Sqrt(_vx * _vx + _vy * _vy + _vz * _vz);
        double forceX = -_vx * drag, forceY = -Chassis.Mass * Chassis.Gravity - _vy * drag, forceZ = -_vz * drag;
        double torqueX = 0.0, torqueY = 0.0, torqueZ = 0.0;

        for (var i = 0; i < 4; i++)
        {
            double mx = _mountX[i], mz = _mountZ[i];
            var ax = rx * mx + ux * Chassis.Hang + fx * mz;
            var ay = ry * mx + uy * Chassis.Hang + fy * mz;
            var az = rz * mx + uz * Chassis.Hang + fz * mz;
            var gap = _py + ay - _ground.Read(_px + ax, _pz + az, _slope);
            var squash = Chassis.Rest + Chassis.Radius - gap;
            var push = i > 1 ? throttle * 900.0 : 0.0;
            if (squash <= 0.0)
            {
                _wheelSpin[i] += push / Chassis.WheelInertia * time;
                continue;
            }

            double nx = -_slope[0], nz = -_slope[1];
            var ny = 1.0 / Math.Sqrt(nx * nx + 1.0 + nz * nz);
            nx *= ny;
            nz *= ny;
            var vx = _vx + _wy * az - _wz * ay;
            var vy = _vy + _wz * ax - _wx * az;
            var vz = _vz + _wx * ay - _wy * ax;
            var load = Math.Max(0.0, Chassis.Stiffness * squash - Chassis.Damping * (vx * nx + vy * ny + vz * nz));

            var angle = i < 2 ? steer : 0.0;
            double s = Math.Sin(angle), c = Math.Cos(angle);
            double hx = rx * s + fx * c, hy = ry * s + fy * c, hz = rz * s + fz * c;
            var into = hx * nx + hy * ny + hz * nz;
            hx -= nx * into;
            hy -= ny * into;
            hz -= nz * into;
            var scale = 1.0 / Math.Sqrt(hx * hx + hy * hy + hz * hz);
            hx *= scale;
            hy *= scale;
            hz *= scale;
            double sx = ny * hz - nz * hy, sy = nz * hx - nx * hz, sz = nx * hy - ny * hx;
            var along = vx * hx + vy * hy + vz * hz;
            var across = vx * sx + vy * sy + vz * sz;

            var spin = _wheelSpin[i];
            var pace = Math.Max(Math.Abs(along), 3.0);
            var slip = (spin * Chassis.Radius - along) / pace;
            var drift = Math.Atan2(across, Math.Abs(along) + 0.5);
            var limit = Chassis.Grip * load;
            var pull = limit * Math.Sin(1.6 * Math.Atan(9.0 * slip));
            var hold = -limit * Math.Sin(1.4 * Math.Atan(8.0 * drift));
            var total = Math.Sqrt(pull * pull + hold * hold);
            if (total > limit)
            {
                pull *= limit / total;
                hold *= limit / total;
            }

            var cx = nx * load + hx * pull + sx * hold;
            var cy = ny * load + hy * pull + sy * hold;
            var cz = nz * load + hz * pull + sz * hold;
            forceX += cx;
            forceY += cy;
            forceZ += cz;
            const double Drop = Chassis.Radius * 0.5;
            double bx = ax - nx * Drop, by = ay - ny * Drop, bz = az - nz * Drop;
            torqueX += by * cz - bz * cy;
            torqueY += bz * cx - bx * cz;
            torqueZ += bx * cy - by * cx;

            var stop = Math.Clamp(spin * 400.0, -brake * 1400.0, brake * 1400.0);
            _wheelSpin[i] = spin + (push - stop - pull * Chassis.Radius) / Chassis.WheelInertia * time / (1.0 + limit * Chassis.Bite / pace * time);
        }

        const double PerMass = 1.0 / Chassis.Mass;
        _vx += forceX * time * PerMass;
        _vy += forceY * time * PerMass;
        _vz += forceZ * time * PerMass;
        var pitch = (torqueX * rx + torqueY * ry + torqueZ * rz) / Chassis.PitchInertia * time;
        var yaw = (torqueX * ux + torqueY * uy + torqueZ * uz) / Chassis.YawInertia * time;
        var roll = (torqueX * fx + torqueY * fy + torqueZ * fz) / Chassis.RollInertia * time;
        var calm = 1.0 - 0.6 * time;
        _wx = (_wx + rx * pitch + ux * yaw + fx * roll) * calm;
        _wy = (_wy + ry * pitch + uy * yaw + fy * roll) * calm;
        _wz = (_wz + rz * pitch + uz * yaw + fz * roll) * calm;
        _px += _vx * time;
        _py += _vy * time;
        _pz += _vz * time;

        var half = time * 0.5;
        var x = _qx + half * (_wx * _qw + _wy * _qz - _wz * _qy);
        var y = _qy + half * (_wy * _qw + _wz * _qx - _wx * _qz);
        var z = _qz + half * (_wz * _qw + _wx * _qy - _wy * _qx);
        var w = _qw - half * (_wx * _qx + _wy * _qy + _wz * _qz);
        var unit = 1.0 / Math.Sqrt(x * x + y * y + z * z + w * w);
        _qx = x * unit;
        _qy = y * unit;
        _qz = z * unit;
        _qw = w * unit;
    }
}
