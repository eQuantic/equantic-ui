namespace eQuantic.UI.Primitives;

/// <summary>
/// The path a <see cref="Hero"/>'s box follows from the place it left to the place it arrives at (#1561), what
/// Flutter's <c>createRectTween</c> answers: the box for a progress from 0 to 1, which already carries the motion's
/// curve. <see cref="Straight"/> is the one a Hero follows when it names none, and <see cref="Arc"/> is Material's.
/// <para>
/// An app writes its own as a function, in C#, and it flies the same in the browser:
/// <c>new FlightPath((begin, end, t) =&gt; …)</c>. It answers <c>begin</c> at 0 and <c>end</c> at 1, and an answer
/// past them when the motion's curve overshoots.
/// </para>
/// </summary>
[TwinIsTranspiled]
[ToldByWhatItHolds]
public sealed class FlightPath
{
    /// <summary>Each of the box's four numbers goes straight from its start to its end.</summary>
    public static readonly FlightPath Straight = new((begin, end, t) => Rect.Lerp(begin, end, (float)t));

    /// <summary>Two opposite corners of the box each travel along an arc, as Material's shared elements do
    /// (Flutter's <c>MaterialRectArcTween</c>).</summary>
    public static readonly FlightPath Arc = new(ArcFlight.At);

    private readonly Func<Rect, Rect, double, Rect> _at;

    /// <param name="at">The box at a progress, from the box that left and the box to arrive at.</param>
    public FlightPath(Func<Rect, Rect, double, Rect> at)
    {
        ArgumentNullException.ThrowIfNull(at);
        _at = at;
    }

    /// <summary>The box at <paramref name="t"/> of the way from <paramref name="begin"/> to <paramref name="end"/>.</summary>
    public Rect At(Rect begin, Rect end, double t) => _at(begin, end, t);
}
