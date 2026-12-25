namespace eQuantic.UI.Primitives;

/// <summary>
/// Where the focus goes, as the <see cref="FocusManager"/> answers a walk or a request (#1897): the realizer lands
/// there and reports it back with <see cref="FocusManager.Focused"/>.
/// </summary>
/// <param name="To">The position the focus lands on, or null for no stop: nothing is focused, which is a clear
/// when something is, and for a modal scope with no stop the keyboard held where nothing behind it can take it.</param>
/// <param name="LeavesView">The walk went past the outermost scope of a manager made with
/// <c>leavesViewAtRoot</c>: the focus leaves the page, which only the browser's own Tab can do.</param>
/// <param name="Reveals">Whether the realizer brings the stop into view as it lands: a walk does (Tab, Shift+Tab,
/// <see cref="FocusNode.NextFocus"/>, <see cref="FocusNode.PreviousFocus"/>), as Flutter's traversal policy calls
/// <c>Scrollable.ensureVisible</c>, and a request does not, as Flutter's <c>requestFocus</c> scrolls nothing: a
/// composite given the keyboard back after a field inside it closed stays where the person was. A stop that shows a
/// caret (a field, a code surface, a sheet) brings it into view either way, as it does on taking the keyboard.</param>
/// <param name="Enters">The move takes the focus into the modal layer the frame shows on top (#1899): one that just
/// opened, or one the focus escaped from. A realizer that cannot land in the pass that wrote the layer lands later, on
/// what <see cref="FocusManager.EnterLayer"/> answers then.</param>
/// <param name="Opener">The position whose focus a layer that closed gives back (#1899), which <paramref name="To"/> is
/// unless that control is gone; null for every other move.</param>
/// <param name="Replaces">The field somebody was typing in, whose place <paramref name="To"/> took under the same node
/// (#2836): the realizer lands with the caret and the selection where they were. Null for every other move.</param>
[TwinIsTranspiled]
public readonly record struct FocusMove(object? To, bool LeavesView, bool Reveals, bool Enters = false, object? Opener = null,
    object? Replaces = null);
