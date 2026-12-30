using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A body that yields answers its sequence, whatever declares it. A method and an accessor did. A local function and an
/// operator wrote <c>yield</c> in a function that is no generator, so the module that held one did not load (#2884).
/// </summary>
public class IteratorBodyConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Span2
        {
            public int From, To;
            public static IEnumerable<int> operator +(Span2 a, Span2 b) { for (var i = a.From; i <= a.To; i++) yield return i; for (var i = b.From; i <= b.To; i++) yield return i; }
            public static IEnumerable<int> operator ~(Span2 a) { for (var i = a.To; i >= a.From; i--) { if (i == 0) yield break; yield return i; } }
        }
        public interface ISource { IEnumerable<int> Of(int seq); }
        public class Source : ISource
        {
            public IEnumerable<int> Of(int seq) { yield return 1; yield return 2; }
            public IEnumerable<int> this[int _seq] { get { yield return 1; } }
            public IEnumerable<int> Helped() { int _seq() => 5; yield return _seq(); yield return 6; }
            public IEnumerable<int> Property { get { static int _seq(int n) => n + 1; yield return _seq(1); } }
        }
        public class Named { public IEnumerable<int> this[string _seq] { get { yield return _seq.Length; } } }
        public record Unread(int A) { public IEnumerable<int> Of(int seq) { yield return A; } public IEnumerable<int> Helped() { int _seq() => 5; yield return _seq(); yield return A; } }
        public class Widened
        {
            public IEnumerable<long> Of(int[] xs) { foreach (long seq in xs) yield return seq; }
            public IEnumerable<int> Codes { get { foreach (int seq in "ab") yield return seq; } }
            public IEnumerable<int> Until(int[] xs) { yield return 1; foreach (long seq in xs) { if (seq > 1) yield break; } yield return 9; }
        }
        public interface IWide { IEnumerable<long> Of(int[] xs) { foreach (long seq in xs) yield return seq; } }
        public class Wide : IWide { }
        public record Lone(int A) { public IEnumerable<long> Of() { foreach (long seq in new[] { A }) yield return seq; } }
        public static class Extended
        {
            public static IEnumerable<int> Ten(this int seq) { yield return 10; }
            public static IEnumerable<int> Codes(this string text) { foreach (int seq in text) yield return seq; }
            extension(string _seq) { public IEnumerable<int> Eleven { get { yield return 11; } } public IEnumerable<int> Long() { yield return _seq.Length; } }
        }
        public record Pair(int A, int B) { public static IEnumerable<int> operator *(Pair p, int times) { for (var i = 0; i < times; i++) { yield return p.A; yield return p.B; } } }
        public class Shelf
        {
            private readonly List<string> _books = new() { "a", "b" };
            public IEnumerable<string> Numbered()
            {
                yield return "start";
                foreach (var line in Lines("x")) yield return line;
                yield return "end";
                IEnumerable<string> Lines(string mark) { foreach (var book in _books) yield return mark + book; }
            }
        }
        """;

    /// <summary>Each case, with annotations and without.</summary>
    public static TheoryData<string, bool> Cases()
    {
        var cases = new TheoryData<string, bool>();
        foreach (var statements in Statements) { cases.Add(statements, false); cases.Add(statements, true); }
        return cases;
    }

    private static readonly string[] Statements =
    [
        // The issue's case, whose elements hold a null.
        "static IEnumerable<string?> Parts() { string? s = null; yield return s; s = \"b\"; yield return s; } var text = \"\"; foreach (var part in Parts()) text += part + \"|\"; return text;",
        // A parameter, a captured variable, a yield break, and a loop inside a loop.
        "var most = 3; IEnumerable<int> Upto(int n) { for (var i = 0; ; i++) { if (i > n || i == most) yield break; yield return i; } } var a = string.Join(\",\", Upto(10)); most = 1; return a + \"|\" + string.Join(\",\", Upto(10)) + \"|\" + Upto(-1).Count();",
        "IEnumerable<(int, int)> Cells(int n) { for (var i = 0; i < n; i++) for (var j = 0; j < i; j++) yield return (i, j); } return Cells(4).Count() + \"|\" + Cells(4).Last();",
        // LINQ over it, a method group of it, and one that calls itself.
        "static IEnumerable<int> Twice(int n) { yield return n; yield return n; } return string.Join(\",\", new[] { 1, 2 }.SelectMany(Twice).Where(x => x > 1).ToList()) + \"|\" + Twice(4).Sum();",
        "IEnumerable<int> Down(int n) { if (n == 0) yield break; yield return n; foreach (var x in Down(n - 1)) yield return x; } return string.Join(\",\", Down(4));",
        // One inside another, and one inside an iterator method, which goes on yielding after it.
        "IEnumerable<int> Outer() { yield return 1; IEnumerable<int> Inner() { yield return 2; yield return 3; } foreach (var x in Inner()) yield return x * 10; yield return 4; } return string.Join(\",\", Outer());",
        "return string.Join(\",\", new Shelf().Numbered());",
        // One inside a lambda, and a plain local function inside an iterator, whose return is its own.
        "Func<int, List<int>> f = n => { IEnumerable<int> Of() { for (var i = 0; i < n; i++) yield return i; } return Of().ToList(); }; return string.Join(\",\", f(3));",
        "IEnumerable<int> Odd() { bool Is(int n) { if (n % 2 == 0) return false; return true; } for (var i = 0; i < 6; i++) if (Is(i)) yield return i; } return string.Join(\",\", Odd());",
        // One that disposes what it uses, and one that catches.
        "var log = \"\"; IEnumerable<int> Safe() { try { yield return 1; yield return 2; } finally { log += \"f\"; } } var sum = Safe().ToList().Sum(); return sum + log;",
        // A variable named as the buffer once was, captured and as a parameter.
        "var _seq = 5; IEnumerable<int> Parts() { yield return _seq; yield return _seq + 1; } return string.Join(\",\", Parts());",
        "IEnumerable<int> Parts(int _seq) { yield return 1; yield return _seq; } return string.Join(\",\", Parts(7));",
        // A local function of that name, beside the yield, in a loop's block, around the iterator and the iterator itself.
        "var s = new Source(); return string.Join(\",\", s.Helped()) + \"|\" + string.Join(\",\", s.Property) + \"|\" + string.Join(\",\", new Unread(3).Helped());",
        "int _seq() => 5; IEnumerable<int> Parts() { yield return _seq(); yield return 6; } return string.Join(\",\", Parts());",
        "IEnumerable<int> Parts() { foreach (var x in new[] { 0, 1 }) { int _seq(int n) => n + 1; yield return _seq(x); } } return string.Join(\",\", Parts());",
        "IEnumerable<int> _seq(int n) { if (n == 0) yield break; yield return n; foreach (var x in _seq(n - 1)) yield return x; } return string.Join(\",\", _seq(3));",
        // A parameter no body reads, which is written with an underscore in front, and an indexer's and a receiver's.
        "IEnumerable<int> Of(int seq) { yield return 1; yield return 2; } return string.Join(\",\", Of(9));",
        "ISource s = new Source(); return string.Join(\",\", s.Of(9)) + \"|\" + string.Join(\",\", new Unread(3).Of(9)) + \"|\" + string.Join(\",\", 4.Ten());",
        "var s = new Source(); return string.Join(\",\", s[4]) + \"|\" + string.Join(\",\", new Named()[\"four\"]) + \"|\" + string.Join(\",\", \"ab\".Eleven) + \"|\" + string.Join(\",\", \"ab\".Long());",
        // A loop that converts its element, whose own name for it is made of the variable's.
        "var w = new Widened(); return string.Join(\",\", w.Of(new[] { 1, 2 })) + \"|\" + string.Join(\",\", w.Codes) + \"|\" + string.Join(\",\", w.Until(new[] { 0, 5 }));",
        "IWide w = new Wide(); return string.Join(\",\", w.Of(new[] { 1, 2 })) + \"|\" + string.Join(\",\", new Lone(3).Of()) + \"|\" + string.Join(\",\", \"ab\".Codes());",
        "IEnumerable<int> Of() { yield return 0; foreach (int seq in \"ab\") { if (seq == 98) yield break; yield return seq; } } return string.Join(\",\", Of());",
        // One whose loop ends by a label's break, from the loop inside it, and one that ends by an expression that throws.
        "IEnumerable<int> Of() { outer: while (true) { for (var i = 0; ; i++) { if (i == 2) break outer; yield return i; } } yield return 9; } return string.Join(\",\", Of());",
        "IEnumerable<int> Of() { var i = 0; var xs = new[] { \"a\", \"bc\", null }; while (true) yield return (xs[i++] ?? throw new InvalidOperationException(\"done\")).Length; } try { return Of().Sum().ToString(); } catch (InvalidOperationException e) { return e.Message; }",
        // One a catch inside its loop does not take, since it is of another type.
        "IEnumerable<int> Of() { var i = 0; while (true) { try { if (i == 2) throw new InvalidOperationException(\"done\"); } catch (FormatException) { } yield return i++; } } try { return Of().Sum().ToString(); } catch (InvalidOperationException e) { return e.Message; }",
        // One that ends by what a `for` steps by, and one a catch around its loop takes out of it.
        "IEnumerable<string> Of() { var i = 0; var xs = new[] { \"b\", null }; for (var s = \"a\"; ; s = xs[i++] ?? throw new InvalidOperationException(\"done\")) yield return s; } try { return string.Join(\",\", Of()); } catch (InvalidOperationException e) { return e.Message; }",
        "IEnumerable<int> Of() { var n = 0; try { while (true) { if (n > 2) throw new InvalidOperationException(\"done\"); n++; } } catch (InvalidOperationException) { } yield return n; } return string.Join(\",\", Of());",
        // One declared inside a loop that disposes what it reads, one a `finally` ends, and one ended by what a method throws.
        "var total = 0; foreach (var x in new List<int> { 1, 2 }) { IEnumerable<int> Twice() { yield return x; yield return x; } total += Twice().Sum(); } return total.ToString();",
        "try { IEnumerable<int> Of() { yield return 1; yield return 2; } return Of().First().ToString(); } catch (InvalidOperationException) { return \"none\"; }",
        "IEnumerable<int> Of() { var n = 0; while (true) { if (n > 2) throw n switch { 3 => new InvalidOperationException(\"three\"), _ => new InvalidOperationException(\"more\") }; yield return n++; } } try { return Of().Sum().ToString(); } catch (InvalidOperationException e) { return e.Message; }",
        "IEnumerable<int> Of() { var n = 0; while (true) { try { yield return n; } finally { if (n++ > 2) throw new InvalidOperationException(\"done\"); } } } try { return Of().Sum().ToString(); } catch (InvalidOperationException e) { return e.Message; }",
        "IEnumerable<int> Of() { var left = new Queue<int>(new[] { 1, 2 }); var read = new List<int>(); try { while (true) read.Add(left.Dequeue()); } catch (InvalidOperationException) { } foreach (var x in read) yield return x; } return string.Join(\",\", Of());",
        // Operators, of a class and of a record.
        "var a = new Span2 { From = 1, To = 3 }; var b = new Span2 { From = -1, To = 1 }; return string.Join(\",\", a + b) + \"|\" + string.Join(\",\", ~b);",
        "return string.Join(\",\", new Pair(1, 2) * 2);",
    ];

    [SkippableTheory, MemberData(nameof(Cases))]
    public void ABodyThatYields_AnswersItsSequence(string statements, bool annotate) =>
        ModuleGraph.AssertSameAsDotNet(Source, annotate, ("case", statements));
}
