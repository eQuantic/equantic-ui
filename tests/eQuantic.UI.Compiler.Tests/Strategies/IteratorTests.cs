using System.Linq;
using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// Iterator methods. A C# iterator is LAZY; the emitted one MATERIALISES into an array, because
/// every sequence in the emitted world is an array and a JS generator would read as undefined the
/// moment a LINQ operator touched it. The trade is invisible for the sequences UI code builds — and
/// impossible for one that never ends, which is what EQ2005 is for.
/// </summary>
public class IteratorTests
{
    private const string Header =
        "using System; using System.Collections.Generic; using System.Linq; " +
        "using eQuantic.UI.Primitives; using eQuantic.UI.Components; namespace App; ";

    private static CompilationResult Compile(string members) =>
        new ComponentCompiler().CompileSource(
            Header + "public class C : StatelessComponent { " + members +
            " public override IComponent Build(RenderContext c) => new Text(\"x\"); }")
            .Single(r => r.ComponentName == "C");

    private static string Ts(string members) => Compile(members).TypeScript;

    [Fact]
    public void AYieldingMethod_FillsABufferAndReturnsIt()
    {
        var ts = Ts("private IEnumerable<int> Evens(int n) { " +
                    "  for (var i = 0; i < n; i++) { if (i % 2 == 0) yield return i; } }");

        ts.Should().Contain("const $seq$ = []")
          .And.Contain("$seq$.push(i)")
          .And.Contain("return $seq$")
          .And.NotContain("yield ", "a generator would read as undefined the moment LINQ touched it");
    }

    [Fact]
    public void YieldBreak_ReturnsWhatWasCollectedSoFar()
    {
        var ts = Ts("private IEnumerable<string> Upto(List<string> src) { " +
                    "  foreach (var s in src) { if (s == \"stop\") yield break; yield return s; } }");

        ts.Should().Contain("if (s === 'stop') return $seq$;");
    }

    [Fact]
    public void ALambdaInsideAnIterator_KeepsItsOwnReturn()
    {
        // The buffer belongs to the METHOD. A lambda's `return` is the lambda's, and must not be
        // rewritten into the iterator's `return $seq$`.
        var ts = Ts("private IEnumerable<int> Ones() { " +
                    "  var make = () => { var acc = new List<int>(); acc.Add(1); return acc; }; " +
                    "  foreach (var x in make()) yield return x; }");

        ts.Should().Contain("return acc;").And.Contain("$seq$.push(x)");
    }

    [Fact]
    public void AMethodThatOnlyYieldsInsideALambda_IsNotAnIterator()
    {
        // The yield belongs to the local function; the method around it returns an ordinary value.
        var ts = Ts("private List<int> Wrap() { " +
                    "  IEnumerable<int> inner() { yield return 1; } " +
                    "  return inner().ToList(); }");

        // Local functions are written first, so a buffer of the method's own would stand before the inner one's.
        ts.Split("const $seq$ = []").Should().HaveCount(2, "the local function fills a buffer, and the method itself yields nothing");
    }

    // ---- EQ2005: the one shape materialisation cannot serve --------------------------------------

    private static bool Endless(string members) =>
        Compile(members).Errors.Any(e => e.Code == "EQ2005");

    [Fact]
    public void AnIteratorThatNeverEnds_IsAnError()
    {
        // Perfectly ordinary C#: the caller stops taking. Eagerly materialised it is a frozen tab,
        // and a frozen tab says nothing about why.
        Endless("private IEnumerable<int> Naturals() { var i = 0; while (true) { yield return i++; } }")
            .Should().BeTrue();
    }

