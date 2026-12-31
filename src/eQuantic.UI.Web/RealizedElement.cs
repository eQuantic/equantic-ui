using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>A lowered element: a generic <see cref="HtmlElement"/> with an explicit tag — the web
/// realizer's only output shape (mirrors the web SDK's generic div container).</summary>
internal sealed class RealizedElement : HtmlElement, IPseudoStyled, IAdaptiveGated, IScrolledStyled
{
    /// <summary>Spec S6: the size-class gate this element carries (fixed class + media blob).</summary>
    public string? AdaptiveGate { get; set; }

    public RealizedElement(string tag) => Tag = tag;

    public string Tag { get; }

    /// <summary>Spec S5: hover/focus diff declarations, converted to pseudo-variant atomic rules by
    /// the atomizer pass (pseudo-classes need the ATOMIC pipeline — inline styles can't express them).</summary>
    public List<(string Pseudo, string Prop, string Value)> PseudoDeclarations { get; } = new();

    /// <summary>Pinned.ScrolledStyle: declarations gated by the header's own <c>data-eq-scrolled</c>
    /// (the runtime scroll listener sets it) — converted by the atomizer like pseudo variants.</summary>
    public List<(string Prop, string Value)> ScrolledDeclarations { get; } = new();

    /// <summary>The colours a section's scope declares on this element (#2310, #2311): the atomizer writes their block as one
    /// class and reads every literal from here down through them. Nothing reads it without the atomizer: the direct form
    /// writes each colour as its literal, and what reads a variable is drawn by a stylesheet it has none of.</summary>
    public ThemeColors? Colors { get; set; }

    /// <summary>The browser's own scrollbars from here down, as a section's scope says them again, or null where it does
    /// not (<c>scrollbar-color</c>, which inherits as a computed pair). The atomizer's to write, as
    /// <see cref="Colors"/> is.</summary>
    public string? ScrollbarColor { get; set; }

    /// <summary>What a merge whose stop is a control read (<see cref="MergedReading"/>): it has all become that
    /// control's, so a heading merge around it takes no part from it. Never written into the markup.</summary>
    public bool MergedIntoAControl { get; set; }

    /// <summary>How a merge read this element when it hid it (<see cref="MergedReading"/>), null on any other: what it hid is
    /// still words of the part around it, unlike what an author left out of the reading (TS twin: <c>readByMerge</c>,
    /// #2856). Never written into the markup.</summary>
    public MergeRead? ReadByMerge { get; set; }

    /// <summary>What this part gave the nameable it reached, null on any other element (<see cref="NamingParts"/>). Never
    /// written into the markup.</summary>
    public NamingParts.Reached? Reached { get; set; }

    /// <summary>Attributes emitted VERBATIM (no data- prefix) — SVG needs viewBox/fill/d as-is.</summary>
    public Dictionary<string, string>? RawAttributes { get; set; }

    public override HtmlNode Render()
    {
        var children = Children.Select(c => c.Render()).ToList();
        if (!string.IsNullOrEmpty(InnerHtml))
            children.Insert(0, HtmlNode.Text(InnerHtml));

        var attributes = BuildAttributes();
        if (RawAttributes != null)
        {
            foreach (var raw in RawAttributes) attributes[raw.Key] = raw.Value;
        }

        return new HtmlNode
        {
            Tag = Tag,
            Key = Key,
            Attributes = attributes,
            Events = BuildEvents(),
            Children = children,
        };
    }
}
