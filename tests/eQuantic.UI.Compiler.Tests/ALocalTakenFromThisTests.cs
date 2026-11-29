using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A local C# infers from <c>this</c> is the class. Its twin said no type, so TypeScript typed it as the polymorphic
/// <c>this</c> and the runtime's <c>tsc</c> refused another instance assigned to it, a sibling or the next of a walk
/// (TS2322, #1995), as it had refused a declared one (#1483). It is said as the class, and as one that may be null
/// only where a value assigned to it later may be: a closure reading a local that only ever holds instances, where
/// TypeScript narrows nothing, reads an instance. The shape the runtime's <c>tsc</c> reads is <c>EmittedSelfWalk</c>.
/// </summary>
public sealed class ALocalTakenFromThisTests
{
    private static string Compile(string members) =>
        new ComponentCompiler().CompileSource($$"""
            #nullable enable
            using System;
            public sealed class Node
            {
                public Node? Next { get; set; }
                public int Weight { get; set; }
                {{members}}
            }
            """).Single(result => result.ComponentName == "Node").TypeScript;

    [Theory]
    // Walked to null: the next may be one.
    [InlineData("public int Count() { var n = this; var c = 0; while (n != null) { c++; n = n.Next; } return c; }",
        "let n: Node | null = this;")]
    // Handed a sibling, which is an instance.
    [InlineData("public Node Heaviest(Node other) { var best = this; if (other.Weight > best.Weight) best = other; return best; }",
        "let best: Node = this;")]
    // Read from a closure, never reassigned.
    [InlineData("public Func<int> Weigh() { var self = this; return () => self.Weight; }", "let self: Node = this;")]
    // Handed out by reference, which may bring a null back.
    [InlineData("static bool Find(out Node? found) { found = null; return false; } public bool Again() { var n = this; return Find(out n); }",
        "let n: Node | null = this;")]
    // Handed the next of a walk by a deconstruction.
    [InlineData("public int Steps() { var n = this; var d = 0; while (n != null) (n, d) = (n.Next, d + 1); return d; }",
        "let n: Node | null = this;")]
    // Nested, or named twice, where the second place takes the null.
    [InlineData("public int Nested() { var n = this; var d = 0; ((n, d), var e) = ((n.Next, d + 1), 0); return d + e; }",
        "let n: Node | null = this;")]
    [InlineData("public int Twice() { var n = this; (n, n) = (this, n.Next); return n == null ? 0 : 1; }",
        "let n: Node | null = this;")]
    // Handed a null outright.
    [InlineData("public int Once() { var n = this; n = null; return n == null ? 0 : 1; }", "let n: Node | null = this;")]
    public void ALocalTakenFromThis_IsTheClass(string members, string declaration) =>
        Compile(members).Should().Contain(declaration);

    /// <summary>A struct's <c>this</c> is a value, which no null reaches, whatever it is handed later.</summary>
    [Fact]
    public void AStructsThis_TakesNoNull() =>
        new ComponentCompiler().CompileSource("""
            #nullable enable
            public struct Point
            {
                public int X;
                static void Shift(ref Point p) => p.X++;
                public int Moved() { var copy = this; Shift(ref copy); return copy.X; }
            }
            """).Single(result => result.ComponentName == "Point").TypeScript
            .Should().Contain("let copy: Point = this").And.NotContain("Point | null");
}
