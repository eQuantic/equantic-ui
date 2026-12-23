using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The radii a box writes when a state of it changes its corners (#2569): each look's held to half the shorter side that
/// look states, so the browser interpolates the corners as they are drawn. CSS has no unit for "half this box's side" that
/// interpolates against a length, so a corner written 999 gliding to 8 is still drawn full half way. A box that states
/// neither side, or whose states name no corner, writes its radii as they are. Photon holds each look the same way. The
/// TypeScript twin is <c>stateCorners</c> (<c>state-corners.ts</c>).
/// </summary>
internal readonly struct StateCorners
{
    private readonly BoxStyle _style;
    private readonly bool _holds;

    internal StateCorners(in BoxStyle style)
    {
        _style = style;
        _holds = (style.Width.Kind == SizeKind.Fixed || style.Height.Kind == SizeKind.Fixed)
            && (style.Scrolled?.CornerRadius ?? style.Hover?.CornerRadius ?? style.Focus?.CornerRadius
                ?? style.Pressed?.CornerRadius ?? style.Collapsed?.CornerRadius) is not null;
    }

    /// <summary>The radii the box writes at rest.</summary>
    internal CornerRadii Resting => _holds ? Held(_style.CornerRadius, null) : _style.CornerRadius;

    /// <summary>The radii <paramref name="diff"/> writes, or null where it writes none.</summary>
    internal CornerRadii? Of(StyleDiff diff)
    {
        if (diff.CornerRadius is { } stated) return _holds ? Held(stated, diff) : stated;
        // A state that changes only the size draws the box's own corners at that size, unless a state under it states
        // corners, which then stand.
        if (!_holds || (diff.Width is null && diff.Height is null) || CornersStatedUnder(diff)) return null;
        var corners = Held(_style.CornerRadius, diff);
        return corners == Resting ? null : corners;
    }

    /// <summary>Whether a state under <paramref name="diff"/> in the cascade names corners: the header's scroll, the hover,
    /// the focus and the press, in that order.</summary>
    private bool CornersStatedUnder(StyleDiff diff)
    {
        foreach (var under in (ReadOnlySpan<StyleDiff?>)[_style.Scrolled, _style.Hover, _style.Focus, _style.Pressed])
        {
            if (ReferenceEquals(under, diff)) return false;
            if (under?.CornerRadius is not null) return true;
        }
        return false;
    }

    /// <summary><paramref name="corners"/> held to half the shorter side of the look <paramref name="diff"/> makes of the box,
    /// the resting one for null: the side the diff states, or the box's.</summary>
    private CornerRadii Held(CornerRadii corners, StyleDiff? diff)
    {
        var width = diff?.Width ?? (_style.Width.Kind == SizeKind.Fixed ? _style.Width.Value : float.PositiveInfinity);
        var height = diff?.Height ?? (_style.Height.Kind == SizeKind.Fixed ? _style.Height.Value : float.PositiveInfinity);
        var half = MathF.Min(width, height) / 2;
        return new CornerRadii(MathF.Min(corners.TopLeft, half), MathF.Min(corners.TopRight, half),
            MathF.Min(corners.BottomRight, half), MathF.Min(corners.BottomLeft, half));
    }
}
