namespace eQuantic.UI.Primitives;

/// <summary>
/// A child that moves for as long as it is on screen, by one <see cref="LoopEffect"/> (spec §06): the indeterminate
/// bar's sweep, the skeleton's shimmer, a live dot's pulse, a typing indicator's dots. Deliberately a FUNCTION OF TIME,
/// with no controller to create or dispose.
/// <para>
/// Photon reads the loop's value from a <see cref="CurveSimulation"/> at the frame's time, the same simulation an
/// <see cref="AnimatedBuilder"/> hands its builder, and asks for frames while it is drawn. The web lowers it to generated
/// CSS keyframes, which the browser's compositor runs on its own clock, the curve written as <c>cubic-bezier()</c>.
/// Reduce Motion stills it on both, and hides it where <see cref="HideAtRest"/> asks.
/// </para>
/// <para>
/// Two effects at once are two loops, one inside the other: a ring that grows and fades is a <see cref="LoopEffect.Scale"/>
/// loop inside a <see cref="LoopEffect.Fade"/> loop with the same period and curve. Siblings that run in turn differ by
/// their <see cref="Phase"/>.
/// </para>
/// </summary>
public sealed class LoopMotion : SingleChildNode
{
    public override string NodeKind => "loopMotion";

    /// <param name="child">What the loop moves.</param>
    /// <param name="effect">What the loop does to it.</param>
    /// <param name="from">Where each period starts, in the effect's unit: a fraction of the node's own width for
    /// <see cref="LoopEffect.SlideX"/>, a factor for <see cref="LoopEffect.Scale"/>, an opacity for
    /// <see cref="LoopEffect.Fade"/>.</param>
    /// <param name="to">Where each period ends, in the same unit.</param>
    /// <param name="durationMs">How long one period takes.</param>
    /// <param name="curve">The curve each period moves on; linear when null.</param>
    /// <param name="repeat">How a period follows the one before it: <see cref="AnimationRepeat.Restart"/> starts again
    /// from <paramref name="from"/>, and <see cref="AnimationRepeat.Reverse"/> comes back. A loop never stops, so
    /// <see cref="AnimationRepeat.None"/> is refused.</param>
    /// <param name="phase">How far into its period the loop is ahead, a fraction at least 0 and below 1: three dots
    /// with phases 0, ⅓ and ⅔ run a third of a period apart.</param>
    /// <param name="hideAtRest">The Reduce Motion policy: <c>true</c> hides the subtree when motion is reduced (a
    /// decorative shimmer or pulse ring), <c>false</c> draws it still (an indeterminate bar keeps its segment).</param>
    /// <exception cref="ArgumentException"><paramref name="repeat"/> is <see cref="AnimationRepeat.None"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="phase"/> is below 0, 1 or more, or not a
    /// number.</exception>
    public LoopMotion(VisualNode child, LoopEffect effect, float from, float to, int durationMs, Curve? curve = null,
        AnimationRepeat repeat = AnimationRepeat.Restart, float phase = 0, bool hideAtRest = false)
        : base(child)
    {
        if (repeat == AnimationRepeat.None)
            throw new ArgumentException("A loop repeats: Restart or Reverse, never None.", nameof(repeat));
        if (!(phase >= 0 && phase < 1))
            throw new ArgumentOutOfRangeException(nameof(phase), phase, "A loop's phase is at least 0 and below 1.");
        Effect = effect;
        From = from;
        To = to;
        DurationMs = durationMs;
        Curve = curve;
        Repeat = repeat;
        Phase = phase;
        HideAtRest = hideAtRest;
    }

    public LoopEffect Effect { get; }

    /// <summary>Where each period starts, in the effect's unit.</summary>
    public float From { get; }

    /// <summary>Where each period ends, in the effect's unit.</summary>
    public float To { get; }

    /// <summary>How long one period takes.</summary>
    public int DurationMs { get; }

    /// <summary>The curve each period moves on; linear when null.</summary>
    public Curve? Curve { get; }

    /// <summary>How a period follows the one before it.</summary>
    public AnimationRepeat Repeat { get; }

    /// <summary>How far into its period the loop is ahead, at least 0 and below 1.</summary>
    public float Phase { get; }

    /// <summary>Reduce Motion policy: <c>true</c> hides the subtree entirely at rest (decorative
    /// overlays like the Skeleton shimmer — spec B16's Reduce Motion IS the plain placeholder);
    /// <c>false</c> renders it at its natural position (an indeterminate bar keeps a still segment).</summary>
    public bool HideAtRest { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
