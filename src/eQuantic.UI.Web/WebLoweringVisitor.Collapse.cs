using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

internal sealed partial class WebLoweringVisitor
{
    /// <summary>
    /// The collapsed look of a box, or null for a box that declares none (#1558). The states a picture shows
    /// (<see cref="SimulatedState"/>) are written into the box's resting declarations, which the collapse outweighs,
    /// and a real one beats the collapse member by member, so a member one of them sets is the state's: the look is
    /// handed those diffs and leaves the members be. The enabled-control rule of the states is the one the box's own
    /// states follow. The TypeScript twin reads the same ones in <c>lowerBox</c>.
    /// </summary>
    private CollapsedLook? CollapsedLookOf(in BoxStyle style)
    {
        // A collapsed border blends colours alone, so its widths and lines are the box's own (#712).
        style.RequireCollapsedBorder();
        if (style.Collapsed is not { IsEmpty: false } collapsed) return null;
        var shown = new List<StyleDiff>(3);
        if (!_inDisabledControl && _simulated.HasFlag(SimulatedState.Hovered) && style.Hover is { IsEmpty: false } hover)
            shown.Add(hover);
        if (!_inDisabledControl && _simulated.HasFlag(SimulatedState.Focused) && style.Focus is { IsEmpty: false } focus)
            shown.Add(focus);
        if (!_inDisabledControl && _simulated.HasFlag(SimulatedState.Pressed) && style.Pressed is { IsEmpty: false } pressed)
            shown.Add(pressed);
        return new CollapsedLook(style, collapsed, shown, _context.Theme, _section);
    }
}
