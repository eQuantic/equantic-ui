using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The focus nodes (#1897): <see cref="Focus"/> and <see cref="FocusScope"/> lower to a layout-transparent host the
/// runtime's focus driver (<c>dom/focus-manager.ts</c>) reads the focus chain of every stop from, as the gesture arena
/// reads a detector's host (<see cref="LowerRawGestureDetector"/>). The host is marked <c>data-eq-focus</c>, whose value
/// says which of the two it is, and the driver asks it for its node, its <c>onFocusChange</c> and its autofocus through
/// the <c>eq-focus</c> event. The server declares the event and answers nothing: the node is the client's. The client
/// twins are <c>lowerFocus</c> and <c>lowerFocusScope</c>.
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
    /// stop for its box. A node that may not take the focus makes no stop, which a press would focus in the browser.
    /// What decides it is what the client's lowering reads too, so the markup written here is the markup it hydrates.
    /// </summary>
    private HtmlElement LowerFocus(Focus focus)
    {
        var host = FocusHost(focus.Child, FocusMark);
        var child = Lower(focus.Child, horizontalAxis: null, LoweringPath.Child);
        if (child is not null) host.Children.Add(child);
        var mayTakeFocus = focus.CanRequestFocus ?? focus.FocusNode?.CanRequestFocus ?? true;
        if ((child is null || !Focusables.Holds(child.Render())) && mayTakeFocus) host.TabIndex = 0;
        return host;
    }

    /// <summary>A <see cref="FocusScope"/>: its host, which is never a stop (the stops under it stand under its scope).</summary>
    private HtmlElement LowerFocusScope(FocusScope scope)
    {
        var host = FocusHost(scope.Child, FocusScopeMark);
        if (Lower(scope.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            host.Children.Add(child);
        return host;
    }

    /// <summary>The same layout-transparent div every wrapper of a subtree lowers to, carrying the child's width
    /// contract, marked for the driver.</summary>
    private RealizedElement FocusHost(VisualNode child, string mark)
    {
        var fills = Fills(child);
        var cap = CapsAt(child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                Height = fills.Height ? "100%" : null,
            },
            RawAttributes = new Dictionary<string, string> { ["data-eq-focus"] = mark },
        };
        element.CustomEvents["eq-focus"] = ClientDispatches;
        return element;
    }
}
