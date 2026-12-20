using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// TWO BUILT TREES, SIDE BY SIDE (#2567): the same position in each, the same node type, the looks compared. A look is
/// MOVED when its value differs, when its node is another kind of node, or when its position exists in one tree alone
/// (a border a width of zero removes has been reached). It is UNMOVED when both draw it the same.
/// <para>
/// The walk carries the innermost component of the catalog on a stack, so a node is named for the component whose build
/// made it (a dialog's button is the button's), and a node of no component of the catalog, the page a test puts a dialog
/// on, is nobody's. It skips what the developer handed the component, and what that holds.
/// </para>
/// </summary>
internal sealed class LookWalk(LookReader reader, IReadOnlySet<Type> catalog)
{
    /// <summary>Every look of <paramref name="before"/>, said as moved or not by <paramref name="after"/>.</summary>
    public IReadOnlyList<LookOccurrence> Compare(BuiltTree before, BuiltTree after)
    {
        var found = new List<LookOccurrence>();
        Visit(before.Root, after.Root, before, null, "", found);
        return found;
    }

    private void Visit(Element before, Element? after, BuiltTree beforeTree, string? component,
        string position, List<LookOccurrence> found)
    {
        var node = before.Configuration;
        if (beforeTree.Handed.Contains(node)) return;
        if (before is ComponentElement built && catalog.Contains(built.Component.GetType())) component = built.Component.GetType().Name;

        var same = after is not null && after.Configuration.GetType() == node.GetType();
        if (component is not null)
        {
            var now = same ? reader.Read(after!.Configuration).ToDictionary(look => look.Path, look => look.Value, StringComparer.Ordinal) : null;
            foreach (var look in reader.Read(node))
                found.Add(new LookOccurrence(component, position, look,
                    now is null || !now.TryGetValue(look.Path, out var value) || value != look.Value));
        }

        for (var slot = 0; before.ChildAt(slot) is { } child; slot++)
            Visit(child, same ? after!.ChildAt(slot) : null, beforeTree, component, $"{position}.{slot}", found);
    }
}
