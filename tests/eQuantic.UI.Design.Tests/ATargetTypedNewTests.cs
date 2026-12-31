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
                Column page = new Column(gap: Space.S2, width: SizeValue.Fill);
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

    /// <summary>Lists that say four types, one of them the type of what stands in the first, one that takes its type from what it
    /// holds, one whose type argument is not what it holds, and one read from a span.</summary>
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
                    new Keyed(gap: 7, children: []),
                    Spanned(gap: 8, children: []),
                ]);

                private static VisualNode Inferred<T>(float gap, IReadOnlyList<T> children) where T : VisualNode => new Of<T>(gap, children);

                private static VisualNode Spanned(float gap, System.ReadOnlySpan<Odd.Meter> children) => new Of<Odd.Meter>(gap, children.ToArray());

                private static VisualNode Pair<T>(T first, T second) where T : VisualNode => new Of<T>(0, [first, second]);

                private static VisualNode Like<T>(T sample, Cell<T> cell) => cell;
            }

            public sealed class Cell<T>(int number) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Text($"{number}", TypeRole.BodyM);
            }

            public sealed class By<TKey> : List<Odd.Base>;

            public sealed class Keyed(float gap = 0, By<Odd.Meter>? children = null) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Column(gap: gap, children: [.. children ?? []]);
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

            public sealed class Duo(Meter? one = null, Base? two = null) : Base(0);
        }

        namespace Odd.Narrow
        {
            public sealed class Base(float level) : Odd.Base(level);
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
    [InlineData("bare = new Row(", "AlignSelf", "CrossAlign.Center")]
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
    /// that says another gets the type with it, by the name the file reads there: a base's, a layout's, one whose type argument
    /// is not what it holds, or, refused as one that names its type is, a list it does not belong in.</summary>
    [Theory]
    [InlineData("new Of<Odd.Meter>(gap: 1", "new(0.4f)")]
    [InlineData("new Of<Odd.Meter?>(gap: 2", "new(0.4f)")]
    [InlineData("new Of<Odd.Base>(gap: 3", "new Odd.Meter(0.4f)")]
    [InlineData("new Of<Odd.Gauge>(gap: 4", null)]
    [InlineData("Row(gap: 5", "new Odd.Meter(0.4f)")]
    [InlineData("Inferred(gap: 6", "new(0.4f)")]
    [InlineData("new Keyed(gap: 7", "new Odd.Meter(0.4f)")]
    [InlineData("Spanned(gap: 8", "new(0.4f)")]
    public void MovedIntoAnotherList_ItKeepsItsType(string into, string? written)
    {
        const string Moved = "new Odd.Meter(0.4f)";
        var left = Lists.Replace(Moved, "new(0.4f)");
        Errors(left).Should().BeEmpty();

        var named = _session.MoveAcross(_probe, Lists, OriginOf(Lists, Moved), OriginOf(Lists, into), 0);
        var edit = _session.MoveAcross(_probe, left, OriginOf(left, "new(0.4f)"), OriginOf(left, into), 0);

        edit.Applied.Should().Be(written is not null, edit.Reason);
        named.Applied.Should().Be(edit.Applied, named.Reason);
        if (written is null)
        {
            edit.Reason.Should().Contain("'Odd.Meter' to 'Odd.Gauge'").And.Be(named.Reason);
            return;
        }

        var after = Apply(left, edit);
        after.Replace(Moved, "new(0.4f)").Should().Be(Apply(Lists, named).Replace(Moved, "new(0.4f)"), "the rest of the page is the same");
        after[after.IndexOf(into, StringComparison.Ordinal)..].Should().Contain(written);
        TypeAt(after, edit.Origin!).Should().Be("Odd.Meter");
    }

    /// <summary>The type goes with it by a name that C# reads as that type and no other: a component's own where a factory has it
    /// too, one of the vocabulary's where a namespace of the app's holds the word that begins its own, and the whole one where a
    /// shorter is another component's.</summary>
    [Theory]
    [InlineData("App", "Box", "new(child: null)", "new Box(child: null)", "eQuantic.UI.Primitives.Box")]
    [InlineData("Contoso.eQuantic.Pages", "Box", "new(child: null)", "new Box(child: null)", "eQuantic.UI.Primitives.Box")]
    [InlineData("App", "Badge", "new(count: 4)", "new Badge(count: 4)", "eQuantic.UI.Components.Badge")]
    [InlineData("App", "global::Odd.Meter", "new(0.4f)", "new global::Odd.Meter(0.4f)", "Odd.Meter")]
    [InlineData("App", "Meter", "new(0.4f)", "new Meter(0.4f)", "App.Meter")]
    [InlineData("App", "Cell<string?>", "new(4)", "new Cell<string?>(4)", "App.Cell<string?>")]
    [InlineData("App", "global::Odd.Cell<string?>", "new(4)", "new global::Odd.Cell<string?>(4)", "Odd.Cell<string?>")]
    [InlineData("App", "Holder.Inner", "new(4)", "new Holder.Inner(4)", "App.Holder.Inner")]
    public void MovedIntoAnotherList_ItsTypeIsNamedAsTheFileReadsIt(string space, string type, string moved, string written, string component)
    {
        var text = $$"""
            using System.Collections.Generic;
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;
            using static eQuantic.UI.Components.UI;
            using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

            namespace {{space}}
            {
                [Page("/names")]
                public sealed class Probe : StatefulComponent
                {
                    public override VisualNode Build(ComponentContext context) => Column(children: [
                        new Of<{{type}}>(children: [{{moved}}]),
                        Row(gap: 5, children: []),
                    ]);
                }

                public sealed class Of<T>(IReadOnlyList<T>? children = null) : StatelessComponent where T : VisualNode
                {
                    public override VisualNode Build(ComponentContext context) => Column(children: [.. children ?? []]);
                }

                public sealed class Meter(float level) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Text($"{level}", TypeRole.BodyM);
                }

                public sealed class Cell<T>(int number) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Text($"{number}", TypeRole.BodyM);
                }

                public sealed class Holder
                {
                    public sealed class Inner(int number) : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => Text($"{number}", TypeRole.BodyM);
                    }
                }
            }

            namespace {{space}}.Odd
            {
                public sealed class Meter(float other) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Text($"{other}", TypeRole.BodyM);
                }
            }

            namespace Odd
            {
                public sealed class Meter(float level) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Text($"{level}", TypeRole.BodyM);
                }

                public sealed class Cell<T>(int number) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Text($"{number}", TypeRole.BodyM);
                }
            }
            """;
        Errors(text).Should().BeEmpty();

        var edit = _session.MoveAcross(_probe, text, OriginOf(text, moved), OriginOf(text, "Row(gap: 5"), 0);

        edit.Applied.Should().BeTrue(edit.Reason);
        var after = Apply(text, edit);
        after.Should().Contain($"Row(gap: 5, children: [{written}])");
        TypeAt(after, edit.Origin!).Should().Be(component);
    }

    /// <summary>What a list infers its type from is all it holds, and what a constructor is chosen by is all it is given, so an
    /// edit beside a <c>new(…)</c> can make it another component. Each one that would is refused, by the name to write.</summary>
    [Fact]
    public void AnEditBesideIt_ThatWouldMakeItAnotherComponent_IsRefused()
    {
        var narrow = Lists.Replace("new Odd.Meter(0.9f)", "new(0.9f)");
        Refused(narrow, "new Odd.Meter(0.9f)", "a Odd.Meter, into a Odd.Base", text => _session.MoveAcross(_probe, text, OriginOf(text, "new Odd.Base(0.6f)"), OriginOf(text, "Inferred(gap: 6"), 0));
        Refused(narrow, "new Odd.Meter(0.9f)", "a Odd.Meter, into a Odd.Base", text => _session.InsertChild(_probe, text, OriginOf(text, "Inferred(gap: 6"), 0, "new Odd.Base(1f)"));

        var first = Lists.Replace("new Odd.Meter(0.8f)", "new(0.8f)");
        Refused(first, "new Odd.Meter(0.8f)", "a Odd.Meter, into a Odd.Base", text => _session.InsertChild(_probe, text, OriginOf(text, "Inferred(gap: 6"), 0, "new Odd.Base(1f)"));

        var wide = narrow.Replace("[new Odd.Meter(0.8f), ", "[new Odd.Base(0.7f), new Odd.Meter(0.8f), ");
        Refused(wide, "new Odd.Base(0.9f)", "a Odd.Base, into a Odd.Meter", text => _session.RemoveChild(_probe, text, OriginOf(text, "new Odd.Base(0.7f)")));
        Refused(wide, "new Odd.Base(0.9f)", "a Odd.Base, into a Odd.Meter", text => _session.RemoveAt(_probe, text, OriginOf(text, "Inferred(gap: 6"), "children", 0));
        Refused(wide, "new Odd.Base(0.9f)", "a Odd.Base, into a Odd.Meter", text => _session.MoveAcross(_probe, text, OriginOf(text, "new Odd.Base(0.7f)"), OriginOf(text, "Row(gap: 5"), 0));
        Refused(wide, "new Odd.Base(0.9f)", "a Odd.Base, into a Odd.Meter", text => _session.MoveAcross(_probe, text, OriginOf(text, "new Odd.Base(0.7f)"), OriginOf(text, "new Keyed(gap: 7"), 0));

        var called = narrow.Replace("new Odd.Meter(0.8f), new(0.9f)", "new Odd.Narrow.Base(0.8f), new(0.9f)");
        Refused(called, "new Odd.Narrow.Base(0.9f)", "a Odd.Narrow.Base, into a Odd.Base", text => _session.InsertChild(_probe, text, OriginOf(text, "Inferred(gap: 6"), 0, "new Odd.Base(1f)"));

        var paired = narrow.Replace("Row(gap: 5, children: [])", "Pair(first: new Odd.Base(0.1f), second: new(0.2f))");
        Refused(paired, "new Odd.Base(0.2f)", "a Odd.Base, into a Odd.Meter", text => _session.SetProperty(_probe, text, OriginOf(text, "Pair(first"), "first", "new Odd.Meter(0.3f)"));
    }

    /// <summary>A move carries what the element holds, and a call in it can mean another method in the component it goes to, so
    /// a <c>new(…)</c> handed to one is read there too. In the component it leaves, every call means what it meant.</summary>
    [Fact]
    public void OneInsideWhatIsMoved_IsReadInItsNewPlace()
    {
        const string Lines = "Row(gap: 10, children: [Held(new(0.1f)), Line(new(0.2f))])";
        var text = Lists.Replace("Row(gap: 5, children: [])", $"Row(gap: 5, children: [{Lines}])")
            .Replace("private static VisualNode Inferred<T>", """
                private static VisualNode Held(Odd.Meter meter) => meter;

                private static VisualNode Line(Odd.Meter meter) => meter;

                private static VisualNode Inferred<T>
                """)
            .Replace("public sealed class Cell<T>", """
                public sealed class Second : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Row(gap: 9, children: []);

                    private static VisualNode Held(Odd.Meter meter) => meter;

                    private static VisualNode Line(Odd.Gauge gauge) => gauge;
                }

                public sealed class Cell<T>
                """);
        Errors(text).Should().BeEmpty();

        var away = _session.MoveAcross(_probe, text, OriginOf(text, "Row(gap: 10"), OriginOf(text, "Row(gap: 9"), 0);
        away.Applied.Should().BeFalse();
        away.Reason.Should().Contain("turn new(0.2f), which is a Odd.Meter, into a Odd.Gauge").And.Contain("new Odd.Meter(");

        var home = _session.MoveAcross(_probe, text, OriginOf(text, "Row(gap: 10"), OriginOf(text, "Column(children"), 0);
        home.Applied.Should().BeTrue(home.Reason);
        Apply(text, home).Should().Contain(Lines);
    }

    /// <summary>Each of them is compared with itself, whatever else the page holds and whether the one that is moved is named on
    /// its way.</summary>
    [Fact]
    public void OnesInsideOneThatIsNamed_AreWhatTheyWere()
    {
        var text = Lists.Replace("Row(gap: 5, children: [])", "new Of<Odd.Duo>(gap: 5, children: [new(one: new(0.1f), two: new(0.2f))])")
            .Replace("new Odd.Meter(0.9f)", "new(0.9f)");
        Errors(text).Should().BeEmpty();

        var edit = _session.MoveAcross(_probe, text, OriginOf(text, "new(one:"), OriginOf(text, "new Keyed(gap: 7"), 0);

        edit.Applied.Should().BeTrue(edit.Reason);
        Apply(text, edit).Should().Contain("new Keyed(gap: 7, children: [new Odd.Duo(one: new(0.1f), two: new(0.2f))])");
    }

    /// <summary>In a list C# reads no type for, a <c>new(…)</c> is no component yet, so the edit that repairs the list is not
    /// refused for what it makes of it, and one taken out of the list goes as it is written.</summary>
    [Fact]
    public void AListThatDoesNotCompile_IsRepaired()
    {
        foreach (var wrong in new[] { "new Odd.Gauge(2f)", "new Odd.Meterr(2f)" })
        {
            var text = Lists.Replace("new Odd.Meter(0.9f)]", $"new(0.9f), {wrong}]");
            Errors(text).Should().NotBeEmpty();

            foreach (var edit in new[]
                     {
                         _session.RemoveChild(_probe, text, OriginOf(text, wrong)),
                         _session.MoveAcross(_probe, text, OriginOf(text, wrong), OriginOf(text, "Row(gap: 5"), 0),
                     })
            {
                edit.Applied.Should().BeTrue(edit.Reason);
                Apply(text, edit).Should().Contain("[new Odd.Meter(0.8f), new(0.9f)]");
            }

            var taken = _session.MoveAcross(_probe, text, OriginOf(text, "new(0.9f)"), OriginOf(text, "new Of<Odd.Meter>(gap: 1"), 0);
            taken.Applied.Should().BeTrue(taken.Reason);
            TypeAt(Apply(text, taken), taken.Origin!).Should().Be("Odd.Meter");
        }
    }

    /// <summary>The page is one a person can have, the edit is refused for what it would do to the <c>new(…)</c>, and the same
    /// edit of the page that names the type is applied.</summary>
    private void Refused(string text, string named, string turned, Func<string, EditResult> asked)
    {
        Errors(text).Should().BeEmpty();
        var left = named.Replace(named[..named.IndexOf('(')], "new");
        text.Should().Contain(left);

        var edit = asked(text);

        edit.Applied.Should().BeFalse();
        edit.Reason.Should().Contain(turned).And.Contain(named[..(named.IndexOf('(') + 1)]);
        asked(text.Replace(left, named)).Applied.Should().BeTrue("the type is written");
    }

    /// <summary>An edit beside a <c>new(…)</c> that leaves it the component it was is applied, wherever in the file it stands and
    /// whatever its generic is of. One the edit itself writes over is the edit's to change, and a value's type follows what the
    /// edit wrote, as it does where the value is read from a variable.</summary>
    [Fact]
    public void AnEditBesideIt_ThatLeavesItsType_IsApplied()
    {
        var text = Lists.Replace("new Odd.Meter(0.9f)", "new(0.9f)").Replace("new Odd.Meter(0.5f)", "new(0.5f)")
            .Replace("Row(gap: 5, children: [])", "Like(sample: 1, cell: new(3)), Sized(of: new SizeF(1, 1), others: [new(2, 2)])")
            .Replace("private static VisualNode Like<T>", "private static VisualNode Sized<T>(T of, IReadOnlyList<T> others) => Gap(others.Count);\n\n        private static VisualNode Like<T>")
            .Replace("using System.Collections.Generic;", "using System.Collections.Generic;\nusing System.Drawing;");
        Errors(text).Should().BeEmpty();
        var over = text.Replace("sample: 1", "sample: new Odd.Duo(one: new(0.3f))");
        Errors(over).Should().BeEmpty();

        foreach (var edit in new[]
                 {
                     _session.InsertChild(_probe, text, OriginOf(text, "Inferred(gap: 6"), 0, "new Odd.Meter(1f)"),
                     _session.RemoveChild(_probe, text, OriginOf(text, "new Odd.Meter(0.4f)")),
                     _session.SetProperty(_probe, text, OriginOf(text, "Like(sample"), "sample", "\"one\""),
                     _session.SetProperty(_probe, text, OriginOf(text, "Sized(of"), "of", "new PointF(1, 1)"),
                     _session.SetProperty(_probe, over, OriginOf(over, "Like(sample"), "sample", "new Odd.Duo(two: new(0.3f))"),
                 })
            edit.Applied.Should().BeTrue(edit.Reason);
    }

    private string TypeAt(string text, string origin) => _session.Open(_probe, text, origin) is { Construction: { } written } document
        ? Microsoft.CodeAnalysis.ModelExtensions.GetTypeInfo(document.Model, written).Type!.ToDisplayString()
        : throw new Xunit.Sdk.XunitException("the host resolved nothing there");

    private IEnumerable<string> Errors(string text) =>
        _session.Diagnose(_probe, text).Where(mark => mark.IsError).Select(mark => $"{mark.Code} {mark.Message}");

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
    /// it answers. So is an app's own class that has the vocabulary's word for its name and is no component, whatever namespace it
    /// is in: it is no page either.</summary>
    [Fact]
    public void ANativeFrame_IsDrawn_WhereATypeHasNoName()
    {
        const string Page = """
            using System.Collections.Generic;
            using System.Linq;
            using eQuantic.UI.Primitives;
            using static eQuantic.UI.Components.UI;

            public sealed class Leaf : Acme.eQuantic.UI.Primitives.VisualNode;

            [Page("/unnamed")]
            public sealed class Probe : eQuantic.UI.Primitives.StatefulComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    Acme.eQuantic.UI.Primitives.VisualNode other = new();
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

            namespace Acme.eQuantic.UI.Primitives
            {
                public class VisualNode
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
