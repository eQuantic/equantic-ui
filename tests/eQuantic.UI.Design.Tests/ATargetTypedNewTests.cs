using System.Text.Json;
using eQuantic.UI.Design;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A component written <c>new(…)</c>, its type said by what it is assigned to or handed to, is inspected and edited as one
/// written <c>new Type(…)</c> is (#3259). The compiler stamps both, so a click reaches the host from either, and the host
/// knew the second alone: the panel stayed empty, or described the component around the one that was clicked.
/// <para>
/// Every case is asked of ONE page written twice, which differ in that word and in nothing else, so what the engine does
/// with <c>new Type(…)</c> is what it has to do with <c>new(…)</c>.
/// </para>
/// </summary>
public sealed class ATargetTypedNewTests : IDisposable
{
    private const string Named = """
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;
        using static eQuantic.UI.Components.UI;
        using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

        [Page("/probe")]
        public sealed class Probe : StatefulComponent
        {
            private readonly Meter _meter = new Meter(0.1f) { Bookmark = "field" };

            private static Meter Made() => new Meter(0.2f);

            public override VisualNode Build(ComponentContext context)
            {
                Box box = new Box(style: new BoxStyle() { Padding = EdgeInsets.All(Space.S2) }, child: _meter) { Bookmark = "box" };
                Box plain = new Box(style: new BoxStyle());
                Meter late;
                late = new Meter(0.3f);
                Row bare = new Row();
                Meters meters = new Meters(gap: Space.S2, children: [
                    new Meter(0.4f),
                    new Meter(0.5f, quiet: true),
                    new Meter(0.6f),
                ]);
                Column page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
                page.Add(box);
                page.Add(plain);
                page.Add(late);
                page.Add(bare);
                page.Add(meters);
                page.Add(Made());
                page.Add(Held(new Meter(0.7f)));
                page.Add(Stack(children: [(Meters)new Meters(children: [new Meter(0.8f)])]));
                return page;
            }

            private static Box Held(Meter inside) => new Box(child: inside);
        }

        public sealed class Meter : StatelessComponent
        {
            public Meter(float level, bool quiet = false)
            {
                Level = level;
                Quiet = quiet;
            }

            public float Level { get; }

            public bool Quiet { get; }

            public override VisualNode Build(ComponentContext context) => Text($"{Level}", TypeRole.BodyM);
        }

        public sealed class Meters : StatelessComponent
        {
            private readonly IReadOnlyList<Meter> _children;
            private readonly float _gap;

            public Meters(float gap = 0, IReadOnlyList<Meter>? children = null)
            {
                _gap = gap;
                _children = children ?? [];
            }

            public override VisualNode Build(ComponentContext context) => Column(gap: _gap, children: [.. _children]);
        }
        """;

    /// <summary>Lists that say four types, one of them the type of what stands in the first, and one that takes its type from
    /// what it holds.</summary>
    private const string Lists = """
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;
        using static eQuantic.UI.Components.UI;
        using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

        namespace App
        {
            [Page("/lists")]
            public sealed class Probe : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => Column(children: [
                    new Of<Odd.Meter?>(children: [
                        new Odd.Meter(0.4f), // the first
                        new Odd.Meter(0.5f),
                    ]),
                    new Of<Odd.Meter>(gap: 1, children: []),
                    new Of<Odd.Meter?>(gap: 2, children: []),
                    new Of<Odd.Base>(gap: 3, children: [new Odd.Base(0.6f)]),
                    new Of<Odd.Gauge>(gap: 4, children: [new Odd.Gauge(0.7f)]),
                    Row(gap: 5, children: []),
                    Inferred(gap: 6, children: [new Odd.Meter(0.8f), new Odd.Meter(0.9f)]),
                ]);

                private static VisualNode Inferred<T>(float gap, IReadOnlyList<T> children) where T : VisualNode => new Of<T>(gap, children);
            }

            public sealed class Of<T> : StatelessComponent where T : VisualNode?
            {
                private readonly IReadOnlyList<T> _children;
                private readonly float _gap;

                public Of(float gap = 0, IReadOnlyList<T>? children = null)
                {
                    _gap = gap;
                    _children = children ?? [];
                }

                public override VisualNode Build(ComponentContext context) => Column(gap: _gap, children: [.. _children]);
            }
        }

        namespace Odd
        {
            public class Base(float level) : StatelessComponent
            {
                public float Level { get; } = level;

                public override VisualNode Build(ComponentContext context) => Text($"{Level}", TypeRole.BodyM);
            }

            public sealed class Meter(float level) : Base(level);

            public sealed class Gauge(float level) : Base(level);
        }
        """;

