using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An <c>HtmlNode</c> is the plain object the reconciler reads: the runtime declares its shape and exports nothing of the
/// name, so however a page writes one, no module may hold the name as a value (#2552). The construction that names the
/// type was written so, and the others were not: one built by its target's type, one a record of the app's holds, and
/// <c>HtmlNode.Text</c> handed over as a delegate each wrote <c>HtmlNode</c>, and the module that imported it did not load.
/// </summary>
public class ANodeIsItsObjectConformanceTests
{
    private const string Source = """
        using System;
        using System.Linq;
        using eQuantic.UI.Web;
        public record Held(HtmlNode Node, string Name);
        public static class Nodes
        {
            public static HtmlNode Item(string text) => new() { Tag = "li", TextContent = text };
            public static HtmlNode? None() => default;
        }
        """;

    [SkippableTheory]
    [InlineData("HtmlNode node = new() { Tag = \"b\", TextContent = \"x\" }; return node.Tag + \"|\" + node.TextContent;")]
    [InlineData("var node = Nodes.Item(\"a\"); node.Key = \"k\"; return node.Tag + \"|\" + node.TextContent + \"|\" + node.Key + \"|\" + (Nodes.None() == null);")]
    [InlineData("return string.Join(\",\", new[] { \"a\", \"b\" }.Select(HtmlNode.Text).Select(node => node.Tag + node.TextContent));")]
    [InlineData("Func<string, HtmlNode> text = HtmlNode.Text; return text(\"x\").TextContent!;")]
    [InlineData("var held = new Held(HtmlNode.Text(\"a\"), \"n\"); return held.Node.TextContent + held.Name + (held with { Name = \"m\" }).Name;")]
    public void HoweverAPageWritesOne_ItIsTheObject(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
}
