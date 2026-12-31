using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Compiler.Tests.HeldPage;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A record the server hands over in a member declared as the record it derives from (#3179). The browser rebuilds it on the
/// twin the member says, a <c>Circle</c> held as a <c>Shape</c> on <c>Shape</c>'s, so <c>shape.Area()</c> answered the
/// base's and <c>shape is Circle</c> was false, with nothing said: EQ2021, which a class has had since #2922, left records
/// out. It refuses one where what the browser does depends on which it is, and nothing else.
/// </summary>
public class ARecordHeldAsItsBaseTests
{
    private const string Records = """
        public record Shape(string Name) { public virtual double Area() => 0; public int Letters => Name.Length; }
        public record Circle(double R) : Shape("c") { public override double Area() => 3 * R * R; }
        """;

    private const string Held = "List<Shape> _shapes = [];";
    private const string Loaded = "_shapes.Add(new Circle(2));";

    private static readonly string NothingSays = "nothing sent says which Shape it is";

    private static List<string> Refused(string member, string prefetch, string build, string types = Records) =>
        Page(member, prefetch, build, types).Errors.Where(error => error.Code == "EQ2021").Select(error => error.Message).ToList();

    /// <summary>What a record is asked by which it is: a member it overrides, a test, a cast, its text and its equality, which
    /// C# writes for each record anew.</summary>
    [Theory]
    [InlineData("return new Text($\"{_shapes[0].Area()}\");")]
    [InlineData("return new Text(_shapes[0] is Circle ? \"round\" : \"none\");")]
    [InlineData("return new Text(_shapes[0] switch { Circle => \"round\", _ => \"none\" });")]
    [InlineData("return new Text($\"{((Circle)_shapes[0]).Name}\");")]
    [InlineData("return new Text($\"{_shapes.OfType<Circle>().Count()}\");")]
    [InlineData("var said = \"\"; foreach (Circle circle in _shapes) said += circle.Name; return new Text(said);")]
    [InlineData("return new Text(_shapes[0].GetType().Name);")]
    [InlineData("return new Text(_shapes[0].ToString());")]
    [InlineData("return new Text($\"{_shapes[0]}\");")]
    [InlineData("return new Text(string.Join(\", \", _shapes));")]
    [InlineData("return new Text(_shapes[0] == _shapes[1] ? \"same\" : \"other\");")]
    [InlineData("return new Text(_shapes[0] != new Shape(\"c\") ? \"other\" : \"same\");")]
    [InlineData("return new Text(_shapes[0].Equals(_shapes[1]) ? \"same\" : \"other\");")]
    [InlineData("return new Text($\"{_shapes.Distinct().Count()}\");")]
    [InlineData("return new Text($\"{_shapes.IndexOf(new Shape(\"c\"))}\");")]
    [InlineData("return new Text($\"{_shapes.GroupBy(shape => shape).Count()}\");")]
    [InlineData("return new Text($\"{_shapes.DistinctBy(shape => shape).Count()}\");")]
    [InlineData("return new Text($\"{_shapes.ExceptBy([new Shape(\"c\")], shape => shape).Count()}\");")]
    [InlineData("return new Text($\"{_shapes.ToHashSet().Count}\");")]
    public void WhereTheBrowserAsksWhichItIs_ThePrefetchIsRefused(string build) =>
        Refused(Held, Loaded, build).Should().ContainSingle().Which.Should().Contain(NothingSays);

    /// <summary>What answers the same whichever it is: a member the base holds or works out, a test for null, an order or a
    /// group by one of its members, a comparison the page writes, and the record made with another value.</summary>
    [Theory]
    [InlineData("return new Text(_shapes[0].Name);")]
    [InlineData("return new Text($\"{_shapes[0].Letters}\");")]
    [InlineData("return new Text(_shapes[0] == null ? \"none\" : \"one\");")]
    [InlineData("return new Text(null != _shapes[0] ? \"one\" : \"none\");")]
    [InlineData("return new Text(_shapes.FirstOrDefault() is { } first ? first.Name : \"none\");")]
    [InlineData("return new Text(_shapes.OrderBy(shape => shape.Name).First().Name);")]
    [InlineData("return new Text($\"{_shapes.GroupBy(shape => shape.Name).Count()}\");")]
    [InlineData("return new Text($\"{_shapes.DistinctBy(shape => shape.Name).Count()}\");")]
    [InlineData("return new Text(_shapes.MinBy(shape => shape.Name)!.Name);")]
    [InlineData("return new Text($\"{_shapes.ToDictionary(shape => shape.Name).Count}\");")]
    [InlineData("return new Text(_shapes.Max(shape => shape.Name) ?? \"\");")]
    [InlineData("var shapes = _shapes.ToList(); shapes.Sort((one, other) => string.CompareOrdinal(one.Name, other.Name)); return new Text(shapes[0].Name);")]
    [InlineData("return new Text((_shapes[0] with { Name = \"d\" }).Name);")]
    [InlineData("object other = _team; return new Text(other.ToString() + _shapes[0].Name);")]
    public void WhereItDoesNot_ItBuilds(string build) => Refused(Held, Loaded, build).Should().BeEmpty();

    /// <summary>A set finds its items by asking them, and a dictionary its keys, whatever the call that looks for one is named.</summary>
    [Theory]
    [InlineData("HashSet<Shape> _kept = [];", "_kept.Add(new Circle(2));", "return new Text(_kept.Contains(new Shape(\"c\")) ? \"in\" : \"out\");")]
    [InlineData("HashSet<Shape> _kept = [];", "_kept.Add(new Circle(2));", "return new Text(_kept.Add(new Shape(\"c\")) ? \"new\" : \"there\");")]
    [InlineData("Dictionary<Shape, int> _kept = [];", "_kept[new Circle(2)] = 1;", "return new Text(_kept.ContainsKey(new Shape(\"c\")) ? \"in\" : \"out\");")]
    [InlineData("Dictionary<Shape, int> _kept = [];", "_kept[new Circle(2)] = 1;", "return new Text($\"{_kept[new Shape(\"c\")]}\");")]
    [InlineData("Dictionary<Shape, int> _kept = [];", "_kept = new() { [new Circle(2)] = 1 };", "return new Text(_kept.ContainsKey(new Shape(\"c\")) ? \"in\" : \"out\");")]
    [InlineData("Dictionary<Shape, int> _kept = [];", "_kept = new() { { new Circle(2), 1 } };", "return new Text(_kept.ContainsKey(new Shape(\"c\")) ? \"in\" : \"out\");")]
    public void OneASetOrADictionaryFinds_IsRefused(string member, string prefetch, string build) =>
        Refused(member, prefetch, build).Should().ContainSingle().Which.Should().Contain(NothingSays);

    /// <summary>A key made as the record the dictionary says is found by the browser, and so is one of a type that holds no record.</summary>
    [Theory]
    [InlineData("Dictionary<Shape, int> _kept = [];", "_kept[new Shape(\"a\")] = 1;", "return new Text(_kept.ContainsKey(new Shape(\"a\")) ? \"in\" : \"out\");")]
    [InlineData("Dictionary<string, Shape> _kept = [];", "var name = _team; _kept[name] = new Shape(\"a\");", "return new Text($\"{_kept[\"a\"] == new Shape(\"a\")}\");")]
    [InlineData("List<Shape> _kept = [new(\"a\")];", "var at = 0; _kept[at] = new Shape(\"b\");", "return new Text($\"{_kept[0]}\");")]
    public void OneKeptUnderAKeyThatSaysAllOfIt_Builds(string member, string prefetch, string build) =>
        Refused(member, prefetch, build).Should().BeEmpty();

    /// <summary>One the prefetch makes as the record its member says is no other, and the browser's own is what the page's
    /// code left.</summary>
    [Theory]
    [InlineData("Shape? _shape;", "_shape = new Shape(\"a\");")]
    [InlineData("Shape _shape = new Circle(2);", "_team = \"core\";")]
    [InlineData("Circle? _shape;", "_shape = new Circle(2);")]
    public void OneWhoseRecordTheMemberSays_Builds(string member, string prefetch) =>
        Refused(member, prefetch, "return new Text($\"{_shape?.Area()}\");").Should().BeEmpty();

    /// <summary>A record no other derives from is the one its member says, whatever the browser asks of it.</summary>
    [Fact]
    public void ARecordNoOtherDerivesFrom_Builds() =>
        Refused("List<Note> _notes = [];", "_notes.Add(new Note(\"a\"));", "return new Text($\"{_notes[0]} {_notes[0] == _notes[0]}\");", "public record Note(string Text);")
            .Should().BeEmpty();

    /// <summary>One held by another record, or by a class, is asked the same.</summary>
    [Theory]
    [InlineData("public record Drawing(Shape Main);")]
    [InlineData("public sealed class Drawing(Shape main) { public Shape Main { get; } = main; }")]
    public void OneInsideAnotherValue_IsRefusedToo(string holder) =>
        Refused("Drawing? _drawing;", "_drawing = new Drawing(new Circle(2));", "return new Text($\"{_drawing?.Main.Area()}\");", Records + holder)
            .Should().ContainSingle().Which.Should().Contain(NothingSays);

    /// <summary>The text and the equality C# writes for a record take its members', and a tuple's its parts', and a list one holds
    /// is compared as the object it is.</summary>
    [Theory]
    [InlineData("return new Text($\"{_drawing}\");", true)]
    [InlineData("return new Text(_drawing == new Drawing(new Shape(\"c\"), []) ? \"same\" : \"other\");", true)]
    [InlineData("return new Text($\"{new[] { (1, _drawing!.Main) }.Distinct().Count()}\");", true)]
    [InlineData("return new Text(_drawing?.Main.Name ?? \"\");", false)]
    [InlineData("return new Text(new Kept(_drawing!.Others) == new Kept([]) ? \"same\" : \"other\");", false)]
    public void WhatHoldsOne_IsComparedAndWrittenWithIt(string build, bool isRefused) =>
        Refused("Drawing? _drawing;", "_drawing = new Drawing(new Circle(2), []);", build, Records + "public record Drawing(Shape Main, List<Shape> Others); public record Kept(List<Shape> Shapes);")
            .Should().HaveCount(isRefused ? 1 : 0);

    /// <summary>A record that holds itself, straight or with a longer argument each time, is followed as far as its state is.</summary>
    [Theory]
    [InlineData("public record Node(string Name, Node? Next);", "Node")]
    [InlineData("public record Node<T>(string Name, Node<List<T>>? Next);", "Node<int>")]
    public void OneThatHoldsItself_IsReadToAnEnd(string types, string type) =>
        Refused($"{type}? _node;", $"_node = new {type}(\"a\", null);", "return new Text($\"{_node} {_node == null}\");", types).Should().BeEmpty();

    /// <summary>A Server Action says what it answers with, and nothing of which.</summary>
    [Theory]
    [InlineData("Shape", "Found()", true)]
    [InlineData("List<Shape>", "[Found()]", true)]
    [InlineData("Circle", "new Circle(2)", false)]
    [InlineData("Shape", "new Shape(\"a\")", false)]
    public void AnActionThatAnswersWithOne_IsRefused(string answer, string value, bool isRefused)
    {
        var asked = answer.StartsWith("List", System.StringComparison.Ordinal) ? "found[0].Area()" : "found.Area()";
        var errors = Refused($"string _area = \"\"; private static Shape Found() => new Circle(2); [ServerAction] public Task<{answer}> Load() => Task.FromResult<{answer}>({value}); private async Task Show() {{ var found = await Load(); _area = $\"{{{asked}}}\"; }}",
            "_team = \"core\";", "return new Pressable(new Text(_area), () => _ = Show());");

        if (isRefused) errors.Should().ContainSingle().Which.Should().Contain($"'Load' answers with what the browser cannot make again: {NothingSays}");
        else errors.Should().BeEmpty();
    }
}