    private static readonly string[] Types = ["Meters", "Meter", "BoxStyle", "Box", "Row", "Column"];

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-implicit-" + Guid.NewGuid().ToString("N"));
    private readonly string _probe;
    private readonly DesignSession _session = Sessions.AnyPath();

    public ATargetTypedNewTests()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "Screens"));
        _probe = Path.Combine(_directory, "Screens", "Probe.cs");
        File.WriteAllText(_probe, Implicit(Named));
        File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");

        _session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    /// <summary>The page as it reads with every <c>new Type(</c> written <c>new(</c>.</summary>
    private static string Implicit(string text) => Types.Aggregate(text, (written, type) => written.Replace($"new {type}(", "new("));

    /// <summary>The origin of the construction that starts at <paramref name="fragment"/>, which the parser measures: zero-based,
    /// like the stamp and the editor.</summary>
    private string OriginOf(string text, string fragment)
    {
        var at = text.IndexOf(fragment, StringComparison.Ordinal);
        at.Should().BeGreaterThanOrEqualTo(0, $"the page should contain '{fragment}'");
        var start = at + Math.Max(0, fragment.IndexOf("new", StringComparison.Ordinal));
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(text);
        var written = tree.GetRoot().DescendantNodes().First(node => node.SpanStart == start
            && node is (Microsoft.CodeAnalysis.CSharp.Syntax.BaseObjectCreationExpressionSyntax or Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax));
        var span = written.GetLocation().GetLineSpan();
        return $"{_probe}|{span.StartLinePosition.Line}:{span.StartLinePosition.Character}|{span.EndLinePosition.Line}:{span.EndLinePosition.Character}";
    }

    private static string Apply(string text, EditResult edit)
    {
        var source = Microsoft.CodeAnalysis.Text.SourceText.From(text);
        var start = source.Lines[edit.StartLine].Start + edit.StartColumn;
        var end = source.Lines[edit.EndLine].Start + edit.EndColumn;
        return source.Replace(Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(start, end), edit.NewText).ToString();
    }

    /// <summary>Wherever C# lets a type be left out: a field, a method's body, a local, an assignment, an element of a list and
    /// an argument. The component around the last two is one more construction, and is not the answer. The last row's list is a
    /// <c>new(…)</c>'s own, inside a <c>Stack</c>'s: its order is a place, and the one around it a depth.</summary>
    [Theory]
    [InlineData("_meter = new Meter(0.1f)", "Meter")]
    [InlineData("Made() => new Meter(0.2f)", "Meter")]
    [InlineData("box = new Box(", "Box")]
    [InlineData("late = new Meter(0.3f)", "Meter")]
    [InlineData("new Meter(0.5f, quiet: true)", "Meter")]
    [InlineData("Held(new Meter(0.7f))", "Meter")]
    [InlineData("meters = new Meters(", "Meters")]
    [InlineData("[new Meter(0.8f)]", "Meter")]
    public void IsInspected_AsOneThatNamesItsType(string fragment, string component)
    {
        var (named, left) = (Inspect(Named, fragment), Inspect(Implicit(Named), Implicit(fragment)));

        left.Component.Should().Be(component);
        left.Form.Should().Be("new");
        Implicit(JsonSerializer.Serialize(left)).Should().Be(Implicit(JsonSerializer.Serialize(named)), "the panel is told the same");
    }

    private InspectResult Inspect(string text, string fragment) =>
        _session.Inspect(_probe, text, OriginOf(text, fragment)) is { } answer ? answer
            : throw new Xunit.Sdk.XunitException($"the host resolved nothing for '{fragment}'");

    /// <summary>The value an argument carries is written the same two ways, and its members are rows of the panel.</summary>
    [Fact]
    public void TheMembersOfAValueWrittenThatWay_AreListed()
    {
        var style = Inspect(Implicit(Named), "box = new(").Properties.Single(property => property.Name == "style");

        style.Members.Should().NotBeNull();
        style.Members!.Single(member => member.Name == "Padding").Value.Should().Be("EdgeInsets.All(Space.S2)");
    }

    /// <summary>Each edit the panel and the canvas ask for, by the shape it finds: a written argument, one to add before the
    /// list, after another and to an empty list, a member of the initializer, one more of it and the first of one, and the
    /// same of the value an argument carries.</summary>
    [Theory]
    [InlineData("_meter = new Meter(0.1f)", "level", "0.9f")]
    [InlineData("_meter = new Meter(0.1f)", "quiet", "true")]
    [InlineData("_meter = new Meter(0.1f)", "Bookmark", "\"other\"")]
    [InlineData("_meter = new Meter(0.1f)", "GridSpan", "2")]
    [InlineData("late = new Meter(0.3f)", "GridSpan", "2")]
    [InlineData("bare = new Row(", "gap", "Space.S3")]
    [InlineData("bare = new Row(", "Width", "SizeValue.Fill")]
    [InlineData("new Meter(0.5f, quiet: true)", "quiet", "false")]
    [InlineData("Held(new Meter(0.7f))", "quiet", "true")]
    [InlineData("box = new Box(", "style.Padding", "EdgeInsets.All(Space.S6)")]
    [InlineData("box = new Box(", "style.Background", "context.Theme.Surface")]
    [InlineData("plain = new Box(", "style.Background", "context.Theme.Surface")]
    public void IsEdited_AsOneThatNamesItsType(string fragment, string property, string value) =>
        TheSameEdit(fragment, (text, origin) => _session.SetProperty(_probe, text, origin, property, value));

    /// <summary>A member taken back out of the value an argument carries.</summary>
    [Fact]
    public void AMemberOfItsValue_IsUnset() =>
        TheSameEdit("box = new Box(", (text, origin) => _session.UnsetProperty(_probe, text, origin, "style.Padding"));

    /// <summary>What it holds and where it stands: a child put in, one taken out by its place, and the element itself moved,
    /// copied and removed.</summary>
    [Fact]
    public void ItsList_IsEdited_AsOneThatNamesItsType()
    {
        TheSameEdit("meters = new Meters(", (text, origin) => _session.InsertChild(_probe, text, origin, 1, "Made()"));
        TheSameEdit("meters = new Meters(", (text, origin) => _session.RemoveAt(_probe, text, origin, "children", 1));
        TheSameEdit("new Meter(0.5f, quiet: true)", (text, origin) => _session.MoveChild(_probe, text, origin, 1));
        TheSameEdit("new Meter(0.5f, quiet: true)", (text, origin) => _session.ReorderChild(_probe, text, origin, 0));
        TheSameEdit("new Meter(0.5f, quiet: true)", (text, origin) => _session.DuplicateChild(_probe, text, origin));
        TheSameEdit("new Meter(0.5f, quiet: true)", (text, origin) => _session.RemoveChild(_probe, text, origin));
    }

    /// <summary>Moved into another list, it is the component it was. A list that says its type takes it as it is written, and one
    /// that says another gets the type with it, by the name the file reads there: a base's, a layout's, or, refused as one
    /// that names its type is, a list it does not belong in.</summary>
    [Theory]
    [InlineData("new Of<Odd.Meter>(gap: 1", true, "new(0.4f)")]
    [InlineData("new Of<Odd.Meter?>(gap: 2", true, "new(0.4f)")]
    [InlineData("new Of<Odd.Base>(gap: 3", true, "new Odd.Meter(0.4f)")]
    [InlineData("new Of<Odd.Gauge>(gap: 4", false, "")]
    [InlineData("Row(gap: 5", true, "new Odd.Meter(0.4f)")]
    public void MovedIntoAnotherList_ItKeepsItsType(string into, bool taken, string written)
    {
        const string Moved = "new Odd.Meter(0.4f)";
        var left = Lists.Replace("new Odd.Meter(", "new(");

        var named = _session.MoveAcross(_probe, Lists, OriginOf(Lists, Moved), OriginOf(Lists, into), 0);
        var edit = _session.MoveAcross(_probe, left, OriginOf(left, "new(0.4f)"), OriginOf(left, into), 0);

        named.Applied.Should().Be(taken, named.Reason);
        edit.Applied.Should().Be(taken, edit.Reason);
        if (!taken) return;
        var after = Apply(left, edit);
        after.Replace(Moved, "new(0.4f)").Should().Be(Apply(Lists, named).Replace("new Odd.Meter(", "new("), "the rest of the page is the same");
        after[after.IndexOf(into, StringComparison.Ordinal)..].Should().Contain(written);
        _session.Inspect(_probe, after, edit.Origin!)!.Component.Should().Be("Meter");
    }

    /// <summary>A list that takes its type from what it holds has none once the last element that says one leaves: the edit is
    /// refused, with the compiler's own reason, and the page stays as it was.</summary>
    [Fact]
    public void TheOnlyElementThatSaysItsListsType_IsNotTakenOut()
    {
        var text = Lists.Replace("new Odd.Meter(0.9f)", "new(0.9f)");

        var edit = _session.RemoveChild(_probe, text, OriginOf(text, "new Odd.Meter(0.8f)"));

        edit.Applied.Should().BeFalse();
        edit.Reason.Should().Contain("CS0411");
    }

    /// <summary>The edit of the page that names its types, and the one of the page that leaves them out: the two documents they
    /// leave still differ in that word alone.</summary>
    private void TheSameEdit(string fragment, Func<string, string, EditResult> asked)
    {
        var (named, left) = (Named, Implicit(Named));
        var (first, second) = (asked(named, OriginOf(named, fragment)), asked(left, OriginOf(left, Implicit(fragment))));

        first.Applied.Should().BeTrue(first.Reason);
        second.Applied.Should().BeTrue(second.Reason);
        Apply(left, second).Should().Be(Implicit(Apply(named, first))).And.NotBe(left);
    }

    /// <summary>A native frame's node answers with the same origin the web canvas's does, so a component written that way is on
    /// the hit map, at the span of its own construction.</summary>
    [Fact]
    public void ANativeFrame_CarriesItsOrigin()
    {
        var text = Implicit(Named);

        var frame = _session.RenderNative(_probe, text, 390, 844, "comfortable");

        frame.Success.Should().BeTrue(frame.Reason);
        foreach (var fragment in new[] { "page = new(", "box = new(", "_meter = new(0.1f)", "Made() => new(0.2f)", "new(0.5f, quiet: true)" })
            frame.Nodes.Should().Contain(node => node.Origin == OriginOf(text, fragment), $"'{fragment}' built it");
    }

    /// <summary>A stamp says the type, and one with no name to say is left alone: the frame is drawn, and the component around
    /// it answers. So is an app's own class that has the vocabulary's word for its name and is no component.</summary>
    [Fact]
    public void ANativeFrame_IsDrawn_WhereATypeHasNoName()
    {
        const string Page = """
            using System.Collections.Generic;
            using System.Linq;
            using eQuantic.UI.Primitives;
            using static eQuantic.UI.Components.UI;

            [Page("/unnamed")]
            public sealed class Probe : eQuantic.UI.Primitives.StatefulComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    Odd.VisualNode other = new();
                    return Column(gap: other.Gap, children: [.. new[] { new { A = 1 } }.Select(row => Like(row, new(row.A))), Shadowed<string>.Made<int>()]);
                }

                private static Cell<T> Like<T>(T sample, Cell<T> cell) => cell;
            }

            public static class Shadowed<T>
            {
                private static readonly Cell<T> Held = new(7);

                private static Cell<T> Of() => Held;

            #pragma warning disable CS0693
                public static VisualNode Made<T>()
                {
                    var cell = Of();
                    cell = new(8);
                    return Column(children: [Held, cell]);
                }
            #pragma warning restore CS0693
            }

            public sealed class Cell<T>(int number) : eQuantic.UI.Primitives.StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Text($"{number}", TypeRole.BodyM);
            }

            namespace Odd
            {
                public sealed class VisualNode
                {
                    public float Gap => 3;
                }
            }
            """;

        var frame = _session.RenderNative(_probe, Page, 390, 844, "comfortable");

        frame.Success.Should().BeTrue(frame.Reason);
        frame.Nodes.Should().Contain(node => node.Origin == OriginOf(Page, "= new(7)")).And.NotContain(node => node.Origin == OriginOf(Page, "= new(8)"));
    }
}
