using eQuantic.UI.Primitives;

namespace eQuantic.UI.Email;

/// <summary>
/// What an email may contain, asked of the vocabulary once and answered by BOTH alternatives.
///
/// <para>
/// A message has two bodies — the HTML (<see cref="EmailVisitor"/>) and the <c>text/plain</c>
/// (<see cref="EmailTextVisitor"/>) — built from the same tree so they cannot drift. Seven words
/// cross into that medium: <see cref="Column"/>, <see cref="Row"/>, <see cref="Text"/>,
/// <see cref="Box"/>, <see cref="Image"/>, <see cref="Link"/>, and the component seam. They are
/// abstract here, because each alternative writes them differently; a <see cref="Group"/>, a
/// <see cref="MergeSemantics"/>, an <see cref="ExcludeSemantics"/>, the two parts and a <see cref="Semantics"/>
/// reach a message as the child they hold, in both. The other THIRTY-FOUR are
/// refused, and refused IDENTICALLY — one <see cref="Refuse"/>, inherited by both.
/// </para>
///
/// <para>
/// THAT SHARING IS THE POINT, and it closes a real divergence. The HTML walker always had a loud
/// default arm; the plain-text walker had NO default at all, so a node neither of them supports
/// fell out of its switch in silence and the two parts of the same message disagreed about what the
/// tree meant. Here there is one list, one reason, and no arm to fall out of.
/// </para>
///
/// <para>
/// The refusal is not a gap to be closed later. An email is a printed page that happens to have
/// links: Outlook renders with Word's engine, so scrolling, pressing and dragging are not SMALLER
/// in this medium, they are nothing. A node leaving the refused set means the medium learned
/// something, which is why the set is written out rather than caught by a default.
/// </para>
/// </summary>
internal abstract partial class EmailWalk : IVisualNodeVisitor<Nothing, Nothing>
{
    /// <summary>
    /// A shared component expands here — via <c>Build</c>, NOT the web's <c>BuildContained</c>, and
    /// the divergence is deliberate: BuildContained catches a component's throw and renders a
    /// describe-box in its place, which is right on a live page a developer is looking at and wrong
    /// in a message about to be SENT to a reader. In email, a broken component must fail the send,
    /// never reach an inbox dressed as content.
    /// <para>
    /// THE BOUND IS NOT PART OF THE DIVERGENCE, and for a while it was taken to be. An implementor
    /// opens <c>ComponentBoundary.Enter</c> around the expansion, which shares the one depth counter
    /// with the containing realizers and THROWS where they contain — catchable, so the render fails
    /// and nothing is sent. Without it a component that builds itself walked back into Build forever
    /// and died on a <c>StackOverflowException</c>: uncatchable, so the sending process went with it
    /// and reported nothing at all, which is the one outcome worse than a failed send.
    /// </para>
    /// </summary>
    public abstract Nothing Visit(UiComponent node, Nothing state);

    /// <summary>A value for a subtree reaches a message as the child it holds. A <see cref="Theme"/>
    /// draws its child in the theme it holds, as on every other target: the components below it build
    /// with that theme, and the colours the medium picks for its nodes are that theme's.</summary>
    public Nothing Visit(InheritedComponent node, Nothing state) =>
        node.Child.Accept(node is Theme theme ? Under(theme.Value) : this, state);

    /// <summary>This walk, writing into the same body, for a subtree drawn in another theme.</summary>
    private protected abstract EmailWalk Under(IAppTheme theme);

