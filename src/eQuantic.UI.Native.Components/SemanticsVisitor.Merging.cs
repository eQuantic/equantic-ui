using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>The two words that change how many stops a subtree makes, rather than what one of them is.</summary>
internal sealed partial class SemanticsVisitor
{
    /// <summary>
    /// A subtree a reader passes over: nothing in it is a stop, whatever it holds, as the web's
    /// <c>aria-hidden</c> host is read (<c>LowerExcludeSemantics</c>). Not excluding, it is a wrapper and
    /// what it holds speaks for itself.
    /// </summary>
    public bool Visit(ExcludeSemantics node, LayoutNode laidOut) => node.Excluding ? Consumed : Wraps;

    /// <summary>
    /// A part that names a nameable is no stop of its own: what it holds is read where it stands, as the web's host with
    /// no role is. The nameable it reaches reads its words from <see cref="NamedByParts"/>, and a merge around both reads
    /// them once, here (<see cref="MergedParts"/>).
    /// </summary>
    public bool Visit(LabelPart node, LayoutNode laidOut) => ReadPart(laidOut);

    /// <inheritdoc cref="Visit(LabelPart, LayoutNode)"/>
    public bool Visit(DescriptionPart node, LayoutNode laidOut) => ReadPart(laidOut);

    private bool ReadPart(LayoutNode part)
    {
        var first = _nodes.Count;
        foreach (var child in part) SemanticsTree.Walk(child, this);
        var stops = _nodes.Skip(first).Where(stop => !_parts.Runs.Contains(stop.Id)).ToLookup(stop => IsControl(stop.Role));
        _parts.Read(part,
            MergedParts.Joined(stops[true].Where(stop => !_parts.Apart.Contains(stop.Id)).Select(stop => stop.Label)),
            stops[false].Any(stop => !string.IsNullOrWhiteSpace(stop.Label)));
        return Consumed;
    }

    /// <summary>
    /// A part named by its author (#1935): one stop, a picture named by its label at the part's bounds, and nothing it
    /// holds heard besides, as the web's <c>role="img"</c> host makes its children presentational
    /// (<c>LowerSemantics</c>). With no label it is a wrapper and what it holds speaks for itself. Inside a merge it is
    /// one of the stops the merge joins, as a labelled icon is.
    /// </summary>
    public bool Visit(Semantics node, LayoutNode laidOut) =>
        node.Label is { Length: > 0 } label
            ? Announce(new(SemanticRole.Image, IdOf(laidOut), laidOut.Bounds, label, null, false))
            : Wraps;

    /// <summary>
    /// ONE STOP for the subtree: its stops are collected as they would be heard, and joined. When a control
    /// is among them the stop is the FIRST control, with its role, value, states and identity, so the
    /// bridge's activate presses it, named by every stop's name in reading order, its own in its place. A
    /// control after it stays a stop of its own, after the merged one, and its name is its own. With no
    /// control the stop is a group named the same way, at the merge's own identity. Either way the stop has
    /// the merge's bounds: the box a reader outlines is the whole row it hears.
    /// <para>A stop a <see cref="LabelPart"/> names is heard under that name. When the part is inside the merge its words
    /// are read where they stand, once, and a part outside it that names the merged control is read last, as the web lists
    /// it (#2856). A part inside the merge that describes the control is read where it stands too, and describes it no
    /// more.</para>
    /// <para>The web writes the same reading (<c>LowerMergeSemantics</c>): the parts are hidden and named
    /// into the control's <c>aria-labelledby</c>, or into the group's.</para>
    /// <para>With a <see cref="MergeSemantics.HeadingLevel"/> the stop is ONE HEADING instead: a
    /// <see cref="SemanticRole.StaticText"/> named by the joined names and carrying the level, which every
    /// bridge reports as the platform's heading. A control inside is never the stop and no part of the name,
    /// since a heading is not pressed: it stays a stop of its own, after the heading, as the web leaves it.</para>
    /// </summary>
    public bool Visit(MergeSemantics node, LayoutNode laidOut)
    {
        var heard = new List<SemanticNode>();
        // Read where the merge stands, so a control inside a sortable item is described as it is outside a merge.
        var collector = Within(heard, named: _named);
        foreach (var child in laidOut) SemanticsTree.Walk(child, collector);
        if (heard.Count == 0) return Consumed;
        var parts = collector._parts;

        var heading = node.HeadingLevel;
        var control = heading is null ? heard.FindIndex(stop => IsControl(stop.Role)) : -1;
        var names = new List<string>();
        var joined = false;
        for (var i = 0; i < heard.Count; i++)
        {
            if (i != control && IsControl(heard[i].Role)) continue;
            // A name of spaces says nothing, as the web leaves it out (MergedReading.SaysSomething).
            if (parts.Say(heard[i], laidOut) is not { } name || string.IsNullOrWhiteSpace(name)) continue;
            names.Add(name);
            joined |= i != control;
        }
        var label = string.Join(" ", names);

        if (control >= 0)
            _nodes.Add(parts.Merge(heard[control], laidOut, joined ? label : null) with { Bounds = laidOut.Bounds });
        else if (heading is { } level)
        {
            // A heading with nothing to say is no stop, as an empty text is none.
            if (label.Length > 0)
                _nodes.Add(new SemanticNode(SemanticRole.StaticText, IdOf(laidOut), laidOut.Bounds, label, null, false,
                    HeadingLevel: level));
        }
        else
            _nodes.Add(new SemanticNode(SemanticRole.Group, IdOf(laidOut), laidOut.Bounds, label, null, false));
        for (var i = 0; i < heard.Count; i++)
            if (i != control && IsControl(heard[i].Role)) _nodes.Add(heard[i]);
        // A merge around this one reads these parts here too, unless they became the name of a control it may not read.
        if (control < 0) _parts.Take(parts);
        return Consumed;
    }

    /// <summary>
    /// The roles a person operates, the ones a merge's stop becomes. The web reads the same set from the
    /// markup it wrote (<c>MergedReading.IsControl</c>): an element whose role, written or its own, is one of
    /// these.
    /// </summary>
    internal static bool IsControl(SemanticRole role) => role is SemanticRole.Button or SemanticRole.Link
        or SemanticRole.TextField or SemanticRole.CodeField or SemanticRole.Slider or SemanticRole.Checkbox
        or SemanticRole.Switch or SemanticRole.GridCell or SemanticRole.Radio or SemanticRole.Tab
        or SemanticRole.MenuItem or SemanticRole.Option or SemanticRole.Destination or SemanticRole.ComboBox
        or SemanticRole.TreeItem or SemanticRole.EditableComboBox;
}
