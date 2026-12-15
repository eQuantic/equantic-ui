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
[TwinIsTranspiled]
public readonly record struct FocusMove(object? To, bool LeavesView, bool Reveals);
