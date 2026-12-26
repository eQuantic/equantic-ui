using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// An operator a type declares is a static of its twin, or the build says it is not (#2898). A shift, <c>&amp;</c>, <c>|</c>,
/// <c>^</c>, <c>true</c> and <c>false</c> had no name in the one table of them, so no twin carried them, and the place that
/// applied one was written with JavaScript's own operator over two objects.
/// </summary>
public class EveryOperatorHasAStaticTests
{
    /// <summary>Every operator the compiler's own C# lets a type declare, so one a later C# brings fails here.</summary>
    private static readonly (string Token, bool Unary)[] Declarable =
    [
        .. Enum.GetValues<SyntaxKind>().Distinct().Where(SyntaxFacts.IsOverloadableUnaryOperator).Select(kind => (SyntaxFacts.GetText(kind), true)),
        .. Enum.GetValues<SyntaxKind>().Distinct().Where(SyntaxFacts.IsOverloadableBinaryOperator).Select(kind => (SyntaxFacts.GetText(kind), false)),
    ];

    /// <summary>Each of them as a row.</summary>
    public static TheoryData<string, bool> Operators()
    {
        var operators = new TheoryData<string, bool>();
        foreach (var (token, unary) in Declarable) operators.Add(token, unary);
        return operators;
    }

    [Theory, MemberData(nameof(Operators))]
    public void AnOperatorOfAType_IsAStaticOfItsTwin(string token, bool unary) =>
        Statics(token, unary).Should().ContainSingle($"a type can declare `operator {token}`");

    [Fact]
    public void NoTwoOperators_ShareAName() =>
        Declarable.SelectMany(row => Statics(row.Token, row.Unary))
            .Should().OnlyHaveUniqueItems().And.HaveCountGreaterThan(20);

    /// <summary>The operators' statics in the twin of a type that declares this one alone.</summary>
    private static IEnumerable<string> Statics(string token, bool unary)
    {
        // What C# asks of the declaration's shape: a step answers its type, a truth a bool, and a shift counts by an int.
        var answers = token is "true" or "false" ? "bool" : "Vec";
        var second = unary ? "" : token is "<<" or ">>" or ">>>" ? ", int b" : ", Vec b";
        var twin = new ComponentCompiler().CompileSource($$"""
            public sealed class Vec
            {
                public int X;
                public static {{answers}} operator {{token}}(Vec a{{second}}) => {{(answers == "bool" ? "a.X > 0" : "a")}};
            }
            """, "Vec.cs").Single(module => module.ComponentName == "Vec").TypeScript;
        return Regex.Matches(twin, @"static (op\w+)\(").Select(match => match.Groups[1].Value);
    }

    [Theory]
    [InlineData("+=")]
    [InlineData("<<=")]
    public void AnOperatorThatWritesTheValueInPlace_IsRefusedWhereItIsApplied(string token)
    {
        var result = new ComponentCompiler().CompileSource($$"""
            using eQuantic.UI.Primitives;

            public class Counter { public int N; public void operator {{token}}(int n) => N += n; }

            [Page("/counter")]
            public sealed class CounterPage : StatefulComponent
            {
                private Counter _counter = new();
                private void Step() => _counter {{token}} 2;
                public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
            }
            """, "CounterPage.cs").Single(module => module.ComponentName == "CounterPage");

        result.Errors.Should().Contain(error => error.Code == "EQ1004" && error.Message.Contains("user-defined operator"));
        result.TypeScript.Should().NotContain($" {token} 2");
    }
}
