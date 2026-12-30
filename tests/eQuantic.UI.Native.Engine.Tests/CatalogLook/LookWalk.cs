using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// TWO BUILT TREES, SIDE BY SIDE (#2567): the same node in each, the same node type, the looks compared. A look is MOVED when
/// its node is in both trees and its value differs (a border a width of zero removes has been reached: its width is not there
/// any more). It is UNMOVED when both draw it the same, and it says NOTHING when its node is in one tree alone: a slot value
/// that adds or removes a node (a divider with no inset draws no wrapper) moved the node's EXISTENCE, and the looks the node
/// carries are no more reached for it. Only a rank in which the node is drawn can move them.
/// <para>
/// The children of a node are ALIGNED, not matched by index: by the longest common subsequence of their kinds (a node's type,
/// and whether it holds a child, which tells a wrapper from the node it wraps), so that a node that exists in one tree alone does
/// not shift every later sibling against another node and mark a look the component writes as moved by comparing it with a
/// neighbour's. A node aligned with none is still the same node where the other tree draws it alone in a box of its own.
/// </para>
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
                    now is not null && (!now.TryGetValue(look.Path, out var value) || value != look.Value)));
        }

        var mine = Children(before);
        var theirs = same ? Children(after!) : [];
        var partner = Align(mine, theirs);
        var held = Wrapped(mine, theirs, partner);
        for (var slot = 0; slot < mine.Count; slot++)
            Visit(mine[slot], partner[slot] is { } at ? theirs[at] : held[slot], beforeTree, component, $"{position}.{slot}", found);
    }

    /// <summary>For each of <paramref name="mine"/> aligned with no node, the same node where the other tree draws it in a
    /// box of its own, or in a stack over another layer: a slot that states a part's look wraps the part (#2602) or lays it
    /// over one (a field's indicator under its row, #815), and what it sets on the part has moved.</summary>
    private static Element?[] Wrapped(List<Element> mine, List<Element> theirs, int?[] partner)
    {
        var held = new Element?[mine.Count];
        var taken = partner.OfType<int>().ToHashSet();
        for (var slot = 0; slot < mine.Count; slot++)
        {
            if (partner[slot] is not null) continue;
            for (var at = 0; at < theirs.Count; at++)
            {
                if (taken.Contains(at)) continue;
                var same = Wrapping(theirs[at]).FirstOrDefault(found => found.Configuration.GetType() == mine[slot].Configuration.GetType()
                    && (found.ChildAt(0) is null) == (mine[slot].ChildAt(0) is null));
                if (same is null) continue;
                held[slot] = same;
                taken.Add(at);
                break;
            }
        }
        return held;
    }

    /// <summary>What a node may stand for: the one node a box holds, or a layer of a stack, the top one first, since a slot
    /// lays a layer of its own under a node.</summary>
    private static IEnumerable<Element> Wrapping(Element outer) => outer.Configuration switch
    {
        Box when Children(outer) is [var only] => [only],
        Stack => Enumerable.Reverse(Children(outer)),
        _ => [],
    };

    private static List<Element> Children(Element at)
    {
        var children = new List<Element>();
        for (var slot = 0; at.ChildAt(slot) is { } child; slot++) children.Add(child);
        return children;
    }

    /// <summary>For each of <paramref name="mine"/>, the index of the node of <paramref name="theirs"/> it is aligned with, by the
    /// longest common subsequence of node types, or null when it is aligned with none.</summary>
    private static int?[] Align(List<Element> mine, List<Element> theirs)
    {
        var partner = new int?[mine.Count];
        bool Same(int i, int j) => mine[i].Configuration.GetType() == theirs[j].Configuration.GetType()
            && (mine[i].ChildAt(0) is null) == (theirs[j].ChildAt(0) is null);
        // The common head and tail first, which is every pair of trees that differ in no node.
        int head = 0, tail = 0;
        while (head < mine.Count && head < theirs.Count && Same(head, head)) { partner[head] = head; head++; }
        while (tail < mine.Count - head && tail < theirs.Count - head && Same(mine.Count - 1 - tail, theirs.Count - 1 - tail))
        {
            partner[mine.Count - 1 - tail] = theirs.Count - 1 - tail;
            tail++;
        }
        int rows = mine.Count - head - tail, columns = theirs.Count - head - tail;
        if (rows == 0 || columns == 0) return partner;
        var lengths = new int[rows + 1, columns + 1];
        for (var i = rows - 1; i >= 0; i--)
            for (var j = columns - 1; j >= 0; j--)
                lengths[i, j] = Same(head + i, head + j) ? lengths[i + 1, j + 1] + 1 : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);
        for (int i = 0, j = 0; i < rows && j < columns;)
        {
            if (Same(head + i, head + j)) { partner[head + i] = head + j; i++; j++; }
            else if (lengths[i + 1, j] >= lengths[i, j + 1]) i++;
            else j++;
        }
        return partner;
    }
}
