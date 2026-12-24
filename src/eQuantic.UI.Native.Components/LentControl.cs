using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The control a pressable lends itself to (#2319, #2494): a pressable whose content IS one control, a Menu around the
/// icon button that opens it, is that control. The semantics walk reads the pair as one button, named by the pressable
/// and announced with its id, and a click on that button runs both presses, the control's and then the pressable's, as it
/// bubbles on the web. One rule for both walks, so a reader and a press never disagree about which pairs are one control.
/// </summary>
internal static class LentControl
{
    /// <summary>The control <paramref name="node"/>, laid out as <paramref name="laidOut"/>, lends itself to, or null when
    /// it lends itself to none: only an enabled button lends itself, as on the web. One that may not take the keyboard
    /// lends itself too (#2646): the control answers for the keyboard, and the pair is that control.</summary>
    public static LayoutNode? Of(Pressable node, LayoutNode laidOut) =>
        node.Role == PressableRole.Button && !node.Disabled ? ControlAtRoot(laidOut) : null;

    /// <summary>The presses a click on that control runs before <paramref name="node"/>'s, or null when it lends itself to
    /// none: the control's, and first those of the control IT lends itself to, for a pressable around a pressable around a
    /// button (#2492).</summary>
    public static LentPress? PressOf(Pressable node, LayoutNode laidOut) =>
        Of(node, laidOut) is { Source: Pressable control, Element: { } position } held
            ? new LentPress(control, position, PressOf(control, held)) { TakesKeyboard = TakesKeyboard(control, held) }
            : null;

    /// <summary>Whether the keyboard reaches the innermost control of <paramref name="node"/>, itself when it holds none. A
    /// pressable around it is asked nothing: on the web one that may not take the keyboard is a span around a button that
    /// stays in the Tab order.</summary>
    private static bool TakesKeyboard(Pressable node, LayoutNode laidOut) =>
        ControlAtRoot(laidOut) is { Source: Pressable control } held ? TakesKeyboard(control, held) : node.CanRequestFocus;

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
            if (OnlyChildOf(at) is not { } only) return null;
            // An enabled one only, as on the web: a disabled control lent the press around it would run a press a
            // reader hears as disabled.
            if (only.Source is Pressable pressable)
                return pressable.Role == PressableRole.TreeItem || pressable.Disabled ? null : only;
            // A component is what it builds, and a box only holds what it holds.
            if (only.Source is not (Box or UiComponent)) return null;
            at = only;
        }
    }

    /// <summary>The position of the link a pressable's content IS, through the boxes, the components and the enabled
    /// pressables that only hold it, or null (#2747). Such a pressable runs when the link is followed, as it does in a
    /// browser, where the link's click bubbles to it: a menu closes with the link a person follows in it.</summary>
    public static Element? LinkOf(LayoutNode laidOut)
    {
        var at = laidOut;
        while (OnlyChildOf(at) is { } only)
        {
            if (only.Source is Link) return only.Element;
            if (only.Source is not (Box or UiComponent or Pressable { Disabled: false })) return null;
            at = only;
        }
        return null;
    }

    private static LayoutNode? OnlyChildOf(LayoutNode node)
    {
        LayoutNode? only = null;
        foreach (var child in node)
        {
            if (only is not null) return null;
            only = child;
        }
        return only;
    }
}