    [Theory]
    [InlineData("for (;;) { yield return 1; }")]
    [InlineData("do { yield return 1; } while (true);")]
    [InlineData("while (true) yield return 1;")]                       // no block around the yield
    [InlineData("while (true) { for (var i = 0; i < 3; i++) { break; } yield return 1; }")]
    [InlineData("while (true) { switch (1) { case 1: break; } yield return 1; }")]
    // A break of a loop that deconstructs, a jump inside the loop, one that cannot run, and a condition that is a constant.
    [InlineData("while (true) { foreach (var (a, b) in new[] { (1, 2) }) { if (a == 1) break; } yield return 1; }")]
    [InlineData("var n = 1; while (true) { switch (n) { case 1: goto case 2; case 2: yield return n; break; } }")]
    [InlineData("while (true) { yield return 1; if (false) break; }")]
    [InlineData("while (true) { try { throw new Exception(\"kept\"); } catch (Exception) { } yield return 1; }")]
    [InlineData("const bool always = true; while (always) yield return 1;")]
    [InlineData("for (var i = 0; 1 == 1; i++) yield return i;")]
    [InlineData("outer: while (true) { while (true) { yield return 1; continue outer; } }")]
    // What a `for` starts from runs once, and the arm that closes a `switch` says that no value is left.
    [InlineData("int? first = 1; for (var n = first ?? throw new Exception(\"none\"); ; n *= 2) yield return n;")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2) switch { 0 => 1, 1 => 2, _ => throw new Exception(\"none\") };")]
    // An exit and a throw a constant keeps from running.
    [InlineData("while (true) { yield return 1; if (false) yield break; }")]
    [InlineData("const int most = 0; var i = 0; while (true) { if (most > 0 && i == most) yield break; yield return i++; }")]
    [InlineData("while (true) { try { if (1 > 2) throw new Exception(\"never\"); } finally { } yield return 1; }")]
    [InlineData("const bool any = true; var i = 0; while (true) yield return any ? i++ : throw new Exception(\"never\");")]
    [InlineData("var i = 0; while (true) yield return (\"a\" ?? throw new Exception(\"never\")).Length + i++;")]
    // A catch that is sure to take it, by a base of its type or by no type at all.
    [InlineData("while (true) { try { throw new InvalidOperationException(\"kept\"); } catch (SystemException) { } yield return 1; }")]
    [InlineData("while (true) { try { throw new InvalidOperationException(\"kept\"); } catch { } yield return 1; }")]
    [InlineData("while (true) { try { try { throw new FormatException(); } catch (FormatException) { throw; } } catch (SystemException) { } yield return 1; }")]
    // Each way to write the arm that takes every value, and none at all.
    [InlineData("var i = 0; while (true) yield return (i++ % 2) switch { 0 => 1, 1 => 2, var k => throw new Exception(k.ToString()) };")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2) switch { 0 => 1, 1 => 2, { } k => throw new Exception(k.ToString()) };")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2) switch { 0 => 1, 1 => 2, (_) => throw new Exception(\"none\") };")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2) switch { 0 => 1, 1 => 2 };")]
    // A throw of a function the loop only makes, a query's and a lambda's.
    [InlineData("var xs = new string[] { \"a\", null }; while (true) { var q = from x in xs select x ?? throw new Exception(\"later\"); yield return 1; }")]
    [InlineData("while (true) { Func<int> f = () => throw new Exception(\"later\"); yield return 1; }")]
    // A lambda in code that never runs, before an exit there.
    [InlineData("const bool trace = false; var names = new List<int>(); while (true) { if (trace) { names.ForEach(n => { }); yield break; } yield return 1; }")]
    // Constants asked of a pattern, of a `case` and of each operand of a condition.
    [InlineData("const int mode = 1; var i = 0; while (true) yield return mode is 1 ? i++ : throw new Exception(\"never\");")]
    [InlineData("const int mode = 1; var i = 0; while (true) yield return mode is not (1 or 2) ? throw new Exception(\"never\") : i++;")]
    [InlineData("const int mode = 1; var i = 0; while (true) yield return mode switch { 1 => i++, 2 => throw new Exception(\"never\"), _ => 0 };")]
    [InlineData("const int mode = 1; while (true) { switch (mode) { case 2: yield break; } yield return 1; }")]
    [InlineData("const bool trace = false; var i = 0; while (true) { if (i > 2 && trace && i < 9) yield break; yield return i++; }")]
    [InlineData("const bool keep = true; var i = 0; while (true) { if (!(keep || i > 2)) yield break; yield return i++; }")]
    // A loop that yields nothing, after a yield or inside another, whose own way out is never reached.
    [InlineData("yield return 1; while (true) { }")]
    [InlineData("var i = 0; while (true) { if (i > 2) yield break; yield return i; while (true) i++; }")]
    // One a `goto` makes.
    [InlineData("again: yield return 1; goto again;")]
    // Constants asked of a relational pattern, and the arms that take every value by their type or part by part.
    [InlineData("const int most = 0; var i = 0; while (true) yield return most is > 0 ? throw new Exception(\"never\") : i++;")]
    [InlineData("const int most = 0; var i = 0; while (true) { if (most is > 0 and < 9 && i == most) yield break; yield return i++; }")]
    [InlineData("const int most = 0; var i = 0; while (true) { switch (most) { case > 0: yield break; } yield return i++; }")]
    [InlineData("const double most = double.NaN; var i = 0; while (true) { switch (most) { case > 0: case <= 0: yield break; } yield return i++; }")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2) switch { 0 => 1, 1 => 2, int k => throw new Exception(k.ToString()) };")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2, 0) switch { (0, 0) => 1, (1, 0) => 2, (_, _) => throw new Exception(\"none\") };")]
    [InlineData("var i = 0; while (true) yield return (i++ % 2, 0) switch { (0, 0) => 1, (1, 0) => 2, var (a, b) => throw new Exception(\"none\") };")]
    [InlineData("var i = 0; while (i is int n) yield return i++;")]
    [InlineData("var i = 0; while (i is int) yield return i++;")]
    // A `try` around the loop that hangs, with nothing in it to throw, inside another loop that has a way out.
    [InlineData("var i = 0; while (true) { try { while (true) i++; } catch (Exception) { } if (i > 2) yield break; yield return i; }")]
    [InlineData("var i = 0; try { while (true) i++; } catch (Exception) { } yield return i;")]
    // What a `finally` throws, taken inside the loop, whatever left the `try`.
    [InlineData("var n = 0; while (true) { try { try { n++; } finally { if (n > 2) throw new InvalidOperationException(\"kept\"); } } catch (InvalidOperationException) { } yield return n; }")]
    [InlineData("var n = 0; while (true) { try { try { n++; } finally { throw new InvalidOperationException(\"kept\"); } } catch (InvalidOperationException) { } yield return n; }")]
    // A throw in a filter, which C# reads as a filter that says no.
    [InlineData("var i = 0; while (true) { try { i++; } catch (Exception) when (i > 2 ? throw new Exception(\"unseen\") : false) { } yield return i; }")]
    public void EveryEndlessShape_IsCaught(string loop)
    {
        // An inner loop's break and a switch's matter most: those breaks belong to the inner loop and to the switch. Neither
        // is a way out of the endless one, and reading them as one would let a hang through.
        Endless($"private IEnumerable<int> Go() {{ {loop} }}").Should().BeTrue();
    }

    [Theory]
    [InlineData("while (true) { yield return 1; yield break; }")]
    [InlineData("while (true) { yield return 1; break; }")]
    [InlineData("while (true) { yield return 1; return; }")]
    [InlineData("while (true) { yield return 1; throw new Exception(\"done\"); }")]
    [InlineData("var n = 0; while (n < 10) { yield return n++; }")]
    [InlineData("foreach (var x in new[] { 1, 2 }) yield return x;")]
    [InlineData("while (true) { switch (1) { case 1: yield break; } yield return 1; }")]
    [InlineData("while (true) { switch (1) { case 1: return; } yield return 1; }")]
    // A break out of the loop from one inside it, by its label, and an expression that throws.
    [InlineData("outer: while (true) { for (var i = 0; ; i++) { if (i == 2) break outer; yield return i; } }")]
    [InlineData("var i = 0; var xs = new string[] { \"a\", null }; while (true) { yield return (xs[i++] ?? throw new Exception(\"done\")).Length; }")]
    [InlineData("var n = 0; while (true) { try { if (n > 2) throw new Exception(\"done\"); } finally { } yield return n++; }")]
    [InlineData("var n = 0; while (true) { if (n > 2) goto done; yield return n++; } done: yield return 9;")]
    // A catch that may not take it, of another type or with a filter, one that throws again, and one that leaves.
    [InlineData("var n = 0; while (true) { try { if (n > 2) throw new InvalidOperationException(\"done\"); } catch (FormatException) { } yield return n++; }")]
    [InlineData("var n = 0; while (true) { try { if (n > 2) throw new Exception(\"done\"); } catch (Exception e) when (e.Message == \"kept\") { } yield return n++; }")]
    [InlineData("var n = 0; while (true) { try { if (n > 2) throw new Exception(\"done\"); } catch (Exception) { throw; } yield return n++; }")]
    [InlineData("var n = 0; while (true) { try { if (n > 2) throw new Exception(\"done\"); } catch (Exception) { yield break; } yield return n++; }")]
    // A catch around the whole loop takes it out of the loop.
    [InlineData("var n = 0; try { while (true) { if (n > 2) throw new Exception(\"done\"); n++; } } catch (Exception) { } yield return n;")]
    // What a `for` steps by, what a query reads first, and an arm with a condition.
    [InlineData("var i = 0; var xs = new string[] { \"b\", null }; for (var s = \"a\"; ; s = xs[i++] ?? throw new Exception(\"done\")) yield return s.Length;")]
    [InlineData("var i = 0; var xs = new int[][] { new[] { 1 }, null }; while (true) yield return (from x in xs[i++] ?? throw new Exception(\"done\") select x).Sum();")]
    [InlineData("var i = 0; while (true) yield return i++ switch { 0 => 1, var k when k > 2 => throw new Exception(\"done\"), _ => 2 };")]
    [InlineData("var i = 0; while (true) yield return i++ switch { 0 => 1, > 2 => throw new Exception(\"done\"), _ => 2 };")]
    // A loop that never runs.
    [InlineData("yield return 1; if (false) while (true) yield return 2;")]
    [InlineData("yield return 1; yield break; while (true) yield return 2;")]
    // A throw whose value a `switch` chooses, as a statement, after a loop and as an arm behind a condition.
    [InlineData("var n = 0; while (true) { if (n > 2) throw n switch { 3 => new ArgumentException(\"three\"), _ => new InvalidOperationException(\"more\") }; yield return n++; }")]
    [InlineData("var code = 404; for (var i = 0; i < 3; i++) yield return i; throw code switch { 404 => new KeyNotFoundException(), _ => new InvalidOperationException() };")]
    [InlineData("var i = 0; var xs = new string[] { \"a\", null }; while (true) yield return (xs[i++] ?? throw i switch { 2 => new ArgumentException(), _ => new InvalidOperationException() }).Length;")]
    // A `finally` that throws, one a way out passes through, and one inside another.
    [InlineData("var n = 0; while (true) { try { yield return n; } finally { if (n++ > 2) throw new InvalidOperationException(\"done\"); } }")]
    [InlineData("var n = 0; while (true) { try { try { if (n > 2) yield break; } finally { n++; } } finally { n++; } yield return n; }")]
    // A catch around the loop, which ends by what a method throws.
    [InlineData("var left = new Queue<int>(new[] { 1, 2 }); var read = new List<int>(); try { while (true) read.Add(left.Dequeue()); } catch (InvalidOperationException) { } foreach (var x in read) yield return x;")]
    [InlineData("var left = new Queue<int>(new[] { 1, 2 }); while (true) { var sum = 0; try { while (true) sum += left.Dequeue(); } catch (InvalidOperationException) { } if (sum == 0) yield break; yield return sum; }")]
    // Relational patterns and types a value may not be of.
    [InlineData("const int most = 3; var i = 0; while (true) { if (most is > 0 && i == most) yield break; yield return i++; }")]
    [InlineData("object x = 1; var i = 0; while (x is int) { yield return i++; if (i > 2) x = \"a\"; }")]
    [InlineData("int? x = 1; var i = 0; while (x is int) { yield return i++; if (i > 2) x = null; }")]
    // A `goto` that is left.
    [InlineData("var i = 0; again: yield return i++; if (i < 3) goto again;")]
    public void ALoopWithAWayOut_IsFine(string loop)
    {
        Endless($"private IEnumerable<int> Go() {{ {loop} }}").Should().BeFalse();
    }

    [Theory]
    // A local function's body is an iterator's as a method's is, and so are an operator's and a property's.
    [InlineData("private int First() { IEnumerable<int> Naturals() { var i = 0; while (true) yield return i++; } return Naturals().First(); }")]
    [InlineData("private IEnumerable<int> Naturals { get { var i = 0; while (true) yield return i++; } }")]
    [InlineData("private int First() { Func<int> f = () => { IEnumerable<int> Of() { for (;;) yield return 1; } return Of().First(); }; return f(); }")]
    [InlineData("private static readonly Func<int> First = () => { IEnumerable<int> Of() { for (;;) yield return 1; } return Of().First(); };")]
    [InlineData("private Func<int> First { get; } = () => { IEnumerable<int> Of() { for (;;) yield return 1; } return Of().First(); };")]
    [InlineData("private int First() { int Inner() { IEnumerable<int> Of() { for (;;) yield return 1; } return Of().First(); } return Inner(); }")]
    // Inside a `try` of the method that declares it, whose `catch` is not the iterator's.
    [InlineData("private int First() { try { IEnumerable<int> Of() { while (true) yield return 1; } return Of().First(); } catch (Exception) { return 0; } }")]
    // Inside a call a `?.` rewrites, whose code is converted from a copy.
    [InlineData("private int First(int[]? xs) { return xs?.Select(x => { IEnumerable<int> From() { var i = x; while (true) yield return i++; } return From().First(); }).Sum() ?? 0; }")]
    [InlineData("public static IEnumerable<int> operator +(C from, int n) { while (true) yield return n++; } private int First() => (this + 1).First();")]
    public void AnIteratorThatNeverEnds_IsAnErrorWhateverDeclaresIt(string members) =>
        Endless(members).Should().BeTrue();

    /// <summary>A local iterator's graph has the region of the method that declares it around its own, whose blocks are of
    /// another graph: read as its own, an iterator with no loop at all was refused, or the build threw.</summary>
    [Theory]
    [InlineData("private int First() { try { IEnumerable<int> Of() { yield return 1; yield return 2; } return Of().First(); } catch (Exception) { return 0; } }")]
    [InlineData("private int Total(IEnumerable<int> xs) { var total = 0; foreach (var x in xs) { IEnumerable<int> Twice() { yield return x; yield return x; } total += Twice().Sum(); } return total; }")]
    [InlineData("private int Total(IEnumerable<int> xs) { lock (xs) { IEnumerable<int> Of() { for (var i = 0; i < 2; i++) yield return i; } return Of().Sum(); } }")]
    [InlineData("private int First() { Func<int> f = () => { try { IEnumerable<int> Of() { yield return 1; } return Of().First(); } finally { } }; return f(); }")]
    [InlineData("private int Total(IEnumerable<int> xs) { Func<int> f = () => { var total = 0; foreach (var x in xs) { IEnumerable<int> Of() { yield return x; } total += Of().Sum(); } return total; }; return f(); }")]
    public void AnIteratorThatEnds_IsFineWhereverItIsDeclared(string members) => Endless(members).Should().BeFalse();

    [Fact]
    public void AnOperatorThatNeverEnds_IsAnErrorToo() =>
        new ComponentCompiler().CompileSource(
                Header + "public class C : StatelessComponent { public override IComponent Build(RenderContext c) => new Text(((new Naturals()) + 1).First().ToString()); } "
                + "public class Naturals { public static IEnumerable<int> operator +(Naturals a, int from) { while (true) yield return from++; } }")
            .SelectMany(result => result.Errors).Should().ContainSingle(error => error.Code == "EQ2005");

    [Fact]
    public void AnEndlessLoopThatYieldsNothing_IsNotOurBusiness()
    {
        // Not an iterator at all — whatever this method is doing, materialisation has no part in it.
        Endless("private int Spin() { while (true) { } }").Should().BeFalse();
    }

    [Fact]
    public void AnEndlessLoopInsideALambda_IsNotTheIteratorsFault()
    {
        Endless("private IEnumerable<int> Go() { " +
                "  Action spin = () => { while (true) { } }; " +
                "  yield return 1; }").Should().BeFalse();
    }
}
