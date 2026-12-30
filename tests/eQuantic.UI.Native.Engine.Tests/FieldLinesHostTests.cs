using eQuantic.Console;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Components.UI;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The dashboard's <see cref="FieldLinesScreen"/> on Photon (#2836), compiled in from the sample: a field of several lines is
/// a field of one and the lines below its first. The browser holds the same places on the same screen
/// (<c>tests/e2e/tests/field-lines.spec.ts</c>). What is typed in one is
/// <see cref="EntryLinesTests"/>'s.
/// </summary>
public class FieldLinesHostTests
{
    private static PhotonHost Screen(Density density = Density.Comfortable, float typeScale = 1)
    {
        var settings = TestSettings.Light with { TypeScale = TypeScale.Proportional(typeScale) };
        var host = new PhotonHost(new FieldLinesScreen(), PhotonTheme.Instance, settings, 900, 1200)
        {
            Density = density,
            SmoothScroll = false,
        };
        Settle(host);
        return host;
    }

    private static void Settle(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    /// <summary>The field titled <paramref name="title"/>: the box that draws its border, its text's, and how thick the border
    /// drawn on it is, which a state of the field says and not its box. The node is the frame's, which the next one writes
    /// again.</summary>
    private static (Rect Box, Rect Text, float Border, LayoutNode Node) Field(PhotonHost host, string title)
    {
        var drawn = new DisplayListBuilder();
        host.RenderFrame(drawn);
        var field = Walk(host.LastFrame!.Root).Single(n => n.Source is TextInput { Title: Text { Content: var content } } && content == title);
        var box = Walk(field).First(n => n.Source is Box { Style.Border.IsNone: false });
        var border = drawn.Build().Commands.ToArray()
            .Where(c => c.Kind == DrawCommandKind.Border && c.Paint.Color.A > 0 && Near(c.Transform.TransformBounds(c.Shape.Rect), box.Bounds))
            .Max(c => c.Border!.Value.Widths.Top);
        return (box.Bounds, Walk(box).Single(n => n.Source is TextEntry).Bounds, border, box);
    }

    private static bool Near(Rect drawn, Rect box) =>
        Math.Abs(drawn.X - box.X) < 1 && Math.Abs(drawn.Y - box.Y) < 1
        && Math.Abs(drawn.Width - box.Width) < 2 && Math.Abs(drawn.Height - box.Height) < 2;

    /// <summary>How far below the top of <paramref name="box"/> the middle of <paramref name="beside"/> stands.</summary>
    private static float Middle(Rect box, Rect beside) => beside.Center.Y - box.Y;

    [Theory]
    [InlineData(Density.Comfortable, 1f)]
    [InlineData(Density.Compact, 1f)]
    [InlineData(Density.Comfortable, 1.3f)]
    public void TheBox_GrowsByItsLinesAndByNothingElse(Density density, float typeScale)
    {
        var host = Screen(density, typeScale);
        var one = Field(host, "Subject");
        foreach (var (title, lines) in new[] { ("Message", 4), ("Reply", 3), ("Notes", 2) })
        {
            var several = Field(host, title);
            var line = several.Text.Height / lines;
            line.Should().BeApproximately(one.Text.Height, 0.01f, "{0}'s lines are those of a field of one", title);
            several.Box.Height.Should().BeApproximately(one.Box.Height + (lines - 1) * line, 0.01f,
                "{0} is a field of one line and {1} lines more", title, lines - 1);
        }
    }

    [Theory]
    [InlineData(Density.Comfortable, 1f)]
    [InlineData(Density.Compact, 1f)]
    [InlineData(Density.Comfortable, 1.3f)]
    public void TheFirstLine_StandsWhereAFieldOfOneLineHasItsText_WithWhatIsBesideIt(Density density, float typeScale)
    {
        var host = Screen(density, typeScale);
        var one = Field(host, "Subject");
        var message = Field(host, "Message");
        var first = Middle(one.Box, one.Text);
        first.Should().BeApproximately(one.Box.Height / 2, 0.01f, "a field of one line centres its text");

        var line = message.Text.Height / 4;
        (message.Text.Y - message.Box.Y + line / 2).Should().BeApproximately(first, 0.01f, "the first line of the text");

        var beside = Walk(message.Node).Where(n => n.Source is Icon { } or IconButton { } or Text { Content: "To all:" }).ToList();
        beside.Should().HaveCountGreaterThanOrEqualTo(3, "the leading glyph, the prefix and the trailing button");
        foreach (var node in beside)
            Middle(message.Box, node.Bounds).Should().BeApproximately(first, 0.51f, "{0} is centred on the first line", node.Source.GetType().Name);
    }

    /// <summary>A small field at a large text size: its line leaves the thicker border no room inside the box.</summary>
    [Fact]
    public void TheFocus_MovesNothing_WhereTheLineIsAsTallAsTheField()
    {
        var settings = TestSettings.Light with { TypeScale = TypeScale.Proportional(1.3f) };
        var host = new PhotonHost(Column(children: [new TextInput("", _ => { }, "Note", size: SizeVariant.Medium, lines: 3), Text("Below")]),
            PhotonTheme.Instance, settings, 900, 600) { Density = Density.Compact, SmoothScroll = false };
        Settle(host);
        var before = Field(host, "Note");
        (before.Text.Height / 3).Should().BeGreaterThan(32 - 2 * 2, "the case is a line taller than the room inside the focus border");
        host.PressDown(before.Text.Center.X, before.Text.Center.Y);
        host.PressUp(before.Text.Center.X, before.Text.Center.Y);
        Settle(host);

        var after = Field(host, "Note");
        after.Border.Should().BeGreaterThan(before.Border, "the focus is drawn");
        after.Box.Should().Be(before.Box);
        after.Text.Should().Be(before.Text);
    }

    [Fact]
    public void TheFocus_MovesNothingInAFieldOfSeveralLines()
    {
        var host = Screen();
        var before = Field(host, "Message");
        var at = before.Text.Center;
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        Settle(host);

        var after = Field(host, "Message");
        after.Border.Should().BeGreaterThan(before.Border, "the focus is drawn");
        after.Box.Should().Be(before.Box);
        after.Text.Should().Be(before.Text, "the thicker border takes its extra from the padding");
    }

    /// <summary>One field on a page of its own, wearing <paramref name="style"/>.</summary>
    private static (Rect Box, Rect Text, float Border, LayoutNode Node) Styled(InputTheme style, int lines)
    {
        var host = new PhotonHost(Column(children: [new TextInput("held", _ => { }, "Note", leading: new Icon(Icons.Person), prefix: "To:",
            style: style, lines: lines)]), PhotonTheme.Instance, TestSettings.Light, 900, 600);
        Settle(host);
        return Field(host, "Note");
    }

    [Fact]
    public void AThickerBorder_LeavesTheFirstLineWhereAFieldOfOneHasIt()
    {
        var thick = new InputTheme { Rest = new() { Container = new() { Border = new ThemeBorder(4, ColorRole.BorderStrong) } } };
        var one = Styled(thick, lines: 1);
        var several = Styled(thick, lines: 3);

        one.Border.Should().Be(4);
        several.Box.Height.Should().BeApproximately(one.Box.Height + 2 * one.Text.Height, 0.01f);
        (several.Text.Y - several.Box.Y).Should().BeApproximately(one.Text.Y - one.Box.Y, 0.01f);
    }

    [Fact]
    public void AStyleSaysWhereItsLinesStart_AndWhatIsBesideThemFollows()
    {
        var field = Styled(new InputTheme { MultilinePadding = EdgeInsets.Symmetric(14, 20) }, lines: 3);
        var line = field.Text.Height / 3;

        (field.Text.Y - field.Box.Y).Should().BeApproximately(1 + 20, 0.01f, "the border's room and the padding");
        field.Box.Height.Should().BeApproximately(2 * (1 + 20) + 3 * line, 0.01f);
        foreach (var node in Walk(field.Node).Where(n => n.Source is Icon { } or Text { Content: "To:" }))
            Middle(field.Box, node.Bounds).Should().BeApproximately(1 + 20 + line / 2, 0.51f, "{0} is on the first line", node.Source.GetType().Name);
    }

    [Fact]
    public void AStyleStandsItsIconsInTheMiddleOfTheLines_AndItsPrefixStaysOnTheFirst()
    {
        var field = Styled(new InputTheme { MultilineAlign = CrossAlign.Center }, lines: 4);
        var first = field.Text.Y - field.Box.Y + field.Text.Height / 8;

        Middle(field.Box, Walk(field.Node).Single(n => n.Source is Icon).Bounds).Should().BeApproximately(field.Box.Height / 2, 0.51f);
        Middle(field.Box, Walk(field.Node).Single(n => n.Source is Text { Content: "To:" }).Bounds).Should().BeApproximately(first, 0.51f);
    }

    /// <summary>A page that asks for more lines of a field it already shows.</summary>
    private sealed class Growing : StatefulComponent
    {
        private int _lines = 1;

        public void Grow() => SetState(() => _lines = 4);

        public override VisualNode Build(ComponentContext context) =>
            Column(children: [new TextInput("held", _ => { }, "Note", lines: _lines)]);
    }

    [Fact]
    public void AFieldThatIsGivenMoreLines_TakesThem_AndKeepsWhatItHolds()
    {
        var page = new Growing();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 900, 600);
        Settle(host);
        var one = Field(host, "Note");
        page.Grow();
        Settle(host);

        var four = Field(host, "Note");
        four.Text.Height.Should().BeApproximately(4 * one.Text.Height, 0.01f);
        host.Semantics().Single(node => node.Role == SemanticRole.TextField).Value.Should().Be("held");
    }

