using System.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The types of an app's that are generic and write a value of their type parameter as text, closed over one the browser cannot tell the
/// text of (#3365): refused where the type is named, made or derived from, and built everywhere else.
/// </summary>
public class WrittenTypesTests
{
    private const string Tones = """
        #nullable enable
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        public enum Tone { Warm, Cold }
        public record Boxed<T>(T Value);

        """;

    private static (string? Code, string Message)[] Told(string types, string statements) =>
        [.. ProjectProbe.Compile($$"""{{Tones}}{{types}} public static class Page { public static object? Run(Tone tone, Tone[] tones) { {{statements}} } }""")
            .SelectMany(module => module.Errors).Select(error => (error.Code, error.Message)).Distinct()];

    [Theory]
    // A class that writes its own text by its T.
    [InlineData("public class Option<T>(T value) { public override string ToString() => $\"{value}\"; }", "return $\"{new Option<Tone>(tone)}\";", "Option<Tone>")]
    [InlineData("public class Option<T>(T value) { public override string ToString() => $\"{value}\"; }", "object held = new Option<Tone>(tone); return $\"{(Option<Tone>)held}\";", "Option<Tone>")]
    // A member is asked where it is named, and one C# calls with nothing naming it where the object is made.
    [InlineData("public class Kept<T>(T value) { public string Text() => $\"{value}\"; }", "return new Kept<Tone>(tone).Text();", "Kept<Tone>.Text")]
    [InlineData("public class Kept<T>(T value) { public string Text => $\"{value}\"; }", "return new Kept<Tone>(tone).Text;", "Kept<Tone>.Text")]
    [InlineData("public class Kept<T>(T value) { public string Text => $\"{value}\"; }", "Kept<Tone>? kept = new(tone); return kept?.Text;", "Kept<Tone>.Text")]
    [InlineData("public class Kept<T>(T value) { public string Text() => $\"{value}\"; }", "Kept<Tone>? kept = new(tone); return kept?.Text();", "Kept<Tone>.Text")]
    [InlineData("public class Bag<T> : IEnumerable<T> { private string _text = \"\"; public void Add(T one) => _text += one; public IEnumerator<T> GetEnumerator() => new List<T>().GetEnumerator(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        "return new Bag<Tone> { tone };", "Bag<Tone>")]
    // The one it derives from, whose code it takes.
    [InlineData("public abstract class Page<T>(T value) { public virtual string Text() => $\"{value}\"; } public class TonePage(Tone tone) : Page<Tone>(tone);", "return new TonePage(tone).Text();", "Page<Tone>")]
    // A record written by its type, where a value of the type may be another's.
    [InlineData("public record Wide<T>(T Value, int N) : Boxed<T>(Value);", "object held = new Boxed<Tone>(tone); return \"\" + held;", "Seal the record")]
    [InlineData("public record Wide<T>(T Value, int N) : Boxed<T>(Value);", "Boxed<Tone> held = new Wide<Tone>(tone, 1); return $\"{held}\";", "Boxed<Tone>")]
    [InlineData("public abstract class Shape<T>; public class Circle<T>(T value) : Shape<T> { public override string ToString() => $\"{value}\"; }", "Shape<Tone> held = new Circle<Tone>(tone); return $\"{held}\";", "Circle<Tone>")]
    // One that holds its own kind has no end to be written to.
    [InlineData("public sealed record Node<T>(T Value, Node<T>? Next);", "return $\"{new Node<Tone>(tone, null)}\";", "of its own kind")]
    // One whose members a method of the app's prints.
    [InlineData("public record Under<T>(T Kept) { protected virtual bool PrintMembers(System.Text.StringBuilder text) { text.Append(Kept); return true; } }", "return $\"{new Under<Tone>(tone)}\";", "Under<Tone>")]
    // A JSON value, which is the JSON itself here.
    [InlineData("public static class Say { public static string Show<T>(T value) => $\"{value}\"; }", "return Say.Show(System.Text.Json.Nodes.JsonNode.Parse(\"1\"));", "a JSON value")]
    // A member other generic code gives what nothing told.
    [InlineData("public class Slot<T> { public T? Value { get; set; } public string Text() => $\"{Value}\"; } public static class Fill { public static string By<T>(Func<T> f) => new Slot<T> { Value = f() }.Text(); }",
        "return Fill.By(() => new List<int> { 1 });", "that it is a")]
    [InlineData("public class Slot<T> { public T? Value { get; set; } public string Text() => $\"{Value}\"; } public static class Fill { public static string By<T>(Func<T> f) { var slot = new Slot<T>(); slot.Value = f(); return slot.Text(); } }",
        "return Fill.By(() => new List<int> { 1 });", "that it is a")]
    // A label the object was made without.
    [InlineData("public class Picker<T>(T[] all, Func<T, string>? label = null) { public string Text() => string.Concat(all.Select(one => label is null ? $\"{one}\" : label(one))); }",
        "return new Picker<Tone>(tones).Text();", "Picker<Tone>")]
    public void OneClosedOverATypeNothingTells_IsRefused(string types, string statements, string why) =>
        Told(types, statements).Should().NotBeEmpty().And.OnlyContain(told => told.Code == "EQ2004")
            .And.Contain(told => told.Message.Contains(why));

    [Theory]
    // A type that names itself, and one whose text writes no T of its own.
    [InlineData("public record Node<T>(T Value, Node<T>? Next);", "return $\"{new Node<int>(1, null)}\" + (object)new Node<string>(\"a\", null);")]
    [InlineData("public record Node<T>(string Name, Node<List<T>>? Next);", "return $\"{new Node<int>(\"a\", null)}\" + (object)new Node<Tone>(\"a\", null);")]
    [InlineData("public abstract class Enumeration<TSelf>(string name) where TSelf : Enumeration<TSelf> { public override string ToString() => name; } public class Color(string name) : Enumeration<Color>(name);", "return $\"{new Color(\"red\")}\";")]
    [InlineData("public readonly record struct Id<T>(int Value) { public override string ToString() => $\"#{Value}\"; } public record Order(Id<Order> Id, string Name);", "return $\"{new Order(new(1), \"a\")}\";")]
    // A record of a record, each written by the type that holds it.
    [InlineData("", "return $\"{new Boxed<Boxed<Tone>>(new(tone))}\";")]
    [InlineData("", "return string.Join(\",\", new List<Boxed<Tone>> { new(tone) });")]
    // Another closing of the record has classes of its own, which this one's value is none of.
    [InlineData("public record Page(int N) : Boxed<int>(N);", "object held = new Boxed<Tone>(tone); return \"\" + held;")]
    [InlineData("public sealed record ToneBox(Tone Own) : Boxed<Tone>(Own);", "return $\"{new ToneBox(tone)}\";")]
    // The label is there, whichever way the object keeps it.
    [InlineData("public class Picker<T>(T[] all, Func<T, string>? label = null) { public string Text() => string.Concat(all.Select(one => label is null ? $\"{one}\" : label(one))); }",
        "return new Picker<Tone>(tones, one => one.ToString()).Text();")]
    [InlineData("public class Picker<T> { private readonly Func<T, string>? _label; public Picker(Func<T, string>? label = null) => _label = label; public virtual string Text(T one) => _label?.Invoke(one) ?? $\"{one}\"; }",
        "return new Picker<Tone>(one => one.ToString()).Text(tone);")]
    [InlineData("public class Picker<T> { public Func<T, string>? Label { get; init; } public virtual string Text(T one) => Label is null ? \"\" + one : Label(one); }",
        "return new Picker<Tone> { Label = one => one.ToString() }.Text(tone);")]
    [InlineData("public class Picker<T>(Func<T, string>? label = null) { public virtual string Text(T one) => label is null ? $\"{one}\" : label(one); } public class TonePicker() : Picker<Tone>(one => one.ToString()); public static class Make { public static Picker<T> Picker<T>(Func<T, string>? label = null) => new(label); }",
        "return new TonePicker().Text(tone) + Make.Picker<Tone>(one => one.ToString()).Text(tone);")]
    // A member given what was told, by generic code too.
    [InlineData("public class Slot<T> { public T? Value { get; set; } public string Text() => $\"{Value}\"; } public static class Fill { public static string With<T>(T value) => new Slot<T> { Value = value }.Text(); }",
        "return Fill.With(new List<int> { 1 });")]
    public void AnyOther_Builds(string types, string statements) => Told(types, statements).Should().BeEmpty();
}
