namespace eQuantic.UI.Primitives;

/// <summary>
/// One <see cref="Hero"/> on its way (#1561): the Hero that left, the one that arrives, and the box between them at a
/// frame's time. Both targets draw what this answers, so a flight is the same one on Photon and in the browser.
/// <para>
/// The destination's box is asked for on every frame, so a flight follows it when a scroll, a resize or an image that
/// decodes moves it. With Reduce Motion on nothing flies: the arriving Hero fades in at its own box, and a flight in
/// progress when the setting changes becomes that fade.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class HeroFlight
{
    private static readonly CurveSimulation Fade = new(0, 1, Motion.ReducedCrossfadeMs, Curve.Standard);

    private readonly CurveSimulation _run;
    private readonly double _startMs;
    private readonly Action<Exception>? _pathFailed;
    private bool _straight;
    private double? _fadeStartMs;

    /// <param name="from">The Hero that left.</param>
    /// <param name="to">The Hero that arrives, whose motion, path and placeholder the flight takes.</param>
    /// <param name="start">The box the flight starts from.</param>
    /// <param name="reduced">Whether Reduce Motion is on.</param>
    /// <param name="nowMs">The frame's time on the host's clock, in milliseconds.</param>
    /// <param name="pathFailed">Told what the arriving Hero's path threw, once: the flight goes on straight.</param>
    public HeroFlight(HeroSide from, HeroSide to, Rect start, bool reduced, double nowMs,
        Action<Exception>? pathFailed = null)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        From = from;
        To = to;
        Start = start;
        _run = new CurveSimulation(0, 1, to.Motion.DurationMs, to.Motion.Curve);
        _startMs = nowMs;
        _pathFailed = pathFailed;
        if (reduced) Reduce(nowMs);
    }

    /// <summary>The Hero that left.</summary>
    public HeroSide From { get; }

    /// <summary>The Hero that arrives.</summary>
    public HeroSide To { get; }

    /// <summary>The box the flight starts from: the one the Hero left, or the one the flight this one turned from had
    /// reached.</summary>
    public Rect Start { get; }

    /// <summary>Whether Reduce Motion turned the flight into a fade of the arriving Hero at its own box.</summary>
    public bool Fades => _fadeStartMs is not null;

    /// <summary>What draws the shuttle: the arriving Hero's builder, else the one that left's, else null for the
    /// arriving Hero's picture.</summary>
    public Func<HeroShuttle, VisualNode>? Shuttle => To.Node.Shuttle ?? From.Node.Shuttle;

    /// <summary>How far the flight is at <paramref name="nowMs"/>, eased: the number its path is read at.</summary>
    public double ProgressAt(double nowMs) => _run.X(Seconds(_startMs, nowMs));

    /// <summary>The box in flight at <paramref name="nowMs"/>, toward <paramref name="destination"/>, the arriving Hero's
    /// box at that frame. A path an app writes that throws costs the path alone: the flight goes on straight.</summary>
    public Rect BoxAt(Rect destination, double nowMs)
    {
        var progress = ProgressAt(nowMs);
        if (To.Node.Path is { } path && !_straight)
        {
            try
            {
                return path.At(Start, destination, progress);
            }
            catch (Exception error)
            {
                _straight = true;
                _pathFailed?.Invoke(error);
            }
        }
        return FlightPath.Straight.At(Start, destination, progress);
    }

    /// <summary>How opaque the arriving Hero is drawn at its own place at <paramref name="nowMs"/>: not at all while it
    /// flies, and more each frame while it fades in.</summary>
    public double OpacityAt(double nowMs) =>
        IsDone(nowMs) ? 1 : _fadeStartMs is { } start ? Fade.X(Seconds(start, nowMs)) : 0;

    /// <summary>Whether the flight, or its fade, is over at <paramref name="nowMs"/>: the arriving Hero is drawn in place
    /// and nothing else is.</summary>
    public bool IsDone(double nowMs) =>
        _fadeStartMs is { } start ? Fade.IsDone(Seconds(start, nowMs)) : _run.IsDone(Seconds(_startMs, nowMs));

    /// <summary>Turns the flight into a fade, which starts at <paramref name="nowMs"/>. One that already fades goes on as
    /// it was.</summary>
    public void Reduce(double nowMs) => _fadeStartMs ??= nowMs;

    private static double Seconds(double startMs, double nowMs) => Math.Max(0, nowMs - startMs) / 1000;
}
