using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// `out` and `ref`, which JavaScript does not have.
/// <para>
/// The argument `out var caret` used to emit the bare name `caret` — never declared, never
/// assigned. A module is always strict, so the first execution is a ReferenceError, and the build
/// said nothing. Found by transpiling a document model whose `Replace` hands back where the caret
/// ended up: it "compiled", and could not perform one edit.
/// </para>
/// <para>
/// C# hands the variable itself, so the twin is handed an object that reads and writes it: every write of the body
/// reaches the caller at once, whatever else names the variable while it runs (#2653).
/// </para>
/// </summary>
public class OutParameterTests
{
    private static string Convert(string members) => TestHelper.ConvertClass(members);

    [Fact]
    public void AMethodsOutParameter_IsAReferenceItWritesThrough()
    {
        var js = Convert("""
            public string Head(string text, int at, out int rest)
            {
                rest = text.Length - at;
                return text.Substring(0, at);
            }
            """);

        js.Should().Contain("head(text: string, at: number, rest: { v: number })");
        js.Should().Contain("rest.v = text.length - at | 0;");
        js.Should().Contain("return $eq.text.substring(text, 0, at);", "the body answers what C#'s does, and nothing beside it");
    }

    /// <summary>
    /// A reference is typed in TypeScript by its variable's type, so a list assigned through it is a list of its items:
    /// untyped, an empty one read as an implicit <c>any[]</c>, which fails the runtime's type check (TS7005, #1034).
    /// </summary>
    [Fact]
    public void AReferenceInTypeScript_IsTypedByItsVariable()
    {
        var js = Convert("""
            public bool Take(out List<int> taken, out int count)
            {
                taken = [];
                count = 0;
                return true;
            }
            """);

        js.Should().Contain("take(taken: { v: number[] }, count: { v: number })");
    }

    [Fact]
    public void ACallHandsTheVariableItself()
    {
        var js = Convert("""
            public string Head(string text, int at, out int rest)
            {
                rest = text.Length - at;
                return text.Substring(0, at);
            }

            public string Use(string text)
            {
                var head = Head(text, 2, out var rest);
                return head + rest;
            }
            """);

        js.Should().Contain("let rest: any;", "the variable exists before the call assigns it");
        js.Should().Contain("this.head(text, 2, { get v() { return rest; }, set v($v) { rest = $v; } })");
    }

    /// <summary>
    /// `if (TryX(out var v))` is where half of all `out` in C# lives, and an expression is the only thing that fits
    /// inside an `if`.
    /// </summary>
    [Fact]
    public void ItWorksWhereOutIsMostUsED_InsideACondition()
    {
        var js = Convert("""
            public bool TryHead(string text, out string head)
            {
                head = text;
                return text.Length > 0;
            }

            public string Use(string text)
            {
                if (TryHead(text, out var head)) return head;
                return "";
            }
            """);

        js.Should().Contain("if (this.tryHead(text, { get v() { return head; }, set v($v) { head = $v; } })) return head;");
    }

    [Fact]
    public void ADiscardAssignsNothing()
    {
        var js = Convert("""
            public bool TryHead(string text, out string head)
            {
                head = text;
                return text.Length > 0;
            }

            public bool Use(string text) => TryHead(text, out _);
            """);

        js.Should().Contain("this.tryHead(text, { v: undefined! as any })", "a variable of its own, which nothing reads");
    }

    /// <summary>A `ref` is the same reference, which the body reads as well.</summary>
    [Fact]
    public void ARefIsReadAndWrittenInPlace()
    {
        var js = Convert("""
            public void Bump(ref int count)
            {
                count = count + 1;
            }

            public int Use()
            {
                var total = 0;
                Bump(ref total);
                return total;
            }
            """);

        js.Should().Contain("bump(count: { v: number })");
        js.Should().Contain("count.v = count.v + 1 | 0;");
        js.Should().Contain("this.bump({ get v() { return total; }, set v($v) { total = $v; } })");
    }

    /// <summary>An `in` is the same reference with nothing to write, and a value of its own where the call names no variable
    /// (#2960).</summary>
    [Fact]
    public void AnInParameter_IsAReferenceThatOnlyReads()
    {
        var js = Convert("""
            public int Read(in int count, ref readonly int by, in int step = 2) => count * by + step;

            public int Use(int total) => Read(in total, ref total) + Read(3, total);
            """);

        js.Should().Contain("read(count: { v: number }, by: { v: number }, step: { v: number } = { v: 2 })");
        js.Should().Contain("this.read({ get v() { return total; } }, { get v() { return total; } })");
        js.Should().Contain("this.read({ v: 3 }, { get v() { return total; } })");
    }

    /// <summary>A constructor's `in` is a value: the runtime calls it too, with the page's data.</summary>
    [Fact]
    public void AConstructorsInParameter_TakesTheValue()
    {
        var js = Convert("""
            public Sample(in int count) { Seen = count; }

            public int Seen { get; }

            public static int Of(int total) => new Sample(in total).Seen;
            """);

        js.Should().Contain("new Sample(total)").And.NotContain("{ v").And.NotContain("get v()");
    }

    /// <summary>A place that is no plain name is taken once, before the call, as C# takes it, and read and written
    /// through what was taken.</summary>
    [Fact]
    public void APlacesPartsAreTakenOnce()
    {
        var js = Convert("""
            private readonly int[] _all = [1, 2, 3];
            private int _at;

            public void Bump(ref int count) => count++;

            public void Use()
            {
                Bump(ref _all[_at++]);
                Bump(ref _at);
            }
            """);

        // An element's position is one its array has, which .NET asks before the call (#2857).
        js.Should().Contain("this.bump((($r0) => ({ get v() { return $r0[0][$r0[1]]; }, set v($v) { $r0[0][$r0[1]] = $v; } }))(");
        js.Should().Contain("$eq.collections.arrayIndex(");
        js.Should().Contain("this.bump((($r0) => ({ get v() { return $r0._at; }, set v($v) { $r0._at = $v; } }))(this))");
    }

    /// <summary>Every `return` in the body still means what it meant: it answers the body's own value, with nothing
    /// around it to run first.</summary>
    [Fact]
    public void EveryReturnPathStillReturns()
    {
        var js = Convert("""
            public int Find(string text, char c, out bool found)
            {
                found = false;
                for (var i = 0; i < text.Length; i++)
                {
                    if (text[i] == c) { found = true; return i; }
                }
                return -1;
            }
            """);

        js.Should().Contain("return i;").And.Contain("return -1;").And.NotContain("$r");
    }
}
