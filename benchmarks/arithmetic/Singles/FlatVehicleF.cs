// Written by singles.py from Kernels/FlatVehicle.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>
/// The same car as <see cref="VectorVehicleF"/>, step for step, written with loose numbers and arrays: what
/// someone writes once vectors have proved too slow.
/// </summary>
public sealed class FlatVehicleF
{
    private readonly GroundF _ground;
    private readonly float[] _slope = new float[2];
    private readonly float[] _mountX = [-ChassisF.HalfWidth, ChassisF.HalfWidth, -ChassisF.HalfWidth, ChassisF.HalfWidth];
    private readonly float[] _mountZ = [ChassisF.Front, ChassisF.Front, ChassisF.Rear, ChassisF.Rear];
    private readonly float[] _wheelSpin = new float[4];

    private float _px, _py, _pz;
    private float _vx, _vy, _vz;
    private float _wx, _wy, _wz;
    private float _qx, _qy, _qz, _qw = 1.0f;

    public FlatVehicleF(GroundF ground, float x, float z)
    {
        _ground = ground;
        _px = x;
        _py = ground.Read(x, z, _slope) + 0.85f;
        _pz = z;
    }

    public float Sum => _px + _py + _pz + _vx + _vy + _vz + _qw;

    public void Step(float time, float throttle, float brake, float steer)
    {
        // The body's axes, once a step, instead of a rotation for each vector.
        float rx = 1.0f - 2.0f * (_qy * _qy + _qz * _qz), ry = 2.0f * (_qx * _qy + _qz * _qw), rz = 2.0f * (_qx * _qz - _qy * _qw);
        float ux = 2.0f * (_qx * _qy - _qz * _qw), uy = 1.0f - 2.0f * (_qx * _qx + _qz * _qz), uz = 2.0f * (_qy * _qz + _qx * _qw);
        float fx = 2.0f * (_qx * _qz + _qy * _qw), fy = 2.0f * (_qy * _qz - _qx * _qw), fz = 1.0f - 2.0f * (_qx * _qx + _qy * _qy);

        var drag = ChassisF.Drag * MathF.Sqrt(_vx * _vx + _vy * _vy + _vz * _vz);
        float forceX = -_vx * drag, forceY = -ChassisF.Mass * ChassisF.Gravity - _vy * drag, forceZ = -_vz * drag;
        float torqueX = 0.0f, torqueY = 0.0f, torqueZ = 0.0f;

        for (var i = 0; i < 4; i++)
        {
            float mx = _mountX[i], mz = _mountZ[i];
            var ax = rx * mx + ux * ChassisF.Hang + fx * mz;
            var ay = ry * mx + uy * ChassisF.Hang + fy * mz;
            var az = rz * mx + uz * ChassisF.Hang + fz * mz;
            var gap = _py + ay - _ground.Read(_px + ax, _pz + az, _slope);
            var squash = ChassisF.Rest + ChassisF.Radius - gap;
            var push = i > 1 ? throttle * 900.0f : 0.0f;
            if (squash <= 0.0f)
            {
                _wheelSpin[i] += push / ChassisF.WheelInertia * time;
                continue;
            }

            float nx = -_slope[0], nz = -_slope[1];
            var ny = 1.0f / MathF.Sqrt(nx * nx + 1.0f + nz * nz);
            nx *= ny;
            nz *= ny;
            var vx = _vx + _wy * az - _wz * ay;
            var vy = _vy + _wz * ax - _wx * az;
            var vz = _vz + _wx * ay - _wy * ax;
            var load = MathF.Max(0.0f, ChassisF.Stiffness * squash - ChassisF.Damping * (vx * nx + vy * ny + vz * nz));

            var angle = i < 2 ? steer : 0.0f;
            float s = MathF.Sin(angle), c = MathF.Cos(angle);
            float hx = rx * s + fx * c, hy = ry * s + fy * c, hz = rz * s + fz * c;
            var into = hx * nx + hy * ny + hz * nz;
            hx -= nx * into;
            hy -= ny * into;
            hz -= nz * into;
            var scale = 1.0f / MathF.Sqrt(hx * hx + hy * hy + hz * hz);
            hx *= scale;
            hy *= scale;
            hz *= scale;
            float sx = ny * hz - nz * hy, sy = nz * hx - nx * hz, sz = nx * hy - ny * hx;
            var along = vx * hx + vy * hy + vz * hz;
            var across = vx * sx + vy * sy + vz * sz;

            var spin = _wheelSpin[i];
            var pace = MathF.Max(MathF.Abs(along), 3.0f);
            var slip = (spin * ChassisF.Radius - along) / pace;
            var drift = MathF.Atan2(across, MathF.Abs(along) + 0.5f);
            var limit = ChassisF.Grip * load;
            var pull = limit * MathF.Sin(1.6f * MathF.Atan(9.0f * slip));
            var hold = -limit * MathF.Sin(1.4f * MathF.Atan(8.0f * drift));
            var total = MathF.Sqrt(pull * pull + hold * hold);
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
            const float Drop = ChassisF.Radius * 0.5f;
            float bx = ax - nx * Drop, by = ay - ny * Drop, bz = az - nz * Drop;
            torqueX += by * cz - bz * cy;
            torqueY += bz * cx - bx * cz;
            torqueZ += bx * cy - by * cx;

            var stop = Math.Clamp(spin * 400.0f, -brake * 1400.0f, brake * 1400.0f);
            _wheelSpin[i] = spin + (push - stop - pull * ChassisF.Radius) / ChassisF.WheelInertia * time / (1.0f + limit * ChassisF.Bite / pace * time);
        }

        const float PerMass = 1.0f / ChassisF.Mass;
        _vx += forceX * time * PerMass;
        _vy += forceY * time * PerMass;
        _vz += forceZ * time * PerMass;
        var pitch = (torqueX * rx + torqueY * ry + torqueZ * rz) / ChassisF.PitchInertia * time;
        var yaw = (torqueX * ux + torqueY * uy + torqueZ * uz) / ChassisF.YawInertia * time;
        var roll = (torqueX * fx + torqueY * fy + torqueZ * fz) / ChassisF.RollInertia * time;
        var calm = 1.0f - 0.6f * time;
        _wx = (_wx + rx * pitch + ux * yaw + fx * roll) * calm;
        _wy = (_wy + ry * pitch + uy * yaw + fy * roll) * calm;
        _wz = (_wz + rz * pitch + uz * yaw + fz * roll) * calm;
        _px += _vx * time;
        _py += _vy * time;
        _pz += _vz * time;

        var half = time * 0.5f;
        var x = _qx + half * (_wx * _qw + _wy * _qz - _wz * _qy);
        var y = _qy + half * (_wy * _qw + _wz * _qx - _wx * _qz);
        var z = _qz + half * (_wz * _qw + _wx * _qy - _wy * _qx);
        var w = _qw - half * (_wx * _qx + _wy * _qy + _wz * _qz);
        var unit = 1.0f / MathF.Sqrt(x * x + y * y + z * z + w * w);
        _qx = x * unit;
        _qy = y * unit;
        _qz = z * unit;
        _qw = w * unit;
    }
}
