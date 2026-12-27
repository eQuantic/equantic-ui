using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHAT A LOOK IS NOT (#2567, <c>docs/ELEMENT-TREE-PLAN.md</c> 3.10): anatomy and behaviour, which the component owns and
/// no slot is meant to move. An alignment, a line limit, a clip, a cursor, how a hit is taken, the level of a heading and
/// whether a node is announced are what a component IS; a colour, a type, a distance, a radius, a border, an elevation and
/// a motion are how it LOOKS. The census names the second kind only.
/// <para>
/// EVERYTHING ELSE IS READ, an enum on a node included, and a zero or a flag at rest on a member that can be unset (a
/// nullable: something wrote it). Each exclusion below carries its reason, so a member the vocabulary gains is a look until it
/// is listed here with why: it appears as an entry, which is the safe side, where a missing one would be a look nobody can see.
/// </para>
/// </summary>
internal sealed class Anatomy
{
    /// <summary>One exclusion: members of a type, or members of a name, and why they are not a look.</summary>
    private sealed record Exclusion(Type? Type, string? Member, string Reason, Type? Owner = null);

    private static readonly Exclusion[] Exclusions =
    [
        new(typeof(TextAlignment), null, "an alignment: where a text sits in its line"),
        new(typeof(MainAlign), null, "an alignment: where a line's children sit along it"),
        new(typeof(CrossAlign), null, "an alignment: where a line's children sit across it"),
        new(typeof(PointerCursor), null, "the cursor: what the pointer shows, no paint"),
        new(typeof(HitTestBehavior), null, "behaviour: how a node takes a hit"),
        new(typeof(PressableRole), null, "semantics: what a screen reader says a press is"),
        new(typeof(AnchorPlacement), null, "anatomy: on which side of its anchor a panel opens"),
        new(typeof(AnchorPanelRole), null, "semantics: what a screen reader says a panel is"),
        new(typeof(TextEntryKind), null, "behaviour: which keyboard and which characters a field takes"),
        new(typeof(Autofill), null, "behaviour: what the browser or the platform offers to fill a field with"),
        new(typeof(NavigableRole), null, "semantics: what a screen reader says a group of rows is"),
        new(typeof(ScrollAxis), null, "anatomy: which way a view scrolls"),
        new(null, null, "placement: where a positioned node sits in its stack, an offset from an edge or a fraction of the stack", typeof(Positioned)),
        new(null, "Clip", "a clip: whether a box cuts what overflows it"),
        new(null, "MaxLines", "a line limit"),
        new(null, "HeadingLevel", "semantics: the level of a heading"),
        new(null, "ExcludeFromSemantics", "semantics: whether a node is announced"),
        new(null, "Wrap", "anatomy: whether a line breaks into runs"),
        new(null, "Flex", "anatomy: a flex factor"),
        new(null, "Shrink", "anatomy: a flex factor"),
        new(null, "Row", "anatomy: a cell's row in a grid"),
        new(null, "Column", "anatomy: a cell's column in a grid"),
        new(null, "Rows", "anatomy: how many rows a cell spans"),
        new(null, "Columns", "anatomy: how many columns a cell spans"),
        new(null, "PinnedRows", "anatomy: how many rows stay in view"),
        new(null, "PinnedColumns", "anatomy: how many columns stay in view"),
        new(null, "Layer", "anatomy: the order a positioned node is stacked in"),
        new(null, "ActiveIndex", "behaviour: which row of a panel is highlighted"),
        new(null, "HighlightedOption", "behaviour: which option of a list is highlighted"),
        new(null, "Min", "behaviour: the bound a drag moves to"),
        new(null, "Max", "behaviour: the bound a drag moves to"),
        new(null, "RestOffset", "behaviour: where a drag comes to rest"),
        new(null, "OffsetCorrection", "behaviour: how far a scroll view moves so what is being read stays in place"),
        new(null, "MediumFrom", "anatomy: the width an adaptive node changes arm at"),
        new(null, "ExpandedFrom", "anatomy: the width an adaptive node changes arm at"),
        new(null, "Lines", "anatomy: how many lines a field shows"),
        new(null, "Obscure", "behaviour: whether a field hides what is typed"),
        new(null, "Disabled", "behaviour: whether a node takes input"),
        new(null, "Autofocus", "behaviour: whether a field takes the focus"),
        new(null, "SelectOnFocus", "behaviour: whether a field selects its text as it takes the focus"),
        new(null, "Invalid", "behaviour: whether a field is in error"),
    ];

    /// <summary>Whether a member of this name and type, declared by <paramref name="owner"/> (a node, or a style value), is anatomy.</summary>
    public bool Is(string member, Type type, Type? owner = null)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        return Exclusions.Any(exclusion => exclusion.Owner is not null
            ? exclusion.Owner == owner
            : exclusion.Type == core || exclusion.Member is not null && string.Equals(exclusion.Member, member, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The members and types this reader leaves out, each with why.</summary>
    public IEnumerable<string> Listed() => Exclusions.Select(exclusion => $"{exclusion.Type?.Name ?? exclusion.Member ?? exclusion.Owner?.Name}: {exclusion.Reason}");
}
