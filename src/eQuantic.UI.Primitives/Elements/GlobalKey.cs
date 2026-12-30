namespace eQuantic.UI.Primitives;

/// <summary>
/// An identity a node keeps wherever it is placed in the tree (#797). A node that carries one and leaves
/// its position, and is placed under another parent in the same build, takes its position with it: the
/// stateful components below it keep their instances, and what they hold, instead of starting again. A
/// screen in both arms of an <see cref="AdaptiveNode"/>, a form a window crossing a threshold moves from a
/// column into a row, keeps what was typed into it.
/// <para>
/// Flutter's <c>GlobalKey</c>. It is an identity, not a value: the app makes one and keeps it where the
/// tree is built, in a field of the stateful component that builds it, and hands the same instance to the
/// node on every build. Two nodes of one key on screen at once are each a position of their own, as the
/// web's arms are while a page is served with all of them.
/// </para>
/// <para>
/// It is also how a component speaks of the node: <see cref="EnsureVisible"/> brings it into view, as Flutter's
/// <c>Scrollable.ensureVisible</c> does for a key's context.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class GlobalKey
{
    /// <summary>The order of every ask of every key: a page answers them in it, whichever tree holds the nodes.</summary>
    private static int _asks;

    /// <summary>A key named <paramref name="label"/>, for a reader: the identity is the instance.</summary>
    public GlobalKey(string? label = null)
    {
        Label = label;
    }

    /// <summary>What the key is called where it is read: a debugging aid, never compared.</summary>
    public string? Label { get; }

    /// <summary>
    /// Brings the node that carries the key into view: every scroll view around it moves, the innermost first, and so does
    /// the page (#676). What is pinned over a view covers none of the node.
    /// <para>
    /// It takes effect after the next write of the tree, as <see cref="FocusNode.RequestFocus"/> does, so a node the same
    /// handler adds is the one shown, and at once when nothing is about to be written. An ask made before the node is in
    /// the tree waits for it, and of two asks before one write the later stands. A row a windowed list has not built is no
    /// node yet: <see cref="ScrollView.Request"/> moves a list to where the row will be.
    /// </para>
    /// </summary>
    /// <param name="vertical">Where the node lands from top to bottom.</param>
    /// <param name="horizontal">Where it lands along the line: its start is the reading start.</param>
    /// <param name="animated">Whether the move glides. It never does for a person who asked for less motion.</param>
    public void EnsureVisible(ScrollAlignment vertical = ScrollAlignment.Nearest,
        ScrollAlignment horizontal = ScrollAlignment.Nearest, bool animated = true)
    {
        _asks++;
        Asked = new RevealRequest(this, vertical, horizontal, animated, _asks);
        foreach (var owner in Owners) owner.AskReveal(this);
    }

    /// <summary>What a component asked and no write has answered yet, or null.</summary>
    internal RevealRequest? Asked { get; set; }

    /// <summary>The owners of the trees that hold a node of the key, where a realizer answers an ask: a page that bridges
    /// two trees can give both the key. Empty before a node carries it, after the last one left, and on the server, which
    /// brings nothing into view.</summary>
    internal List<BuildOwner> Owners { get; } = new();

    /// <inheritdoc />
    public override string ToString() => Label is { Length: > 0 } label ? $"GlobalKey({label})" : "GlobalKey";
}
