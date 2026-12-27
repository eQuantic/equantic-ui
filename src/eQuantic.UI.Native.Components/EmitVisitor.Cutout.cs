using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A box whose border states a cutout (#3011): it claims the <see cref="BorderCutout"/> under it, refuses to stand with
/// none, and leaves its top or bottom side undrawn where that child lies across it, the gap growing from the start as the
/// state that states it takes hold.
/// </summary>
internal sealed partial class EmitVisitor
{
    /// <summary>The interval <paramref name="box"/>'s border leaves out this frame, or null where it has no gap.</summary>
    private static BorderCut? CutOf(Box box, in BoxStyle style, in BoxMotion motion, in EmitState s)
    {
        if (!box.Style.StatesCutout) return null;
        LayoutNode? mark = null;
        foreach (var under in s.Node) Claim(under, ref mark);
        if (mark is null)
            throw new InvalidOperationException(
                "A border states Border.Cutout and its box holds no BorderCutout to make way for: wrap the child that sits on "
                + "the border in BorderCutout, or leave Cutout false.");

        var progress = style.Border.Cutout ? 1f : 0f;
        if (s.Motion.Transitions is { } clock && motion.Of(GlideChannel.Cutout) is { } spec)
            progress = clock.Resolve(s.Node.Element, GlideChannel.Cutout, progress, s.Motion.TimeMs, spec, s.Motion.Reduced);
        if (progress <= 0) return null;

        var border = style.Border;
        var (bounds, child) = (s.Node.Bounds, mark.Bounds);
        var outer = bounds.Inflate(Outside(border));
        var sides = BorderSides.None;
        if (border.Top.Width > 0 && child.Y < outer.Y + border.Top.Width) sides |= BorderSides.Top;
        if (border.Bottom.Width > 0 && child.Bottom > outer.Bottom - border.Bottom.Width) sides |= BorderSides.Bottom;
        if (sides == BorderSides.None) return null;

        // Never into a corner or a side: the gap keeps clear of the larger of the radius and the side's width at each end.
        var radii = style.CornerRadius;
        var largest = MathF.Max(MathF.Max(radii.TopLeft, radii.TopRight), MathF.Max(radii.BottomRight, radii.BottomLeft));
        var corner = MathF.Min(largest > 0 ? largest + Outside(border) : 0, outer.Height / 2);
        var first = MathF.Max(corner, border.Start.Width);
        var last = outer.Width - MathF.Max(corner, border.End.Width);
        var padding = ((BorderCutout)mark.Source).Padding;
        var from = child.X - padding - outer.X;
        var to = from + progress * (child.Width + 2 * padding);
        from = MathF.Min(MathF.Max(from, first), last);
        to = MathF.Max(MathF.Min(to, last), from);
        return to > from ? new BorderCut(sides, from, to) : null;
    }

    /// <summary>The last <see cref="BorderCutout"/> laid out under a box: past no box that states a cutout of its own, and
    /// into no layer, which the layout tree does not hold.</summary>
    private static void Claim(LayoutNode node, ref LayoutNode? mark)
    {
        if (node.Source is BorderCutout) mark = node;
        if (node.Source is Box { Style.StatesCutout: true }) return;
        foreach (var under in node) Claim(under, ref mark);
    }
}
