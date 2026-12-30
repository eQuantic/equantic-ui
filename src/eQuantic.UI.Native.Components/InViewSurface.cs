using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What an <see cref="InView"/> is measured against: where its child can be seen, and how much room there is for it.
/// <para>
/// They are two answers. A list half scrolled out of the window shows only its part in it, and that is where a row of it is on
/// screen. The room it has for a row is still the whole list: measured against the part in sight, a card far smaller than
/// the window would count as filling its surface while a sliver of it showed (#3351).
/// </para>
/// </summary>
/// <param name="Shown">Where the child can be seen, on screen: the window, cut by everything around that clips, each where it
/// is drawn.</param>
/// <param name="Room">The most the child can show of itself, each way: the window's size, and no more than any scroll view's
/// around it, each at the size it is laid out at.</param>
internal readonly record struct InViewSurface(Rect Shown, Size Room)
{
    /// <summary>The surface of a layer nothing in it has narrowed: the window.</summary>
    public static InViewSurface Of(Rect window) => new(window, new Size(window.Width, window.Height));

    /// <summary>This surface under a clip, laid out where <paramref name="input"/> draws it. A box that only clips hides a part
    /// of its child for good, so the child has no less room to fill.</summary>
    public InViewSurface Under(Rect clip, InputSink input) => this with { Shown = Shown.Intersect(input.Locate(clip).Bounds) };

    /// <summary>This surface inside a scroll view, which clips, and which the child scrolls through.</summary>
    public InViewSurface Inside(Rect view, InputSink input) =>
        Under(view, input) with { Room = new Size(MathF.Min(Room.Width, view.Width), MathF.Min(Room.Height, view.Height)) };

    /// <summary>
    /// The part of its area that shows of a child drawn at <paramref name="drawn"/>, from 0 to 1.
    /// <para>
    /// A child with no area shows whole where it stands, the edge of the surface included, as a browser answers for it: a
    /// list's end is heard by an empty mark after its last row, and one scrolled to its end puts the mark on its edge.
    /// </para>
    /// </summary>
    public float PartOf(Rect drawn)
    {
        if (Shown.IsEmpty) return 0;
        var across = Overlap(drawn.Left, drawn.Width, Shown.Left, Shown.Right);
        var down = Overlap(drawn.Top, drawn.Height, Shown.Top, Shown.Bottom);
        if (drawn.IsEmpty) return across >= 0 && down >= 0 ? 1 : 0;
        return across > 0 && down > 0 ? across / drawn.Width * (down / drawn.Height) : 0;
    }

    /// <summary>How much of a length that starts at <paramref name="start"/> is between two edges, and under 0 for how far it is
    /// from them. One within a <see cref="Hair"/> of being whole is whole, and one that shows less than that only touches them:
    /// an edge is a sum of singles, and its last digits are no part of a child.</summary>
    private static float Overlap(float start, float length, float from, float to)
    {
        var overlap = MathF.Min(start + length, to) - MathF.Max(start, from);
        if (overlap >= length - Hair) return length;
        return overlap > 0 && overlap < Hair ? 0 : overlap;
    }

    /// <summary>The finest length a browser lays out, in pixels, which its answer is good to.</summary>
    private const float Hair = 1f / 64;
}
