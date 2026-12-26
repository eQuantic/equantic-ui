using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What every <c>box-shadow</c> list of one box is written to, so that a change between two of them glides (#2482). CSS
/// interpolates two lists position by position, pads the shorter with blank layers of the other's kind, and does not
/// interpolate at all two lists whose kinds differ at one position: so a box with an inner shadow writes every one of its
/// lists with as many outer layers as the longest of them, blank ones for those it lacks, and keeps the focus ring's slot as
/// wide as the ring it holds. A box with no inner shadow has nothing to line up, and CSS pads its lists by itself.
/// </summary>
/// <param name="HasInner">Whether one of the box's lists has an inner layer.</param>
/// <param name="Outer">The most outer layers one of the box's lists has; meaningful only where one has an inner layer.</param>
internal readonly record struct ShadowSlots(bool HasInner, int Outer)
{
    /// <summary>The slots of a box: what its own list and the lists its states and its collapsed look write in its place call
    /// for. The TypeScript twin is <c>slotsOf</c>.</summary>
    internal static ShadowSlots Of(IAppTheme theme, in BoxStyle style)
    {
        var slots = default(ShadowSlots).With(ShadowLayer.Of(theme, style.Elevation, style.Shadows));
        foreach (var diff in (ReadOnlySpan<StyleDiff?>)[style.Hover, style.Focus, style.Pressed, style.Scrolled, style.Collapsed])
            if (diff is not null && (diff.Elevation is not null || diff.Shadows is not null))
                slots = slots.With(ShadowLayer.Of(theme, diff.Elevation ?? style.Elevation, diff.Shadows ?? style.Shadows));
        // A state that draws part of its border with an inset shadow adds an inner layer to its list (#712).
        if (new StateBorders(style).UsesInsetShadow) slots = slots with { HasInner = true };
        return slots;
    }

    /// <summary>The slots with <paramref name="layers"/> counted in.</summary>
    internal ShadowSlots With(List<ShadowLayer> layers)
    {
        var outer = 0;
        var inner = false;
        foreach (var layer in layers)
        {
            if (layer.Inner) inner = true;
            else outer++;
        }
        return new ShadowSlots(HasInner || inner, Math.Max(Outer, outer));
    }

    /// <summary>The list as CSS writes it: the focus ring's slot, the outer layers, the blank ones the box's other lists
    /// call for, then the inner layers.</summary>
    internal string Css(List<ShadowLayer> layers)
    {
        var parts = new List<string>(layers.Count + 2) { HasInner ? TokenCss.WideRingSlot : TokenCss.RingSlot };
        var outer = 0;
        for (; outer < layers.Count && !layers[outer].Inner; outer++) parts.Add(layers[outer].Css());
        if (HasInner)
            for (var blank = outer; blank < Outer; blank++) parts.Add(ShadowLayer.Blank(inner: false).Css());
        for (var i = outer; i < layers.Count; i++) parts.Add(layers[i].Css());
        return string.Join(", ", parts);
    }
}
