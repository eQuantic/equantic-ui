using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHAT A LOOK IS NOT (#2567, <c>docs/ELEMENT-TREE-PLAN.md</c> 3.10): anatomy and behaviour, which the component owns
/// and no slot is meant to move. An alignment, a line limit, a clip, a cursor, how a hit is taken, the level of a
/// heading and whether a node is announced are what a component IS; a colour, a type, a distance, a radius, a border, an
/// elevation and a motion are how it LOOKS. The census names the second kind only.
/// <para>
/// By TYPE where a type is only anatomy (every alignment enum), and by the member's name where a number or a flag is.
/// A member the vocabulary gains is a look until it is listed here, which is the safe side: it appears as an entry,
/// where a missing one would be a look nobody can see.
/// </para>
/// </summary>
internal sealed class Anatomy
{
    private static readonly Type[] Types =
    [
        typeof(TextAlignment), typeof(PointerCursor), typeof(MainAlign), typeof(CrossAlign), typeof(HitTestBehavior),
    ];

    /// <summary>What a node does and where it sits: a flex factor, a grid cell, an index, a bound a drag moves between, a
    /// breakpoint, a flag a field is behaved by, a layer's order. Each is a number or a flag, and none is how the node looks.</summary>
    private static readonly string[] Names =
    [
        "Clip", "MaxLines", "HeadingLevel", "ExcludeFromSemantics", "Wrap",
        "Flex", "Shrink", "Row", "Column", "Rows", "Columns", "PinnedRows", "PinnedColumns", "Layer",
        "ActiveIndex", "HighlightedOption", "Min", "Max", "RestOffset", "MediumFrom", "ExpandedFrom",
        "Lines", "Obscure", "Disabled", "Autofocus", "Invalid",
    ];

    /// <summary>Whether a member of this name and type is anatomy.</summary>
    public bool Is(string member, Type type)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        return Types.Contains(core) || Names.Contains(member, StringComparer.OrdinalIgnoreCase);
    }
}
