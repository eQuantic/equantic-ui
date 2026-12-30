using eQuantic.UI.Web;

namespace HydrationSite.Pages;

/// <summary>
/// The browser's own controls, written as DOM: each has a type whose value the browser writes when the markup has none
/// that it takes, and none of that is a person's doing (#2874). A page written as DOM is one the server draws when
/// <c>Program.cs</c> maps it. <c>tests/e2e/tests/fields-before-live.spec.ts</c> opens it at <c>/extras</c>.
/// </summary>
public sealed class ExtrasPage : HtmlElement
{
    public override HtmlNode Render()
    {
        return Element("form", [],
            Input("wrap", "checkbox", []),
            Input("news", "checkbox", new() { ["checked"] = "" }),
            Input("ribbon", "range", new() { ["min"] = "0", ["max"] = "10" }),
            Input("candles", "range", new() { ["min"] = "0", ["max"] = "10" }),
            Input("ink", "color", []),
            Input("guests", "number", new() { ["value"] = "some" }),
            Input("photo", "file", []),
            Choice("country"),
            Choice("language"));
    }

    private static HtmlNode Input(string id, string type, Dictionary<string, string> more)
    {
        var attributes = new Dictionary<string, string?> { ["id"] = id, ["aria-label"] = id, ["type"] = type };
        foreach (var name in more.Keys) attributes[name] = more[name];
        return new HtmlNode { Tag = "input", Attributes = attributes };
    }

    private static HtmlNode Choice(string id) =>
        Element("select", new() { ["id"] = id, ["aria-label"] = id },
            Option("first"), Option("second"), Option("third"));

    private static HtmlNode Option(string words) =>
        new() { Tag = "option", Children = [new HtmlNode { Tag = "#text", TextContent = words }] };

    private static HtmlNode Element(string tag, Dictionary<string, string?> attributes, params HtmlNode[] children) =>
        new() { Tag = tag, Attributes = attributes, Children = [.. children] };
}
