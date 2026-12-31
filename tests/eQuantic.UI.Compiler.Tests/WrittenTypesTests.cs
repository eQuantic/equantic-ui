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

    private const string Label = "public static class Say { public static string Label<T>(T value, Func<T, string>? by) => by is null ? $\"{value}\" : by(value); } ";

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
    [InlineData("public record Wide<T>(T Value, int N) : Boxed<T>(Value);", "object held = new Boxed<Tone>(tone); return \"\" + held;", "derives from it")]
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
    // One generic code hands to what keeps it: a constructor, a method and what it calls, a property's own code, a base.
    [InlineData("public record Result<T>(T Value); public static class Fill { public static string By<T>(Func<T> f) { var made = new Result<T>(f()); return $\"{made.Value}\"; } }",
        "return Fill.By(() => new List<int> { 1 });", "that it is a")]
    [InlineData("public class Slot<T> { private T? _value; public void Set(T value) => _value = value; public string Text() => $\"{_value}\"; } public static class Fill { public static string By<T>(Func<T> f) { var slot = new Slot<T>(); slot.Set(f()); return slot.Text(); } }",
        "return Fill.By(() => new List<int> { 1 });", "that it is a")]
    [InlineData("public class Slot<T> { private T? _value; public void Set(T value) => _value = value; public void Put(T value) => Set(value); public string Text() => $\"{_value}\"; } public class Store<T>(Func<T> f) { private readonly Slot<T> _slot = new(); public void Load() => _slot.Put(f()); public string Text() => _slot.Text(); }",
        "var store = new Store<List<int>>(() => new List<int> { 1 }); store.Load(); return store.Text();", "that it is a")]
    [InlineData("public class Slot<T> { private T? _value; public T Value { set => _value = value; } public string Text() => $\"{_value}\"; } public static class Fill { public static string By<T>(Func<T> f) { var slot = new Slot<T>(); slot.Value = f(); return slot.Text(); } }",
        "return Fill.By(() => new List<int> { 1 });", "that it is a")]
    [InlineData("public class Shown<T> { private string _text = \"\"; public T Value { set => _text = $\"{value}\"; } public string Text => _text; } public static class Fill { public static string By<T>(Func<T> f) { var shown = new Shown<T>(); shown.Value = f(); return shown.Text; } }",
        "return Fill.By(() => new List<int> { 1 });", "that it is a")]
    [InlineData("public class Slot<T>(T value) { public string Text() => $\"{value}\"; } public class Lazy<T>(Func<T> f) : Slot<T>(f());",
        "return new Lazy<List<int>>(() => new List<int> { 1 }).Text();", "that it is a")]
    [InlineData("public interface ISlot<T> { void Set(T value); } public class Slot<T> : ISlot<T> { private T? _value; public void Set(T value) => _value = value; public string Text() => $\"{_value}\"; } public static class Fill { public static void By<T>(ISlot<T> slot, Func<T> f) => slot.Set(f()); }",
        "var slot = new Slot<List<int>>(); Fill.By(slot, () => new List<int> { 1 }); return slot.Text();", "that it is a")]
    [InlineData("public class Slot<T> { private T? _value; public void Set(T value) => _value = value; public string Text() => $\"{_value}\"; } public static class Fill { public static void All<T>(Slot<T> slot, List<T> all) => all.ForEach(slot.Set); }",
        "var slot = new Slot<List<int>>(); Fill.All(slot, new List<List<int>>()); return slot.Text();", "that it is a")]
    // A property an initializer gives runs its own code.
    [InlineData("public class Shown<T> { private string _text = \"\"; public T Value { set => _text = $\"{value}\"; } public string Text => _text; }", "return new Shown<Tone> { Value = tone }.Text;", "Shown<Tone>.Value")]
    [InlineData("public class Shown<T> { private string _text = \"\"; public T Value { set => _text = $\"{value}\"; } public string Text => _text; }", "var shown = new Shown<Tone>(); shown.Value = tone; return shown.Text;", "Shown<Tone>.Value")]
    [InlineData("public class Shown<T>(T value) { public string Text => $\"{value}\"; }", "return new Shown<Tone>(tone) is { Text: \"Cold\" };", "Shown<Tone>.Text")]
    // A record held as a base that says nothing of its type, whose text nothing told.
    [InlineData("public abstract record Message; public sealed record Changed<T>(T Value) : Message;", "Message held = new Changed<Tone>(tone); return $\"{held}\";", "Changed<Tone>")]
    [InlineData("public abstract record Message; public sealed record Changed<T>(T Value) : Message;", "Message held = new Changed<Tone>(tone); object any = held; return $\"{any}\";", "Changed<Tone>")]
    [InlineData("public interface IEvent; public sealed record Node<T>(T Value, Node<T>? Next) : IEvent;", "IEvent held = new Node<Tone>(tone, null); return $\"{held}\";", "Node<Tone>")]
    [InlineData("public interface IEvent; public sealed record Node<T>(T Value, Node<T>? Next) : IEvent;", "IEvent held = new Node<Tone>(tone, null); object any = held; return $\"{any}\";", "Node<Tone>")]
    // What a guard says of the two it was handed.
    [InlineData("public static class Say { public static void Differ<T>(T one, T other) where T : IEquatable<T> => ArgumentOutOfRangeException.ThrowIfEqual(one, other); }", "Say.Differ(0.1f, 0.1f); return null;", "a float")]
    // A label the object was made without.
    [InlineData("public class Picker<T>(T[] all, Func<T, string>? label = null) { public string Text() => string.Concat(all.Select(one => label is null ? $\"{one}\" : label(one))); }",
        "return new Picker<Tone>(tones).Text();", "Picker<Tone>")]
    [InlineData(Label + "public class Picker<T>(Func<T, string>? label = null) { public string Text(T one) => Say.Label(one, label); }", "return new Picker<Tone>().Text(tone);", "Picker<Tone>")]
    [InlineData(Label + "public class Picker<T> { private readonly Func<T, string>? _label; public Picker(Func<T, string>? label = null) => _label = label; public string Text(T one) => Say.Label(one, _label); }", "return new Picker<Tone>().Text(tone);", "Picker<Tone>")]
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
    [InlineData(Label + "public class Picker<T>(Func<T, string>? label = null) { public string Text(T one) => Say.Label(one, label); }", "return new Picker<Tone>(one => one.ToString()).Text(tone);")]
    [InlineData(Label + "public class Picker<T> { private readonly Func<T, string>? _label; public Picker(Func<T, string>? label = null) => _label = label; public string Text(T one) => Say.Label(one, _label); }", "return new Picker<Tone>(one => one.ToString()).Text(tone);")]
    // A record handed to a contract of the app's that nothing writes.
    [InlineData("public interface IEvent; public sealed record Node<T>(T Value, Node<T>? Next) : IEvent; public static class Bus { public static void Publish(IEvent one) { } }", "Bus.Publish(new Node<Tone>(tone, null)); return null;")]
    [InlineData("public abstract record Message; public sealed record Changed<T>(T Value) : Message; public static class Bus { public static void Publish(Message one) { } }", "Bus.Publish(new Changed<Tone>(tone)); return null;")]
    // One held as an interface of the app's had its text written as it went in, and another closing says its own.
    [InlineData("public interface IEvent; public sealed record Changed<T>(T Value) : IEvent;", "IEvent held = new Changed<Tone>(tone); return $\"{held}\";")]
    [InlineData("public abstract record Message; public sealed record Changed<T>(T Value) : Message;", "Message held = new Changed<int>(1); return $\"{held}\";")]
    // A member given what was told, by generic code too.
    [InlineData("public class Slot<T> { private T? _value; public void Set(T value) => _value = value; public string Text() => $\"{_value}\"; } public static class Fill { public static string With<T>(T value) { var slot = new Slot<T>(); slot.Set(value); return slot.Text(); } }",
        "return Fill.With(new List<int> { 1 });")]
    [InlineData("public record Row<T>(T Value); public static class Fill { public static string All<T>(List<Row<T>> rows) => string.Concat(rows.Select(row => $\"{row.Value};\")); }",
        "return Fill.All(new List<Row<List<int>>> { new(new List<int> { 1 }) });")]
    [InlineData("public class Slot<T> { public T? Value { get; set; } public string Text() => $\"{Value}\"; } public static class Fill { public static string With<T>(T value) => new Slot<T> { Value = value }.Text(); }",
        "return Fill.With(new List<int> { 1 });")]
    public void AnyOther_Builds(string types, string statements) => Told(types, statements).Should().BeEmpty();
}
