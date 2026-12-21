namespace eQuantic.UI.Primitives;

/// <summary>
/// The value of one <see cref="AnimatedBuilder"/> over time (#1559): the run it is on, when that run started, and
/// whether its end is still owed to the node's <c>onEnd</c>. Each target keeps one per node and hands it the frame's
/// time, so the rules below are written once and the browser and Photon follow them alike.
/// <list type="bullet">
/// <item>It appears at its <c>from</c> and moves to its target, or appears at its target and stays there when it has
/// no <c>from</c>.</item>
/// <item>A new target starts a new run from the position and the velocity the value has at that moment. The same
/// target changes nothing.</item>
/// <item>Under Reduce Motion a run is at its target at once, and a repeating one holds there.</item>
/// <item>A run that comes to rest owes its end once, which the host takes after the frame that drew the resting
/// value. A repeating run never ends.</item>
/// </list>
/// </summary>
[TwinIsTranspiled]
public sealed class ValueAnimation
{
    private Simulation? _run;
    private double _startMs;
    private bool _endOwed;

    /// <param name="target">The value the node is handed.</param>
    /// <param name="from">The value it appears at, or null to appear at <paramref name="target"/>.</param>
    /// <param name="motion">The duration and the curve of a run.</param>
    /// <param name="repeat">Whether a run starts again at its end.</param>
    /// <param name="reduced">Whether Reduce Motion is on.</param>
    /// <param name="nowMs">The frame's time on the host's clock, in milliseconds.</param>
    public ValueAnimation(double target, double? from, MotionSpec motion, AnimationRepeat repeat, bool reduced,
        double nowMs)
    {
        Target = target;
        Motion = motion;
        Repeat = repeat;
        From = from;
        if (from is { } start) Start(start, nowMs, reduced);
    }

    /// <summary>The value a run moves to.</summary>
    public double Target { get; private set; }

    /// <summary>The duration and the curve of the next run.</summary>
    public MotionSpec Motion { get; private set; }

    /// <summary>Whether a run starts again at its end.</summary>
    public AnimationRepeat Repeat { get; private set; }

    /// <summary>Where a repeating run starts each time, or null for the target.</summary>
    public double? From { get; private set; }

    /// <summary>
    /// Takes what a new build hands the node. A different target, or another repeat, starts a new run from where the
    /// value is at <paramref name="nowMs"/>. The same target and repeat leave the run as it is: a new motion waits for
    /// the next run, and a repeating run, which has no next one, keeps the motion and the start it began with until
    /// its target or its repeat changes. Reduce Motion turned on while a run moves brings it to its target at once.
    /// </summary>
    public void Retarget(double target, double? from, MotionSpec motion, AnimationRepeat repeat, bool reduced,
        double nowMs)
    {
        Motion = motion;
        From = from;
        if (target == Target && repeat == Repeat)
        {
            // The reader asked for less motion while the value moved: it is at its target now, as a new target would
            // be, and a run that would have ended still owes its end.
            if (reduced) _run = null;
            return;
        }
        var position = ValueAt(nowMs);
        Target = target;
        Repeat = repeat;
        Start(repeat == AnimationRepeat.None ? position : from ?? position, nowMs, reduced);
    }

    /// <summary>The value at <paramref name="nowMs"/>.</summary>
    public double ValueAt(double nowMs)
    {
        if (_run is not { } run) return Target;
        var time = Seconds(nowMs);
        return run.IsDone(time) ? Target : run.X(time);
    }

    /// <summary>The velocity at <paramref name="nowMs"/>, per second.</summary>
    public double VelocityAt(double nowMs)
    {
        if (_run is not { } run) return 0;
        var time = Seconds(nowMs);
        return run.IsDone(time) ? 0 : run.Dx(time);
    }

    /// <summary>Whether the value is still moving at <paramref name="nowMs"/>, so the host draws another frame.</summary>
    public bool IsMoving(double nowMs) => _run is { } run && !run.IsDone(Seconds(nowMs));

    /// <summary>
    /// Whether a run came to rest by <paramref name="nowMs"/> and its end is still owed: true once per run, for the
    /// host to tell the node's <c>onEnd</c> after the frame that drew the resting value.
    /// </summary>
    public bool TakeEnd(double nowMs)
    {
        if (!_endOwed || IsMoving(nowMs)) return false;
        _endOwed = false;
        _run = null;
        return true;
    }

    private void Start(double position, double nowMs, bool reduced)
    {
        _startMs = nowMs;
        if (reduced)
        {
            // At the target at once. A run that would have ended still owes its end; a repeat holds.
            _run = null;
            _endOwed = Repeat == AnimationRepeat.None;
            return;
        }

        // Nothing to move: a run that is already at its target, or a repeat with no time to move in, which would ask
        // for a frame forever and draw the same value in each.
        if (position == Target || (Repeat != AnimationRepeat.None && Motion.DurationMs <= 0))
        {
            _run = null;
            _endOwed = false;
            return;
        }

        _run = new CurveSimulation(position, Target, Motion.DurationMs, Motion.Curve, Repeat);
        _endOwed = Repeat == AnimationRepeat.None;
    }

    private double Seconds(double nowMs) => Math.Max(0, nowMs - _startMs) / 1000;
}
