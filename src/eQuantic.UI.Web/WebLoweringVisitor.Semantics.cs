using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>The two words that change how many stops a subtree makes, rather than what one of them is.</summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>
    /// A SUBTREE HEARD AS ONE STOP (TS twin: lowerMergeSemantics): the child lowered and read by
    /// <see cref="MergedReading"/>, which names the one stop by the parts it hides, and a host around it. Photon's
    /// semantics walk says the same stop. The host takes the child's fill and cap, as the
    /// <see cref="LowerGroup"/> host does: it is the group a reader outlines when nothing in it is a control.
    /// <para>
    /// With a <see cref="MergeSemantics.HeadingLevel"/> the host IS the heading, and what it is written as
    /// is decided AFTER the child is lowered, from the markup the realizer wrote and never from the node
    /// the developer handed over (<see cref="PhrasingContent"/>): an <c>h{level}</c> when everything inside
    /// is phrasing content, so a text title stays the heading a crawler reads, and a <c>div</c> with
    /// <c>role="heading"</c> and <c>aria-level</c> when it is not, since a row cannot sit inside a heading
    /// element. The two are one heading with one name.
    /// </para>
    /// <para>
    /// A host nothing names is no stop, so it takes neither the heading's tag nor a role: an empty title, or one
    /// made only of controls, is a plain host around what it draws, as Photon announces no heading for it (#2060).
    /// An empty <c>h1</c> is a heading a reader lands on and hears nothing from, and a heading with no
    /// <c>aria-labelledby</c> takes the text of the controls inside it for its name.
    /// </para>
    /// </summary>
    private HtmlElement LowerMergeSemantics(MergeSemantics merge)
    {
        var scope = LoweringPath.Scope(_path);
        var child = Lower(merge.Child, null, LoweringPath.Child);
        var attributes = new Dictionary<string, string>();
        var tag = "div";
        var heading = merge.HeadingLevel is not null && child is not null;
        if (child is not null && MergedReading.Merge(child, $"eq-merge-{scope}", heading) is { } named)
        {
            if (merge.HeadingLevel is not { } level) attributes["role"] = "group";
            else if (PhrasingContent.Holds(child)) tag = $"h{level}";
            else
            {
                attributes["role"] = "heading";
                attributes["aria-level"] = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            attributes["aria-labelledby"] = named;
        }
        var host = SemanticsHost(merge.Child, attributes, null, takesPointer: false, tag, heading);
        if (child is not null) host.Children.Add(child);
        return host;
    }

    /// <summary>
    /// A SUBTREE A READER PASSES OVER (TS twin: lowerExcludeSemantics): a host marked
    /// <c>aria-hidden</c> while it excludes, and a plain one when it does not, so the shape is the same
    /// either way and a change of <see cref="ExcludeSemantics.Excluding"/> writes one attribute.
    /// </summary>
    private HtmlElement LowerExcludeSemantics(ExcludeSemantics exclude)
    {
        var host = SemanticsHost(exclude.Child, new Dictionary<string, string>(), null, takesPointer: false);
        if (exclude.Excluding) host.RawAttributes!["aria-hidden"] = "true";
        if (Lower(exclude.Child, null, LoweringPath.Child) is { } child) host.Children.Add(child);
        return host;
    }

    /// <summary>
    /// A PART NAMED BY ITS AUTHOR (TS twin: lowerSemantics, #1935): a host whose role takes the name its author
    /// writes, <c>role="img"</c>, which makes what it holds presentational, so the part is one stop named
    /// <see cref="Semantics.Label"/> and nothing it draws is heard besides, as Photon's semantics walk says it. A
    /// generic host with an <c>aria-label</c> would be read by no one: the role is what makes the name heard. With
    /// no label the host bears no role and what it holds speaks for itself, so the shape is the same either way.
    /// </summary>
    private HtmlElement LowerSemantics(Semantics part)
    {
        var named = part.Label is { Length: > 0 };
        var attributes = named ? new Dictionary<string, string> { ["role"] = "img" } : new Dictionary<string, string>();
        var host = SemanticsHost(part.Child, attributes, named ? part.Label : null, takesPointer: false);
        if (Lower(part.Child, null, LoweringPath.Child) is { } child) host.Children.Add(child);
        return host;
    }

    /// <summary>
    /// A PART THAT NAMES OR DESCRIBES ITS NEAREST NAMEABLE (TS twin: lowerPart, #1916): a host with no role, and the child
    /// lowered inside it. Which nameable it reaches, and the id it then takes, the funnel settles as the walk unwinds
    /// (<see cref="NamingParts"/>).
    /// </summary>
    private HtmlElement LowerPart(SingleChildNode part)
    {
        var host = SemanticsHost(part.Child, new Dictionary<string, string>(), null, takesPointer: false);
        if (Lower(part.Child, null, LoweringPath.Child) is { } child) host.Children.Add(child);
        return host;
    }

    /// <summary>
    /// THE ONE HOST of the nine wrappers that put an element between a parent and its child to carry
    /// semantics (TS twin: semanticsHost): <c>Progress</c>, <c>Adjustable</c>, <c>LiveRegion</c>,
    /// <c>Group</c>, <c>MergeSemantics</c>, <c>ExcludeSemantics</c>, <c>LabelPart</c>, <c>DescriptionPart</c> and
    /// <c>Semantics</c>. It is the web's stand-in for
    /// Flutter's <c>Semantics</c> proxy box, which takes exactly its child's size, and it writes the
    /// rule once: the box a reader outlines is the box it names, so the host takes the child's width
    /// contract (<c>fit-content</c>, or <c>100%</c> when the child fills), the child's cap as
    /// <c>max-width</c>, and <c>100%</c> height when the child fills down. A wrapper that took the
    /// width and dropped the rest is the half-contract that made the Link diverge, and that
    /// <c>RoleBearingHostBoundsTests</c> keeps from coming back (#239, #241); a tenth wrapper comes
    /// through here rather than writing the lines by hand.
    /// <para>
    /// What differs is the role's <paramref name="attributes"/> (none for the four that bear no role, nor for a
    /// <c>Semantics</c> with no label), the accessible <paramref name="label"/>, written right after them when it is
    /// not empty, and
    /// whether the host <paramref name="takesPointer"/> (<c>pointer-events: auto</c>), which the one wrapper
    /// that is a tab stop and operated says, and the <paramref name="tag"/>, a <c>div</c> unless the merge that
    /// is a heading writes an <c>h1</c>–<c>h6</c>. A <paramref name="heading"/> host with no cap of its child's is
    /// capped at the line it sits on (<c>max-width: 100%</c>), as Flutter's proxy box takes its parent's maximum:
    /// a one-line title's text cannot wrap, so <c>fit-content</c> alone grows to the whole text, past the bar and
    /// under its actions, where the ellipsis never shows (#1611). The helper takes the caller's map OVER: it stores it as the
    /// host's attributes and writes the accessible name into it, and <c>Progress</c> and
    /// <c>Adjustable</c> go on writing their value attributes into the same map. The child is not lowered
    /// here, and what a wrapper adds after the host stays with it.
    /// </para>
    /// </summary>
    private RealizedElement SemanticsHost(
        VisualNode child, Dictionary<string, string> attributes, string? label, bool takesPointer, string tag = "div",
        bool heading = false)
    {
        var fills = Fills(child);
        var cap = CapsAt(child);
        var host = new RealizedElement(tag)
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : "fit-content",
                MaxWidth = Size(cap) ?? (heading ? "100%" : null),
                PointerEvents = takesPointer ? "auto" : null,
                Height = fills.Height ? "100%" : null,
            },
            RawAttributes = attributes,
        };
        if (label is { Length: > 0 }) attributes["aria-label"] = label;
        return host;
    }
}
