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
        if ((child is null || !TakesFocus(child.Render())) && mayTakeFocus) host.TabIndex = 0;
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

    /// <summary>
    /// Whether a lowered subtree holds an element the keyboard reaches by Tab of its own: the HTML standard's focusable
    /// areas the SDK can write, read from the element and its attributes, which is what the browser decides by. The
    /// TypeScript twin (<c>takesFocus</c>) reads the same node shape by the same rule.
    /// </summary>
    private static bool TakesFocus(HtmlNode node)
    {
        if (TakesFocusItself(node)) return true;
        foreach (var child in node.Children)
            if (TakesFocus(child)) return true;
        return false;
    }

    private static bool TakesFocusItself(HtmlNode node)
    {
        string? Attribute(string name) => node.Attributes.TryGetValue(name, out var value) ? value : null;
        bool Has(string name) => node.Attributes.TryGetValue(name, out var value) && value is not null;

        if (Attribute("tabindex") is { } tabIndex)
            return HtmlInteger(tabIndex) is not { } index || index >= 0;
        if (Attribute("contenteditable") is { } editable && editable != "false") return true;
        return node.Tag switch
        {
            "a" or "area" => Has("href"),
            "button" or "select" or "textarea" => !Has("disabled"),
            "input" => !Has("disabled") && Attribute("type") != "hidden",
            "iframe" or "summary" => true,
            "audio" or "video" => Has("controls"),
            _ => false,
        };
    }

    /// <summary>
    /// The integer an attribute's value holds, read by the HTML standard's rules for parsing integers, as the browser
    /// reads a <c>tabindex</c> and the TypeScript twin's <c>parseInt</c> does: leading whitespace skipped, an optional
    /// sign, the digits, and whatever follows them ignored (<c>"-1x"</c> is -1). Null when no digit begins it.
    /// </summary>
    internal static long? HtmlInteger(string value)
    {
        var at = 0;
        while (at < value.Length && value[at] is ' ' or '\t' or '\n' or '\f' or '\r') at++;
        var negative = false;
        if (at < value.Length && value[at] is '-' or '+')
        {
            negative = value[at] == '-';
            at++;
        }
        if (at >= value.Length || !char.IsAsciiDigit(value[at])) return null;
        long result = 0;
        for (; at < value.Length && char.IsAsciiDigit(value[at]); at++)
            result = Math.Min(result * 10 + (value[at] - '0'), int.MaxValue + 1L);
        return negative ? -result : result;
    }
}
