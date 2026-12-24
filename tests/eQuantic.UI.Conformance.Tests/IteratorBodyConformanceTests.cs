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

    [SkippableTheory]
    // The issue's case, whose elements hold a null.
    [InlineData("static IEnumerable<string> Parts() { string s = null; yield return s; s = \"b\"; yield return s; } var text = \"\"; foreach (var part in Parts()) text += part + \"|\"; return text;")]
    // A parameter, a captured variable, a yield break, and a loop inside a loop.
    [InlineData("var most = 3; IEnumerable<int> Upto(int n) { for (var i = 0; ; i++) { if (i > n || i == most) yield break; yield return i; } } var a = string.Join(\",\", Upto(10)); most = 1; return a + \"|\" + string.Join(\",\", Upto(10)) + \"|\" + Upto(-1).Count();")]
    [InlineData("IEnumerable<(int, int)> Cells(int n) { for (var i = 0; i < n; i++) for (var j = 0; j < i; j++) yield return (i, j); } return Cells(4).Count() + \"|\" + Cells(4).Last();")]
    // LINQ over it, a method group of it, and one that calls itself.
    [InlineData("static IEnumerable<int> Twice(int n) { yield return n; yield return n; } return string.Join(\",\", new[] { 1, 2 }.SelectMany(Twice).Where(x => x > 1).ToList()) + \"|\" + Twice(4).Sum();")]
    [InlineData("IEnumerable<int> Down(int n) { if (n == 0) yield break; yield return n; foreach (var x in Down(n - 1)) yield return x; } return string.Join(\",\", Down(4));")]
    // One inside another, and one inside an iterator method, which goes on yielding after it.
    [InlineData("IEnumerable<int> Outer() { yield return 1; IEnumerable<int> Inner() { yield return 2; yield return 3; } foreach (var x in Inner()) yield return x * 10; yield return 4; } return string.Join(\",\", Outer());")]
    [InlineData("return string.Join(\",\", new Shelf().Numbered());")]
    // One inside a lambda, and a plain local function inside an iterator, whose return is its own.
    [InlineData("Func<int, List<int>> f = n => { IEnumerable<int> Of() { for (var i = 0; i < n; i++) yield return i; } return Of().ToList(); }; return string.Join(\",\", f(3));")]
    [InlineData("IEnumerable<int> Odd() { bool Is(int n) { if (n % 2 == 0) return false; return true; } for (var i = 0; i < 6; i++) if (Is(i)) yield return i; } return string.Join(\",\", Odd());")]
    // One that disposes what it uses, and one that catches.
    [InlineData("var log = \"\"; IEnumerable<int> Safe() { try { yield return 1; yield return 2; } finally { log += \"f\"; } } var sum = Safe().ToList().Sum(); return sum + log;")]
    // A variable the app gives the buffer's own name, captured and as a parameter.
    [InlineData("var _seq = 5; IEnumerable<int> Parts() { yield return _seq; yield return _seq + 1; } return string.Join(\",\", Parts());")]
    [InlineData("IEnumerable<int> Parts(int _seq) { yield return 1; yield return _seq; } return string.Join(\",\", Parts(7));")]
    // Operators, of a class and of a record.
    [InlineData("var a = new Span2 { From = 1, To = 3 }; var b = new Span2 { From = -1, To = 1 }; return string.Join(\",\", a + b) + \"|\" + string.Join(\",\", ~b);")]
    [InlineData("return string.Join(\",\", new Pair(1, 2) * 2);")]
    public void ABodyThatYields_AnswersItsSequence(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
}
