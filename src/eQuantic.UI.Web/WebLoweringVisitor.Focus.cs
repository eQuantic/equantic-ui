using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The focus nodes (#1897): <see cref="Focus"/> and <see cref="FocusScope"/> lower to a layout-transparent host the
/// runtime's focus driver (<c>dom/focus-manager.ts</c>) reads the focus chain of every stop from, as the gesture arena
/// reads a detector's host (<see cref="LowerRawGestureDetector"/>). The host is marked <c>data-eq-focus</c>, whose value
/// says which of the two it is, and the driver asks it for its node, its <c>onFocusChange</c> and its autofocus through
/// the <c>eq-focus</c> event. The server declares the event and answers nothing: the node is the client's. The client
/// twins are <c>lowerFocus</c> and <c>lowerFocusScope</c>. A code surface and a sheet mark the input they take the
/// keyboard through the same way (#1900), for the node their model holds.
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>The mark of a <see cref="Focus"/>'s host (the TypeScript twin writes the same).</summary>
    private const string FocusMark = "node";

    /// <summary>The mark of a <see cref="FocusScope"/>'s host.</summary>
    private const string FocusScopeMark = "scope";

    /// <summary>
    /// A <see cref="Focus"/>: its host, made a stop of its own (<c>tabindex="0"</c>) when the child lowered to nothing the
    /// keyboard can reach, as Flutter's <c>Focus</c> around no focusable is a focusable of its own and Photon records a
    /// stop for its box. Around a control nobody can use now it is none: Tab goes past it as past the control. A node that
    /// may not take the focus makes no stop, which a press would focus in the browser.
    /// What decides it is what the client's lowering reads too, so the markup written here is the markup it hydrates.
    /// <para>
    /// One that asks for the focus as it appears writes <c>autofocus</c> on a text field when that is its first stop
    /// (#1900): the browser focuses it as it parses the page, before any script, and what is typed meanwhile is not lost.
    /// </para>
    /// </summary>
    private HtmlElement LowerFocus(Focus focus)
    {
        var (host, child) = FocusHost(focus.Child, FocusMark);
        var mayTakeFocus = focus.CanRequestFocus ?? focus.FocusNode?.CanRequestFocus ?? true;
        if (focus.Autofocus && mayTakeFocus && child is not null) Focusables.AutofocusText(child);
        if (mayTakeFocus && (child?.Render() is not { } drawn || !(Focusables.Holds(drawn) || Focusables.HoldsDisabled(drawn))))
            host.TabIndex = 0;
        return host;
    }

    /// <summary>A <see cref="FocusScope"/>: its host, which is never a stop (the stops under it stand under its scope).</summary>
    private HtmlElement LowerFocusScope(FocusScope scope) => FocusHost(scope.Child, FocusScopeMark).Host;

    /// <summary>
    /// The same layout-transparent div every wrapper of a subtree lowers to, marked for the driver, around what the child
    /// lowered to. It carries the child's width contract as the child is written, and as it was drawn: what a component
    /// fills is known only once it has built, and most of what an app gives a focus to is one (a field, a picker, #1900).
    /// </summary>
    private (RealizedElement Host, HtmlElement? Child) FocusHost(VisualNode node, string mark)
    {
        var fills = Fills(node);
        var style = new HtmlStyle
        {
            Width = fills.Width ? "100%" : null,
            MaxWidth = Size(CapsAt(node)),
            Height = fills.Height ? "100%" : null,
        };
        var element = new RealizedElement("div")
        {
            ClassName = StandIn,
            Style = style,
            RawAttributes = new Dictionary<string, string> { ["data-eq-focus"] = mark },
        };
        element.CustomEvents["eq-focus"] = ClientDispatches;
        var child = Lower(node, horizontalAxis: null, LoweringPath.Child);
        if (child is not null)
        {
            TakeAllItAsksFor(style, child);
            // A field's shell is as tall as its container and centres the field in it by its class (.eq-field), so its host
            // hands it that height and keeps the field's own as its least. A field does not FILL for that: one in a corner
            // of a stack stands in its corner (Fills).
            if (IsAFieldsShell(child)) style.Height = "100%";
            element.Children.Add(child);
        }
        return (element, child);
    }

    /// <summary>Whether what a child lowered to is a field's shell, read through the elements that draw no box. The
    /// TypeScript twin is <c>isAFieldsShell</c>.</summary>
    private static bool IsAFieldsShell(HtmlElement element) => DrawsNoBox(element)
        ? element.Children.OfType<HtmlElement>().ToList() is [var only] && IsAFieldsShell(only)
        : element.ClassName?.Split(' ').Contains(FieldShell) == true;
}
