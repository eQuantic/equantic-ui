using eQuantic.UI.Design;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A content the author wrote as a string, a button's label among them (#2623).
/// <para>
/// The parameter is declared as a node, and C# converts the string to one. The inspector left every parameter of that
/// type out, by its type alone, so the most ordinary edit there is could neither be seen nor made in the property panel.
/// What is WRITTEN decides now: a string is a value, and anything that builds a node is still the canvas's.
/// </para>
/// </summary>
public sealed class AContentWrittenAsAStringTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-content-" + Guid.NewGuid().ToString("N"));
    private readonly string _probe;
    private readonly DesignSession _session = Sessions.AnyPath();

    private const string Source = """
        using eQuantic.UI.Primitives;
        using static eQuantic.UI.Components.UI;
        using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

        [Page("/probe")]
        public sealed class Probe : StatefulComponent
        {
            private bool _busy;

            public override VisualNode Build(ComponentContext context)
            {
                string? maybe = _busy ? "Wait" : null;
                return Column(gap: Space.S2, children: [
                    Button("Add"),
                    Button(leading: "+", child: "Named"),
                    Button($"Add {1}"),
                    Button("Add" + " one"),
                    Button(_busy ? "Saving" : "Save"),
                    Button(Labels.Remove),
                    Button(maybe!),
                    Button(Text("Built")),
                    Button(_busy ? "Mixed" : Text("Mixed")),
                    Button("With nothing", leading: null),
                    new Banner { Note = "Written", Badge = Text("Built") },
                    new Panel(new Entry { Title = "Entry", Detail = Text("Built") }),
                ]);
            }
        }

        public static class Labels
        {
            public const string Remove = "Remove";
            public const string Restore = "Restore";
        }

        public sealed class Banner : StatelessComponent
        {
            public VisualNode? Note { get; init; }
            public VisualNode? Badge { get; init; }
            public VisualNode? Footer { get; init; }
            public VisualNode[] Extras { get; init; } = [];
            public override VisualNode Build(ComponentContext context) => Text("");
        }

        public sealed record Entry
        {
            public VisualNode? Title { get; init; }
            public VisualNode? Detail { get; init; }
        }

        public sealed class Panel(Entry entry) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => entry.Title ?? Text("");
        }
        """;

    public AContentWrittenAsAStringTests()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "Screens"));
        _probe = Path.Combine(_directory, "Screens", "Probe.cs");
        File.WriteAllText(_probe, Source);
        File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");

        _session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void AButtonsLabel_IsAStringThePanelMayChange()
    {
        var child = Inspect("Button(\"Add\")").Single(property => property.Name == "child");

        child.Type.Should().Be("string", "the panel offers a text box for it, and quotes what is typed");
        child.Value.Should().Be("\"Add\"");
        child.Kind.Should().Be("argument");
        child.Editable.Should().BeTrue();
    }

    [Fact]
    public void SettingAButtonsLabel_WritesTheNewString_AndTheNextInspectReadsIt()
    {
        var edit = _session.SetProperty(_probe, Source, OriginOf("Button(\"Add\")"), "child", "\"Create\"");

        edit.Applied.Should().BeTrue(edit.Reason);
        var after = Apply(Source, edit);
        after.Should().Be(Source.Replace("Button(\"Add\")", "Button(\"Create\")", StringComparison.Ordinal));
        _session.Inspect(_probe, after, edit.Origin!)!.Properties
            .Single(property => property.Name == "child").Value.Should().Be("\"Create\"");
    }

    /// <summary>Every expression whose own type is a string, however it is written.</summary>
    [Theory]
    [InlineData("Button(leading: \"+\", child: \"Named\")", "\"Named\"")]
    [InlineData("Button($\"Add {1}\")", "$\"Add {1}\"")]
    [InlineData("Button(\"Add\" + \" one\")", "\"Add\" + \" one\"")]
    [InlineData("Button(_busy ? \"Saving\" : \"Save\")", "_busy ? \"Saving\" : \"Save\"")]
    [InlineData("Button(Labels.Remove)", "Labels.Remove")]
    [InlineData("Button(maybe!)", "maybe!")]
    public void AnyExpressionOfTypeString_IsAnsweredAsItIsWritten(string construction, string written)
    {
        var child = Inspect(construction).Single(property => property.Name == "child");

        child.Type.Should().Be("string");
        child.Value.Should().Be(written);
    }

    /// <summary>The rule is the parameter's, not a button's label: another content of the same call follows it.</summary>
    [Fact]
    public void ALeadingWrittenAsAString_IsAnsweredToo()
    {
        Inspect("Button(leading: \"+\", child: \"Named\")")
            .Single(property => property.Name == "leading").Value.Should().Be("\"+\"");
    }

    /// <summary>A constant's siblings are offered, as they are for any other string written as one.</summary>
    [Fact]
    public void ALabelNamedByAConstant_OffersItsSiblings()
    {
        Inspect("Button(Labels.Remove)").Single(property => property.Name == "child")
            .Options.Should().Equal("Labels.Remove", "Labels.Restore");
    }

    /// <summary>
    /// What builds a node stays on the canvas, a choice between a string and a node included, and so does a content
    /// written as null or not written at all: nothing there says that the author would put a word in it.
    /// </summary>
    [Theory]
    [InlineData("Button(Text(\"Built\"))", "child")]
    [InlineData("Button(_busy ? \"Mixed\" : Text(\"Mixed\"))", "child")]
    [InlineData("Button(\"With nothing\", leading: null)", "leading")]
    [InlineData("Button(\"Add\")", "leading")]
    public void AContentThatIsNoString_IsStillLeftOut(string construction, string name)
    {
        var names = Inspect(construction).Select(property => property.Name).ToList();

        names.Should().NotContain(name);
        names.Should().Contain("variant", "the values beside it are there");
    }

    /// <summary>A content set in an initializer follows the same rule as one passed as an argument.</summary>
    [Fact]
    public void AMemberOfAnInitializer_WrittenAsAString_IsAnswered_AndTheOthersAreNot()
    {
        var properties = Inspect("new Banner { Note = \"Written\", Badge = Text(\"Built\") }");

        var note = properties.Single(property => property.Name == "Note");
        (note.Type, note.Value, note.Kind).Should().Be(("string", "\"Written\"", "initializer"));
        properties.Should().NotContain(property => property.Name == "Badge" || property.Name == "Footer");
    }

    /// <summary>And so does a content of a value the call carries, which the panel shows one level down.</summary>
    [Fact]
    public void AMemberOfAValue_WrittenAsAString_IsAnswered_AndCanBeSet()
    {
        const string construction = "new Panel(new Entry { Title = \"Entry\", Detail = Text(\"Built\") })";

        var members = Inspect(construction).Single(property => property.Name == "entry").Members!;
        members.Single(member => member.Name == "Title").Type.Should().Be("string");
        members.Should().NotContain(member => member.Name == "Detail");

        var edit = _session.SetProperty(_probe, Source, OriginOf(construction), "entry.Title", "\"Renamed\"");
        edit.Applied.Should().BeTrue(edit.Reason);
        Apply(Source, edit).Should().Contain("new Entry { Title = \"Renamed\", Detail = Text(\"Built\") }");
    }

    /// <summary>The buffer is read while it is being typed: a string where C# takes a list of nodes is an error in the
    /// file, and no text the panel could write there would be right.</summary>
    [Fact]
    public void AStringWrittenWhereNoneIsTaken_IsNotOffered()
    {
        var broken = Source.Replace("Note = \"Written\"", "Extras = \"Wrong\"", StringComparison.Ordinal);

        Inspect("new Banner { Extras = \"Wrong\", Badge = Text(\"Built\") }", broken)
            .Should().NotContain(property => property.Name == "Extras");
    }

    private NodeProperty[] Inspect(string construction, string text = Source)
    {
        var result = _session.Inspect(_probe, text, OriginOf(construction, text));
        result.Should().NotBeNull();
        return result!.Properties;
    }

    /// <summary>Zero-based, like the stamp and like the editor.</summary>
    private string OriginOf(string fragment, string text = Source)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var line = Array.FindIndex(lines, l => l.Contains(fragment, StringComparison.Ordinal));
        line.Should().BeGreaterThanOrEqualTo(0, $"the probe should contain '{fragment}'");
        var column = lines[line].IndexOf(fragment, StringComparison.Ordinal);
        return $"{_probe}|{line}:{column}|{line}:{column + fragment.Length}";
    }

    /// <summary>The edit applied to the text the way the editor applies it.</summary>
    private static string Apply(string text, EditResult edit)
    {
        var source = Microsoft.CodeAnalysis.Text.SourceText.From(text);
        var start = source.Lines[edit.StartLine].Start + edit.StartColumn;
        var end = source.Lines[edit.EndLine].Start + edit.EndColumn;
        return source.Replace(Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(start, end), edit.NewText).ToString();
    }
}
