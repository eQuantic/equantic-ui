using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type test of one of the web's own types, and of a type the browser has nothing of, answers what .NET answers wherever
/// it can (#2552). An enum of the web is boxed as an app's is, a class the runtime exports is asked of its class, and a
/// value held as the type already is asked for null alone. Asked by where the type is declared, each was refused as a
/// package's, and the classes were true for any value.
/// </summary>
public class AWebTypeIsAskedConformanceTests
{
    private const string Source = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Server;
        using eQuantic.UI.Web;
        using eQuantic.UI.Web.Styling;
        public static class Ask
        {
            public static readonly object?[] Values = [Display.Grid, Position.Fixed, "s", null, 5];
            public static string Each(Func<object?, string> ask) => string.Join(",", Values.Select(ask));
            public static string Kind(object? value) => value switch { Display d => "d" + d, Position p => "p" + p, string s => s, _ => "n" };
            public static string Unwrapped(Display? value) => value is Display d ? d.ToString() : "none";
            public static string Switched(Position? value) => value switch { Position p => p.ToString(), null => "none" };
            public static string Upload(StoredUpload? value)
            {
                switch (value) { case StoredUpload stored: return stored.ToString(); default: return "none"; }
            }
            public static string Paired((StoredUpload?, int) value) => value is (StoredUpload, _) ? "one" : "none";
            public static string Classes(string[]? extra) => ClassBuilder.Create("a").When(extra is { Length: > 0 }, extra!).Build();
            public static string Handed(string[]? extra) => ClassBuilder.Create(extra!).Build() + "|" + ClassBuilderExtensions.JoinClasses(extra!);
        }
        """;

    [SkippableTheory]
    // ---- an enum held as object is in its box ----
    [InlineData("return Ask.Each(o => o is Display ? \"y\" : \"n\");")]
    [InlineData("return Ask.Each(o => o is Position p ? p.ToString() : \"n\");")]
    [InlineData("return Ask.Each(o => (o as Display?)?.ToString() ?? \"n\");")]
    [InlineData("return Ask.Each(Ask.Kind);")]
    [InlineData("return string.Join(\",\", Ask.Values.OfType<Display>().Select(d => d.ToString()));")]
    // ---- a value held as the type already is one unless it is null ----
    [InlineData("return Ask.Unwrapped(Display.Flex) + Ask.Unwrapped(null) + Ask.Switched(Position.Fixed) + Ask.Switched(null);")]
    [InlineData("var style = new HtmlStyle { Display = Display.Grid }; return style.Display is Display d ? d.ToString() : \"none\";")]
    [InlineData("return Ask.Upload(null) + Ask.Paired((null, 1));")]
    [InlineData("StoredUpload? none = null; return (none is StoredUpload) + \"|\" + (none is not StoredUpload) + \"|\" + ((none as StoredUpload) == null);")]
    [InlineData("HtmlNode? node = HtmlNode.Text(\"a\"); return node is HtmlNode held ? held.TextContent! : \"none\";")]
    // ---- a class the runtime exports is asked of its class ----
    [InlineData("object[] all = [\"x\", new HtmlStyle(), ClassBuilder.Create(\"a\"), new DynamicElement { TagName = \"a\" }]; return string.Join(\"|\", all.Select(o => (o is HtmlStyle) + \",\" + (o is ClassBuilder) + \",\" + (o is HtmlElement) + \",\" + (o is DynamicElement)));")]
    public void ATypeTest_AnswersAsDotNet(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));

    /// <summary>The array handed whole to the class builder's rest parameter is spread, with a <c>!</c> and without, and
    /// one that is null is read where C# reads it: <c>When</c> asks its condition first.</summary>
    [SkippableTheory]
    [InlineData("return Ask.Classes(null) + \"|\" + Ask.Classes([]) + \"|\" + Ask.Classes([\"q\", \"r\"]);")]
    [InlineData("return Ask.Handed([\"q\", \"r\"]);")]
    [InlineData("string[]? none = null; return ClassBuilder.Create(\"a\").When(none is not null, none).Build();")]
    public void AnArrayHandedWhole_IsReadAsDotNetReadsIt(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
}
