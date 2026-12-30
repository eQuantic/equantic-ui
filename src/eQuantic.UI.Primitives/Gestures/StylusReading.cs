namespace eQuantic.UI.Primitives;

/// <summary>
/// What a pen says of itself at one <see cref="PointerEvent"/> (#1669): how hard it is pressed, how it leans and how it is
/// turned. Each is null where the device does not say, and every one is null for a mouse and a finger, so
/// <c>e.Stylus.Pressure ?? 1f</c> draws a full line with any pointer.
/// <para>
/// A browser does not say what a pen lacks: it answers 0 for a tilt and a twist the device has none of.
/// </para>
/// </summary>
/// <param name="Pressure">How hard it is pressed, from 0, over the surface and touching nothing, to 1, as hard as the
/// device tells apart.</param>
/// <param name="Tilt">How far it leans from upright, in radians (Flutter's <c>tilt</c>): 0 stands on its tip, π/2 lies on
/// the surface.</param>
/// <param name="Azimuth">Which way it leans, from its tip to its other end, in radians clockwise from the right as
/// a <c>Canvas</c>'s angles are: 0 to the right, π/2 toward the person, and 0 for one that stands
/// upright.</param>
/// <param name="Twist">How far it is turned about itself, in radians clockwise, from 0 to a whole turn.</param>
[TwinIsTranspiled]
public readonly record struct StylusReading(float? Pressure = null, float? Tilt = null, float? Azimuth = null,
    float? Twist = null)
{
    /// <summary>
    /// The reading of a platform that says how far a pen leans along each axis, as Windows and the browser do:
    /// <paramref name="acrossDegrees"/> to the right and <paramref name="downDegrees"/> toward the person, each from -90
    /// to 90, and <paramref name="twistDegrees"/> clockwise. One axis alone is a lean along it. For the realizers: an app
    /// reads the result.
    /// </summary>
    public static StylusReading FromAxes(float? pressure, float? acrossDegrees, float? downDegrees, float? twistDegrees)
    {
        var twist = twistDegrees is { } turned ? (float?)(turned * Math.PI / 180) : null;
        if (acrossDegrees is null && downDegrees is null) return new StylusReading(pressure, null, null, twist);
        var across = (acrossDegrees ?? 0f) * Math.PI / 180;
        var down = (downDegrees ?? 0f) * Math.PI / 180;
        // The pen's direction, with the two tangents' cosines multiplied out: a tilt of 90 degrees has no tangent.
        var x = Math.Sin(across) * Math.Cos(down);
        var y = Math.Sin(down) * Math.Cos(across);
        var up = Math.Cos(across) * Math.Cos(down);
        var azimuth = Math.Atan2(y, x);
        return new StylusReading(pressure, (float)Math.Atan2(Math.Sqrt(x * x + y * y), up),
            (float)(azimuth < 0 ? azimuth + 2 * Math.PI : azimuth), twist);
    }
}
