using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// What a screen reader is told the screen holds. A reader asks for one node at a time, and walking the whole layout for
/// each would cost a full pass for every word it speaks, so the questions between two frames are answered from one walk.
/// </summary>
internal sealed class SemanticsSnapshot(Func<IReadOnlyList<SemanticNode>> semantics)
{
    // Null while nothing is kept, which a screen that holds nothing is not: that one was walked too.
    private IReadOnlyList<SemanticNode>? _tree;

    /// <summary>The screen as it is, walked on the first question since what was kept was dropped.</summary>
    internal IReadOnlyList<SemanticNode> Current => _tree ??= semantics();

    /// <summary>
    /// A frame was drawn. Heard by a reader, answers what the screen held before it, or null when it holds the same. With
    /// nobody listening the screen is not walked, and what was kept is dropped, since it may be another screen by the time
    /// somebody asks (#3311).
    /// </summary>
    internal IReadOnlyList<SemanticNode>? Drawn(bool heard)
    {
        if (!heard)
        {
            _tree = null;
            return null;
        }

        var before = _tree ?? [];
        _tree = semantics();
        return Same(before, _tree) ? null : before;
    }

    /// <summary>Two trees are the same when every node is: the record struct's own equality, which covers role, id, bounds,
    /// label, value and state.</summary>
    private static bool Same(IReadOnlyList<SemanticNode> a, IReadOnlyList<SemanticNode> b)
    {
        if (a.Count != b.Count) return false;
        for (var index = 0; index < a.Count; index++)
            if (!a[index].Equals(b[index])) return false;
        return true;
    }
}
