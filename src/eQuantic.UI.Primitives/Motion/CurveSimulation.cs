namespace eQuantic.UI.Primitives;

/// <summary>
/// A value eased from <see cref="From"/> to <see cref="To"/> over a duration on a <see cref="Curve"/> (#1559): what
/// Flutter's <c>AnimationController</c> does when it animates to a value with a curve, as a simulation of its own.
/// <para>
/// It lasts its duration whatever the distance. With <see cref="AnimationRepeat.Restart"/> it starts again from
/// <see cref="From"/> at each end, and with <see cref="AnimationRepeat.Reverse"/> it goes back and forth, and in both it
/// is never done. A duration of zero or less is at <see cref="To"/> from the start.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class CurveSimulation : Simulation
{
    /// <param name="from">Where the value starts.</param>
    /// <param name="to">Where the value ends.</param>
    /// <param name="durationMs">How long one way takes, in milliseconds, as a <see cref="MotionSpec"/> states it.</param>
    /// <param name="curve">The curve the progress follows.</param>
    /// <param name="repeat">Whether the run stops at its end or starts again.</param>
    public CurveSimulation(double from, double to, double durationMs, Curve curve,
        AnimationRepeat repeat = AnimationRepeat.None)
    {
        From = from;
        To = to;
        DurationMs = durationMs;
        Curve = curve;
        Repeat = repeat;
    }

    public double From { get; }

    public double To { get; }

    public double DurationMs { get; }

    public Curve Curve { get; }

    public AnimationRepeat Repeat { get; }

    public override double X(double time)
    {
        if (DurationMs <= 0) return To;
        if (Repeat == AnimationRepeat.None && time * 1000 >= DurationMs) return To;
        // The evaluator is named, not reached on the curve: the runtime's twin of this file is transpiled from its
        // source beside the vocabulary's own assembly, where a reduced `Curve.Ease(…)` finds the extension twice
        // and binds to neither, and the transpiler is left to guess `curve.ease(…)`, which tsc refuses.
        return From + ((To - From) * CurveEvaluator.Ease(Curve, (float)Progress(time)));
    }

    public override double Dx(double time)
    {
        if (DurationMs <= 0) return 0;
        if (Repeat == AnimationRepeat.None && time * 1000 >= DurationMs) return 0;
        var perSecond = 1000 / DurationMs;
        var slope = CurveEvaluator.Slope(Curve, (float)Progress(time));
        return (To - From) * slope * perSecond * Direction(time);
    }

    public override bool IsDone(double time) =>
        Repeat == AnimationRepeat.None && (DurationMs <= 0 || time * 1000 >= DurationMs);

    /// <summary>The linear progress 0..1 along the curve at <paramref name="time"/>, folded by the repeat.</summary>
    private double Progress(double time)
    {
        var phase = time * 1000 / DurationMs;
        if (phase <= 0) return 0;
        if (Repeat == AnimationRepeat.None) return Math.Min(phase, 1);
        var cycle = Math.Floor(phase);
        var within = phase - cycle;
        return Repeat == AnimationRepeat.Reverse && cycle % 2 == 1 ? 1 - within : within;
    }

    /// <summary>1 while the progress runs forward, and -1 on the way back of a reversing run.</summary>
    private double Direction(double time) =>
        Repeat == AnimationRepeat.Reverse && Math.Floor(time * 1000 / DurationMs) % 2 == 1 ? -1 : 1;
}