    /// <summary>A field that takes three lines once what is typed in it is long, and a node of the app's that holds its focus
    /// when the case gives one.</summary>
    private sealed class Lengthening(FocusNode? node) : StatefulComponent
    {
        public string Value { get; private set; } = "";

        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            new TextInput(Value, value => SetState(() => Value = value), "Note", focusNode: node, lines: Value.Length > 4 ? 3 : 1),
        ]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFieldGivenMoreLinesWhileSomebodyTypes_KeepsTheKeyboardAndTheCaret(bool named)
    {
        var node = named ? new FocusNode() : null;
        var told = 0;
        var page = new Lengthening(node);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 900, 600);
        Settle(host);
        var text = Field(host, "Note").Text.Center;
        host.PressDown(text.X, text.Y);
        host.PressUp(text.X, text.Y);
        void Type(string typed)
        {
            host.TextInput(typed);
            Settle(host);
        }
        Type("ad");
        host.KeyDown("ArrowLeft", KeyModifiers.None);
        if (node is not null) node.Changed += () => told++;

        Type("b");
        Type("c");
        Type("x");
        page.Value.Should().Be("abcxd", "five characters give it three lines, with the caret inside them");
        Type("y");
        page.Value.Should().Be("abcxyd");
        host.HasTextFocus.Should().BeTrue();
        Field(host, "Note").Border.Should().Be(2, "the field still draws its focus");

        host.KeyDown("ArrowLeft", KeyModifiers.Shift);
        host.KeyDown("ArrowLeft", KeyModifiers.Shift);
        Type("e");
        page.Value.Should().Be("abced");
        told.Should().Be(0, "no node hears a focus that never left");
    }
}
