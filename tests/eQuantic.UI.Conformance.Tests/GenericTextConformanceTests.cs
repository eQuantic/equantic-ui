using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The text generic code writes of a value of its type parameter, and the text of a record closed over a type, executed on both sides
/// (#3365). What the build refuses is <c>WrittenParametersTests</c>' to say.
/// </summary>
public class GenericTextConformanceTests
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public enum Tone { Warm, Cold }
        [Flags] public enum Marks { None = 0, Read = 1, Write = 2, All = 3 }

        public record Boxed<T>(T Value);
        public record Twice<T>(T First, (T, int) Second, string Name);
        public readonly record struct Slim<T>(T Value, int N);
        public record Under<T>(T Kept) { public int N { get; init; } = 3; }
        public sealed record Over<T>(T Kept, T Own) : Under<T>(Kept);
        public record Around(Boxed<Tone> Inner, Boxed<float> Beside);
        public record Holding<T>(Boxed<T> Inner);
        public record Quiet<T>(T Value) { public override string ToString() => "quiet"; }
        public sealed record Card(string Name);
        public sealed class Named(string name) { public override string ToString() => name; }

        public static class Say
        {
            public static string Show<T>(T value) => $"<{value}>";
            public static string Of<T>(Func<T> f) => "" + f();
            public static string Every<T>(IEnumerable<T> all) { var text = ""; foreach (var one in all) text += one + ";"; return text; }
            public static string Lent<T>(ref T value) => "" + value;
            public static string Told<T>(T value, Func<T, string> text) => $"<{text(value)}>";
            public static string Joined<T>(IEnumerable<T> all) => string.Join(",", all);
        }
        """;

    private static void SameAsDotNet(params (string Name, string Statements)[] cases) => ModuleGraph.AssertSameAsDotNet(Types, false, cases);

    /// <summary>A record closed over an enum, a float or both, whose twin holds one <c>toString</c> for all of them.</summary>
    [SkippableFact]
    public void ARecordClosedOverAType_WritesItAsTheTypeDoes() => SameAsDotNet(
        ("an enum's member", "return new Boxed<Tone>(Tone.Cold).ToString();"),
        ("in a hole", "var one = new Boxed<Tone>(Tone.Cold); return $\"{one}|{one,30}|\";"),
        ("in a sum", "return \"a\" + new Boxed<float>(0.1f);"),
        ("a flags enum's set", "return \"\" + new Boxed<Marks>(Marks.All) + new Boxed<Marks>((Marks)8);"),
        ("one that may be none", "return \"\" + new Boxed<Tone?>(null) + new Boxed<Tone?>(Tone.Warm) + new Boxed<float?>(0.1f);"),
        ("through a tuple, twice", "return \"\" + new Twice<Tone>(Tone.Cold, (Tone.Warm, 1), \"x\");"),
        ("a struct", "return \"\" + new Slim<float>(0.1f, 2);"),
        ("one over another", "return \"\" + new Over<Tone>(Tone.Cold, Tone.Warm) { N = 4 };"),
        ("a record that holds two", "return \"\" + new Around(new(Tone.Cold), new(0.1f));"),
        ("a record that hands its own on", "return \"\" + new Holding<Tone>(new(Tone.Cold));"),
        ("held as an object", "object held = new Boxed<Tone>(Tone.Cold); return \"\" + held;"),
        ("in a list, joined", "return string.Join(\",\", new List<Boxed<Tone>> { new(Tone.Cold), new(Tone.Warm) });"),
        ("through generic code", "return Say.Show(new Boxed<Tone>(Tone.Cold));"),
        ("as a delegate", "Func<string> text = new Boxed<Tone>(Tone.Cold).ToString; return text();"),
        ("none at all", "Boxed<Tone>? none = null; return $\"[{none}]\";"),
        ("one that writes its own", "return \"\" + new Quiet<Tone>(Tone.Cold);"),
        ("a text and a number", "return \"\" + new Boxed<string>(\"a\") + new Boxed<double>(0.5) + new Boxed<int>(-1);"));

    /// <summary>What says its text writes it whatever generic code it goes through.</summary>
    [SkippableFact]
    public void AValueThatSaysItsText_WritesItThroughGenericCode() => SameAsDotNet(
        ("a number", "return Say.Show(1) + Say.Of(() => 2.5) + Say.Every(new[] { 1L, 2L }) + Say.Joined(new[] { 1.5m, 2.50m });"),
        ("a text and a char", "return Say.Show(\"a\") + Say.Of(() => 'b') + Say.Every(new[] { \"c\", null });"),
        ("a bool", "return Say.Show(true) + Say.Of(() => false) + Say.Every(new[] { true });"),
        ("a date", "return Say.Show(new DateOnly(2026, 1, 2)) + Say.Of(() => TimeSpan.FromHours(1));"),
        ("a type of the app's", "return Say.Show(new Card(\"a\")) + Say.Of(() => new Named(\"b\")) + Say.Every(new[] { new Card(\"c\") });"),
        ("a tuple", "var t = (1, \"a\"); return Say.Show(t) + Say.Of(() => t) + Say.Every(new[] { t }) + Say.Lent(ref t);"));

    /// <summary>One told its text where it is handed, and the way the refusal names out of it.</summary>
    [SkippableFact]
    public void AValueToldItsText_WritesItThroughGenericCode() => SameAsDotNet(
        ("a list", "return Say.Show(new List<int> { 1 });"),
        ("a tuple with a float", "return Say.Show((1, 0.1f));"),
        ("an enum's member, by a function beside it", "return Say.Told(Tone.Cold, one => one.ToString());"),
        ("a float, by its text", "return Say.Show(0.1f.ToString());"),
        ("members, by a function beside them", "return Say.Joined(new[] { Tone.Cold, Tone.Warm }.Select(one => one.ToString()));"));
}