    /// <summary>A labelled group reaches a message as the child it holds: it draws nothing, and the
    /// heading a reader sees is the child's own.</summary>
    public Nothing Visit(Group node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>A control of several nodes reaches a message as the child it holds: an email draws no state.</summary>
    public Nothing Visit(Control node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>A subtree heard as one, or not at all, reaches a message as the child it holds: what a
    /// screen reader makes of a message is the mail client's, and both draw nothing of their own.</summary>
    public Nothing Visit(MergeSemantics node, Nothing state) => node.Child.Accept(this, state);

    /// <inheritdoc cref="Visit(MergeSemantics, Nothing)"/>
    public Nothing Visit(ExcludeSemantics node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>The part that names a nameable reaches a message as the child it holds: what a reader makes of a message
    /// is its mail client's, and the words are the same without the part (#1916).</summary>
    public Nothing Visit(LabelPart node, Nothing state) => node.Child.Accept(this, state);

    public Nothing Visit(BorderCutout node, Nothing state) => node.Child.Accept(this, state);

    /// <inheritdoc cref="Visit(LabelPart, Nothing)"/>
    public Nothing Visit(DescriptionPart node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>A part named by its author reaches a message as the child it holds, as a merged or an excluded subtree
    /// does: what a screen reader makes of a message is the mail client's (#1935).</summary>
    public Nothing Visit(Semantics node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>A value that moves reaches a message as the child built for the value the node appears at: a message
    /// is drawn once, as the server draws a page's first frame (#1559).</summary>
    public Nothing Visit(AnimatedBuilder node, Nothing state) => node.Builder(node.ArrivalValue).Accept(this, state);

    /// <summary>What a person asks the menu of reaches a message as the child it holds: a message has no menu
    /// to ask for, and the content is the same without one (#1531).</summary>
    public Nothing Visit(ContextTarget node, Nothing state) => node.Child.Accept(this, state);
    /// <summary>A subtree that fades along a mask reaches a message as the child it holds, whole: a mail client
    /// has no mask to composite it with, and the content is the same without the fade (#1938).</summary>
    public Nothing Visit(OpacityMask node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>A Hero reaches a message as its child: there is no other screen for it to fly to (#1561).</summary>
    public Nothing Visit(Hero node, Nothing state) => node.Child.Accept(this, state);

    public Nothing Visit(HeroPicture node, Nothing state) => Refuse(node);
    /// <summary>A pointer heard over a subtree is, in a message, the subtree (#1562): nothing in an email has a
    /// pointer to hear.</summary>
    public Nothing Visit(Listener node, Nothing state) => node.Child.Accept(this, state);
    /// <summary>Gestures of the app's own over a subtree are, in a message, the subtree (#1563): nothing in an
    /// email has a pointer to recognize.</summary>
    public Nothing Visit(RawGestureDetector node, Nothing state) => node.Child.Accept(this, state);
    /// <summary>The focus of a subtree is, in a message, the subtree (#1897): nothing in an email takes the keyboard.</summary>
    public Nothing Visit(Focus node, Nothing state) => node.Child.Accept(this, state);
    /// <summary>A group the focus walks inside is, in a message, the group as it stands (#1897).</summary>
    public Nothing Visit(FocusScope node, Nothing state) => node.Child.Accept(this, state);
    /// <summary>A list a pointer sorts is, in a message, the list as it stands (#1535): nothing in an email is
    /// dragged, and nothing in the list needs it to be read.</summary>
    public Nothing Visit(Sortable node, Nothing state) => node.Child.Accept(this, state);

    /// <inheritdoc cref="Visit(Sortable, Nothing)"/>
    public Nothing Visit(SortableItem node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>An area items are carried over is, in a message, the area as it stands (#2117): nothing in an email
    /// is carried, and nothing in the area needs it to be read.</summary>
    public Nothing Visit(DropZone node, Nothing state) => node.Child.Accept(this, state);

    /// <inheritdoc cref="Visit(DropZone, Nothing)"/>
    public Nothing Visit(DragItem node, Nothing state) => node.Child.Accept(this, state);

    /// <summary>
    /// The one refusal, loud and naming the node — the repo's rule: never a silent divergence. The
    /// alternative is a message that goes out without a piece of itself and says nothing about it.
    /// </summary>
    private protected static Nothing Refuse(VisualNode node) =>
        throw new NotSupportedException(
            $"A {node.GetType().Name} cannot be realized in an email: the medium has no "
            + "scrolling, no interaction and no script. Compose the message from Column, "
            + "Row, Text, Box, Image and Link.");
}
