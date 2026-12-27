namespace eQuantic.UI.Primitives;

/// <summary>
/// How the background of a collapsing bar moves while the bar collapses (Flutter's <c>CollapseMode</c>, in its order).
/// Each is judged by where the background's top is drawn once the bar has collapsed by <c>c</c> points, against the
/// viewport's start.
/// </summary>
public enum CollapseMode : byte
{
    /// <summary>The background moves up at a quarter of the collapse, so it trails the content: its top is at
    /// <c>-c / 4</c>.</summary>
    Parallax = 0,

    /// <summary>The background goes up with the bar, as if fixed to it: its top is at <c>-c</c>, the bar's own
    /// (Flutter's code, whose doc comment says "pins in place").</summary>
    Pin = 1,

    /// <summary>The background stays where the viewport starts, whatever the bar does: its top is at
    /// <c>0</c>.</summary>
    None = 2,
}
