using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A static class that holds no state crosses as one function per method and one constant per <c>const</c> (#2196), and
/// every call, method group and extension call answers what .NET answers: a constant a method reads, a sibling it calls
/// (one that calls it back included), an extension on a value, a generic method, a method group handed to LINQ, and a
/// class with a static field, which stays whole beside them.
/// </summary>
public class StatelessStaticClassConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class Prices
        {
            public const decimal Rate = 1.23m;
            public const string Currency = "EUR";
            public static decimal Net(decimal gross) => gross / Rate;
            public static decimal Gross(decimal net) => net * Rate;
            public static string Label(decimal gross) => Net(gross).ToString("0.00") + " " + Currency;
        }

        public static class Parity
        {
            public static bool IsEven(int n) => n == 0 || IsOdd(n - 1);
            public static bool IsOdd(int n) => n != 0 && IsEven(n - 1);
        }

        public static class Words
        {
            public static string Twice(this string text) => text + text;
            public static T First<T>(List<T> items) => items[0];
            public static string Shout(string text) => text.ToUpperInvariant() + "!";
        }

        public static class Counter
        {
            private static int _count;
            public static int Next() => ++_count;
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a method reads the constant of its class",
            "return Prices.Net(12.3m) + \"|\" + Prices.Gross(10m);"), // "10|12.30"
        ("a method calls a sibling and reads a constant",
            "return Prices.Label(12.3m);"), // "10.00 EUR"
        ("a constant is read through its class",
            "return Prices.Rate + Prices.Currency;"), // "1.23EUR"
        ("two siblings call each other",
            "return Parity.IsEven(10) + \"|\" + Parity.IsOdd(7) + \"|\" + Parity.IsEven(7);"), // "True|True|False"
        ("an extension method takes its receiver first",
            "return \"ab\".Twice() + \"|\" + \"xy\".Twice().Twice();"), // "abab|xyxyxyxy"
        ("a generic method keeps its type argument",
            "return Words.First(new List<int> { 4, 5 }) + \"|\" + Words.First(new List<string> { \"a\" });"), // "4|a"
        ("a method group is the function",
            "return string.Join(\",\", new List<string> { \"a\", \"b\" }.Select(Words.Shout));"), // "A!,B!"
        ("a method group in a delegate",
            "Func<decimal, decimal> net = Prices.Net; return net(24.6m);"), // "20"
        ("a class with a static field stays whole",
            "Counter.Next(); Counter.Next(); return Counter.Next();"), // "3"
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStatelessStaticClass_AnswersWhatDotNetAnswers(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
