using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A static class that holds no state crosses as functions (#2196): one module per method, each exporting
/// <c>Class$method</c>, and one per constant. A call imports the function it calls, so a page that calls one
/// factory of the declarative surface reaches that factory alone. A class with a static field, a property, an
/// event or a static constructor keeps one class, the scope its statics share.
/// </summary>
public class StaticFunctionsTests
{
    private const string Prices = """
        namespace Demo;

        public static class Prices
        {
            public const decimal Rate = 1.23m;
            public static decimal Net(decimal gross) => gross / Rate;
            public static decimal Gross(decimal net) => net * Rate;
        }
        """;

    private const string Counter = """
        namespace Demo;

        public static class Counter
        {
            private static int _count;
            public static int Next() => ++_count;
        }
        """;

    private static CompilationResult Module(IEnumerable<CompilationResult> results, string name) =>
        results.Single(result => result.ComponentName == name);

    private static IReadOnlyList<string> Imports(string typeScript) =>
        Regex.Matches(typeScript, """^import\b[^;]*?\bfrom\s*"([^"]+)";""", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value).ToList();

    [Fact]
    public void AClassThatHoldsNoState_CrossesAsOneFunctionPerMethod()
    {
        var results = ProjectProbe.Compile(Prices);

        results.Select(result => result.ComponentName).Should().BeEquivalentTo(["Prices$gross", "Prices$net", "Prices$rate"],
            "a module for each method and each constant, and none for the class");
        Module(results, "Prices$net").TypeScript.Should().Contain("export function Prices$net(gross: Decimal)")
            .And.Contain("Prices$rate",
                "the constant its body reads is the module's own, imported and not read off a class");
        Module(results, "Prices$net").TypeScript.Should().NotContain("class Prices");
        Imports(Module(results, "Prices$net").TypeScript).Should().Contain("./Prices$rate");
        Module(results, "Prices$gross").TypeScript.Should().NotContain("Prices$net",
            "a module imports what its own member names, and no other member of the class");
    }

    [Fact]
    public void AClassWithAStaticField_KeepsItsClass()
    {
        var results = ProjectProbe.Compile(Counter);

        results.Select(result => result.ComponentName).Should().BeEquivalentTo(["Counter"]);
        Module(results, "Counter").TypeScript.Should().Contain("export class Counter").And.Contain("static next()");
    }

    [Theory]
    [InlineData("public static int Total { get; set; }")]
    [InlineData("public static int Items => 3;")]
    [InlineData("public static readonly int Limit = 3;")]
    [InlineData("static Reads() { }")]
    [InlineData("public static event Action? Changed;")]
    public void AClassWithAnyOtherStaticMember_KeepsItsClass(string member)
    {
        var results = ProjectProbe.Compile($$"""
            using System;

            namespace Demo;

            public static class Reads
            {
                {{member}}
                public static int Twice(int value) => value * 2;
            }
            """);

        results.Select(result => result.ComponentName).Should().BeEquivalentTo(["Reads"]);
    }

    [Fact]
    public void AConstant_CrossesAsAModuleConstant()
    {
        var results = ProjectProbe.Compile(Prices);

        Module(results, "Prices$rate").TypeScript.Should().Contain("export const Prices$rate: Decimal = ");
    }

    [Fact]
    public void ACallSite_ThroughUsingStatic_CallsTheFunction()
    {
        var results = ProjectProbe.Compile($$"""
            using static Demo.Prices;
            using eQuantic.UI.Primitives;

            namespace Demo
            {
                {{Prices.Replace("namespace Demo;", "")}}
            }

            namespace App
            {
                public sealed class Tag : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text("" + Net(12.3m) + Demo.Prices.Gross(10m), TypeRole.BodyM);
                }
            }
            """);

        var tag = Module(results, "Tag").TypeScript;
        tag.Should().Contain("Prices$net(").And.Contain("Prices$gross(").And.NotContain("Prices.net(");
        Imports(tag).Should().Contain("./Prices$net").And.Contain("./Prices$gross").And.NotContain("./Prices");
    }

    [Fact]
    public void AnExtensionMethod_OfAClassThatCrossesAsFunctions_TakesItsReceiverFirst()
    {
        var results = ProjectProbe.Compile("""
            using eQuantic.UI.Primitives;

            namespace Demo
            {
                public static class Words
                {
                    public static string Twice(this string text) => text + text;
                }

                public sealed class Tag : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text("ab".Twice(), TypeRole.BodyM);
                }
            }
            """);

        Module(results, "Tag").TypeScript.Should().Contain("Words$twice('ab')").And.NotContain("Words.twice");
        Imports(Module(results, "Tag").TypeScript).Should().Contain("./Words$twice");
        Module(results, "Words$twice").TypeScript.Should().Contain("export function Words$twice(text: string)");
    }

    [Fact]
    public void AMethodGroup_IsTheFunction_AndNameofIsItsText()
    {
        var results = ProjectProbe.Compile("""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using eQuantic.UI.Primitives;

            namespace Demo
            {
                public static class Words
                {
                    public static string Shout(string text) => text + "!";
                }

                public sealed class Tag : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context)
                    {
                        var shouted = new List<string> { "a", "b" }.Select(Words.Shout).ToList();
                        Func<string, string> same = Words.Shout;
                        return new Text(string.Join(",", shouted) + same("c") + nameof(Words.Shout), TypeRole.BodyM);
                    }
                }
            }
            """);

        var tag = Module(results, "Tag").TypeScript;
        tag.Should().Contain("Words$shout").And.NotContain("Words.shout").And.NotContain("delegates.bound");
        tag.Should().Contain("'Shout'", "nameof is the text of the name, which names no function");
        Imports(tag).Should().Contain("./Words$shout");
    }
}
