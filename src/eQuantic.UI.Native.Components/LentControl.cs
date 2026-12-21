using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The control a pressable lends itself to (#2319, #2494): a pressable whose content IS one control, a Menu around the
/// icon button that opens it, is that control. The semantics walk reads the pair as one button, named by the pressable
/// and announced with its id, and the host runs both presses wherever one is asked for, the control's and then the
/// pressable's, as the control's click reaches the pressable on the web as it bubbles. One rule for both walks, so a
/// reader and a press never disagree about which pairs are one control.
/// </summary>
internal static class LentControl
{
    /// <summary>The control <paramref name="node"/>, laid out as <paramref name="laidOut"/>, lends itself to, or null when
    /// it lends itself to none: only an enabled button that may take the keyboard lends itself, as on the web.</summary>
    public static LayoutNode? Of(Pressable node, LayoutNode laidOut) =>
        node.Role == PressableRole.Button && !node.Disabled && node.CanRequestFocus ? ControlAtRoot(laidOut) : null;

    /// <summary>The presses a click on that control runs before <paramref name="node"/>'s, or null when it lends itself to
    /// none: the control's, and first those of the control IT lends itself to, for a pressable around a pressable around a
    /// button (#2492).</summary>
    public static LentPress? PressOf(Pressable node, LayoutNode laidOut) =>
        Of(node, laidOut) is { Source: Pressable control, Element: { } position } held
            ? new LentPress(control, position, PressOf(control, held))
            : null;

    /// <summary>The one control a pressable's content IS (web twin: <c>controlAtRoot</c>, #2319): the pressable at the
    /// content's root, through the boxes and the components that only hold it, which the web lowers to the
    /// <c>&lt;button&gt;</c>, or the span of one that yielded, its twin looks for. A tree item is neither there (a
    /// <c>div</c>, #1529), a link or a drawing's input shape is no pressable here, and a disabled one would run a press a
    /// reader hears as disabled, so none of them is lent to on either side. Null when the content holds more than one
    /// thing, or anything a reader hears besides that control.</summary>
    private static LayoutNode? ControlAtRoot(LayoutNode laidOut)
    {
        var at = laidOut;
        while (true)
        {
            LayoutNode? only = null;
            var count = 0;
            foreach (var child in at)
            {
                only = child;
                count++;
            }
            if (count != 1 || only is null) return null;
            // An enabled one only, as on the web: a disabled control lent the press around it would run a press a
            // reader hears as disabled.
            if (only.Source is Pressable pressable)
                return pressable.Role == PressableRole.TreeItem || pressable.Disabled ? null : only;
            // A component is what it builds, and a box only holds what it holds.
            if (only.Source is not (Box or UiComponent)) return null;
            at = only;
        }
    }
}
