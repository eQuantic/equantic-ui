namespace eQuantic.UI.Primitives;

/// <summary>
/// A child built from a value that moves (#1559): the <see cref="Builder"/> is handed the value on its way to
/// <see cref="Value"/>, on every frame, and what it answers is the child.
/// <para>
/// Flutter's <c>TweenAnimationBuilder</c>, under the name a Flutter developer reaches for when a build must read a
/// moving value, with no controller to hold or dispose: the node holds the target and the motion, and the host keeps
/// the run (<see cref="ValueAnimation"/>, written once for every target). A build that hands a different
/// <see cref="Value"/> starts a new run from where the value is. The same one changes nothing, so the component around
/// it can build again freely while the value moves.
/// </para>
/// <para>
/// A frame rebuilds the builder's child alone, never the component that holds this node. The builder closes over the
/// nodes that component built, so Flutter's <c>child</c> parameter has nothing to spare here. The server draws the
/// value the node appears at, and the browser moves on from there.
/// </para>
/// <para>
/// With Reduce Motion on, the value is at its target at once and a repeating value holds there. A value is a number:
/// anything else moves by a progress from 0 to 1 that the builder turns into what it draws.
/// </para>
/// <para>
/// The browser lays the parent out when the component above builds, not on each frame, so the fill and the cap a
/// parent reads are those of the child built for the value the node appears at. A builder answers a child of the
/// same fill and cap for every value, and moves what it draws inside it.
/// </para>
/// </summary>
public sealed class AnimatedBuilder : VisualNode
{
    /// <param name="value">The value the child is built toward.</param>
    /// <param name="builder">What the child is, for the value at a frame.</param>
    /// <param name="motion">The duration and the curve of a run, or null for <see cref="Primitives.Motion.State"/>.</param>
    /// <param name="from">The value the node appears at, or null to appear at <paramref name="value"/> and move only
    /// when a later build hands another one.</param>
    /// <param name="repeat">Whether a run starts again at its end, from <paramref name="from"/> to
    /// <paramref name="value"/>. A repeat needs a <paramref name="from"/>.</param>
    /// <param name="onEnd">Told once when a run comes to rest, after the frame that drew it. A repeating run never
    /// ends.</param>
    public AnimatedBuilder(double value, Func<double, VisualNode> builder, MotionSpec? motion = null,
        double? from = null, AnimationRepeat repeat = AnimationRepeat.None, Action? onEnd = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        // A repeat runs from `from` to `value`, and with no `from` it has nowhere to start: the node would sit at its
        // value, which no reader of `repeat:` expects.
        if (repeat != AnimationRepeat.None && from is null)
            throw new ArgumentException("A repeating AnimatedBuilder needs a from: each run goes from it to the value.",
                nameof(from));
        Value = value;
        Builder = builder;
        Motion = motion ?? Primitives.Motion.State;
        From = from;
        Repeat = repeat;
        OnEnd = onEnd;
    }

    public sealed override string NodeKind => "animatedBuilder";

    /// <summary>The value the child is built toward.</summary>
    public double Value { get; }

    /// <summary>Answers the child for the value at a frame.</summary>
    public Func<double, VisualNode> Builder { get; }

    /// <summary>The duration and the curve of a run.</summary>
    public MotionSpec Motion { get; }

    /// <summary>The value the node appears at, or null to appear at <see cref="Value"/>.</summary>
    public double? From { get; }

    /// <summary>Whether a run starts again at its end.</summary>
    public AnimationRepeat Repeat { get; }

    /// <summary>Told once when a run comes to rest.</summary>
    public Action? OnEnd { get; }

    /// <summary>The value the node appears at: what the server draws and the first frame hands the builder.</summary>
    public double ArrivalValue => From ?? Value;

    /// <summary>The run of a node that has just appeared, at <paramref name="nowMs"/> on the host's clock.</summary>
    public ValueAnimation Start(bool reduced, double nowMs) =>
        new(Value, From, Motion, Repeat, reduced, nowMs);

    /// <summary>Hands the run a build of this node, at <paramref name="nowMs"/> on the host's clock.</summary>
    public void Update(ValueAnimation animation, bool reduced, double nowMs)
    {
        ArgumentNullException.ThrowIfNull(animation);
        animation.Retarget(Value, From, Motion, Repeat, reduced, nowMs);
    }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
