namespace eQuantic.UI.Primitives;

/// <summary>
/// A value as a function of time: where it is, how fast it moves and whether it has stopped, at a time in seconds
/// from its start (#1559). Flutter's <c>Simulation</c>, with its names and its unit: physics is written per second,
/// so a spring's stiffness, a friction's drag or gravity keep their formulas as they read.
/// <para>
/// A simulation holds no clock. Whoever runs it hands it the time, so a simulation answers the same number for the
/// same time on every target, and the conformance suite holds the browser's twin to .NET. <see cref="CurveSimulation"/>
/// eases between two values over a duration. The spring, friction and gravity are kinds of it that #1560 brings.
/// </para>
/// </summary>
[TwinIsTranspiled]
public abstract class Simulation
{
    /// <summary>The position at <paramref name="time"/> seconds from the start.</summary>
    public abstract double X(double time);

    /// <summary>The velocity at <paramref name="time"/> seconds from the start, per second.</summary>
    public abstract double Dx(double time);

    /// <summary>Whether the value has come to rest at <paramref name="time"/> seconds from the start.</summary>
    public abstract bool IsDone(double time);
}
