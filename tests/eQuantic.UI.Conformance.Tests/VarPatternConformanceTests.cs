using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A <c>var (a, b)</c> pattern takes the value apart as <c>(var a, var b)</c> does and never matches a null, both sides
/// executed. The twin read the pattern as one that matches anything and binds nothing, so the names were undefined and a call
/// of one threw (#2918).
/// </summary>
public class VarPatternConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        public record P(int X, string Y);
        public record Q(P A, P? B);
        public class Spot
        {
            public static int Calls;
            public int X = 1, Y = 2;
            public void Deconstruct(out int a, out int b) { Calls++; a = X * 10; b = Y * 10; }
        }
        public class Far { public int N = 4; }
        public static class Apart { public static void Deconstruct(this Far far, out int a, out int b) { a = far.N; b = far.N + 1; } }
        public struct Cell { public int V; }
        public class Holder
        {
            public (Cell A, int B) T = (new Cell { V = 1 }, 2);
            public (int A, (int B, int C) D)? At = (1, (2, 3));
            public List<P> All = new() { new(4, "x") };
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AVarPatternOfSeveralNames_BindsEachPart(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a tuple that holds a function", "(Func<int, int> F, int N) t = (n => n + 4, 2); return t is var (f, k) ? f(k) : 0;"),
            ("a tuple nested in one", "var t = (1, (2, 3)); return t is var (a, (b, c)) ? a + b * 10 + c * 100 : 0;"),
            ("a discard among the names", "var t = (1, 2, 3); return t is var (_, b, _) ? b : 0;"),
            ("a tuple that may be null", "(int, int)? some = (4, 5); (int, int)? none = null; return $\"{(some is var (a, b) ? a * b : 0)} {none is var (_, _)}\";"),
            ("a record", "return new P(1, \"x\") is var (a, b) ? a + b : \"no\";"),
            ("a record that is null", "P? none = null; return none is var (_, _);"),
            ("a record nested in one", "return new Q(new P(1, \"x\"), new P(2, \"y\")) is var ((a, _), (b, c)) ? a + b + c : \"no\";"),
            ("a null nested in one", "return new Q(new P(1, \"x\"), null) is var (_, (b, c)) ? b + c : \"no\";"),
            ("a null a name takes", "return new Q(new P(1, \"x\"), null) is var (_, b) ? b is null : false;"),
            ("a Deconstruct of the type's own, called once", "Spot.Calls = 0; var r = new Spot() is var (a, b) ? a + b : 0; return r * 10 + Spot.Calls;"),
            ("a Deconstruct of an extension", "return new Far() is var (a, b) ? a * 10 + b : 0;"),
            ("an object that holds a tuple", "object o = (1, 2); return o is var (a, b) ? $\"{a}-{b}\" : \"no\";"),
            ("a value the names are then written in", "var h = new Holder(); var r = 0; if (h.T is var (a, b)) { a.V = 7; b = 9; r = a.V + b; } return r * 100 + h.T.A.V * 10 + h.T.B;"),
            ("a member a pattern reads", "var h = new Holder(); return h is { At: var (a, (b, c)) } ? a + b + c : 0;"),
            ("a list's item", "var h = new Holder(); return h.All is [var (a, b)] ? a + b : \"no\";"),
            ("a negated one", "var h = new Holder(); return h.At is not var (_, _);"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASwitchOverAVarPatternOfSeveralNames_TakesTheArmItMatches(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("an expression with a guard", "string Of(P? p) => p switch { var (a, b) when a > 3 => b + a, var (_, b) => b, null => \"null\" }; return Of(new P(4, \"x\")) + Of(new P(1, \"y\")) + Of(null);"),
            ("a statement with a guard", "string Of(P? p) { switch (p) { case var (a, b) when a > 3: return b + a; case var (_, b): return b; default: return \"null\"; } } return Of(new P(4, \"x\")) + Of(new P(1, \"y\")) + Of(null);"),
            ("over a tuple", "int Of(int a, int b) => (a, b) switch { (0, _) => -1, var (x, y) => x * 10 + y }; return Of(0, 1) + Of(2, 3);"));
}
