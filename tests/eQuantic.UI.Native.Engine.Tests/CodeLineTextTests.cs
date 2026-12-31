using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A line of code is one text in one box, whose runs say only the colour that is theirs (#3157), and Photon draws each run
/// on its cells, in its colour. A gutter line is one box, and its number stands where the numbers beside a chevron or under
/// a press stand.
/// </summary>
public class CodeLineTextTests
{
    private const float Advance = 8;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A monospaced face, every character 8 dp wide.</summary>
    private sealed class Monospaced : ITextMeasurer
    {
        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines) =>
            new(MathF.Min(content.Length * Advance, maxWidth), style.LineHeight, style.LineHeight,
                [new MeasuredLine(content.Length * Advance, content.Length * Advance > maxWidth, 0, content.Length)]);
    }

    private static (LayoutNode Root, DrawCommand[] Commands) Drawn(VisualNode block, float width = 700)
    {
        var host = new PhotonHost(block, PhotonTheme.Instance, TestSettings.Light, width, 300, new Monospaced())
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
        };
        host.RenderFrame(new DisplayListBuilder());
        var builder = new DisplayListBuilder();
        var root = host.RenderFrame(builder).Root;
        return (root, builder.Build().Commands.ToArray());
    }

    private static IEnumerable<LayoutNode> All(LayoutNode node) => node.Children.SelectMany(All).Prepend(node);

    private static List<LayoutNode> Texts(LayoutNode root) => [.. All(root).Where(node => node.Source is Text)];

    private static LayoutNode TextOf(LayoutNode root, string content) =>
        Texts(root).Single(node => ((Text)node.Source).Content == content);

    private static CodeBlock Block(string code) => new(code, "csharp") { ShowLineNumbers = false };

    [Fact]
    public void ALineIsOneText_InOneBox_WithARunForEachColour()
    {
        var (root, commands) = Drawn(Block("    return amount;"));

        var line = Texts(root).Should().ContainSingle().Subject;
        var text = (Text)line.Source;
        text.Content.Should().Be("    return amount;", "a reader is given the line, and not its words one by one");
        text.Spans!.Select(run => (run.Content, run.Color)).Should().Equal(
            ("    return ", Theme.Code(CodeTokenKind.Keyword)), ("amount", null),
            (";", Theme.Code(CodeTokenKind.Punctuation)));
        All(root).Single(node => node.Source is Row row && node.Children.Contains(line)).Children.Should().ContainSingle();

        // Each word is a raster on its cells, in the ink of its run.
        var ink = new Dictionary<int, ColorToken>
        {
            [4] = Theme.Code(CodeTokenKind.Keyword),
            [11] = text.Color!.Value,
            [17] = Theme.Code(CodeTokenKind.Punctuation),
        };
        var words = commands.Where(command => command.Kind == DrawCommandKind.Texture).ToList();
        words.Select(word => (word.Shape.Rect.X - line.Bounds.X) / Advance).Should().Equal(ink.Keys.Select(cell => (float)cell));
        words.Select(word => word.Paint.Color).Should().Equal(ink.Values.Select(color => color.Resolve(ThemeMode.Light, ContrastLevel.Standard)));
    }

    [Fact]
    public void ALineOfOneColour_IsATextOfThatColour()
    {
        var text = (Text)Texts(Drawn(Block("// a comment of several words")).Root).Should().ContainSingle().Subject.Source;

        text.Color.Should().Be(Theme.Code(CodeTokenKind.Comment));
        text.Spans.Should().BeNull();
    }

    [Fact]
    public void WhatStandsOnItsOwnCells_IsBetweenTwoTexts()
    {
        var (root, _) = Drawn(Block("a中b"));

        Texts(root).Select(node => ((Text)node.Source).Content).Should().Equal("a", "中", "b");
        ((TextOf(root, "b").Bounds.X - TextOf(root, "a").Bounds.X) / Advance).Should().BeApproximately(3, 0.01f);
    }

    /// <summary>A paragraph is ordered as a whole, and the runs of one are laid out word by word from the left: a string of
    /// two words in Hebrew is one text, for the shaper to order, and the code around it keeps its columns.</summary>
    [Fact]
    public void AStretchThatReadsRightToLeft_IsATextOfItsOwn()
    {
        const string said = "\"\u05E9\u05DC\u05D5\u05DD \u05E2\u05D5\u05DC\u05DD\"";
        var (root, _) = Drawn(Block($"Join({said}, {said});"));

        var texts = Texts(root);
        texts.Select(node => ((Text)node.Source).Content).Should().Equal("Join(", said, ", ", said, ");");
        texts.Where(node => ((Text)node.Source).Content == said).Should().OnlyContain(node => ((Text)node.Source).Spans == null);
        texts.Select(node => (node.Bounds.X - texts[0].Bounds.X) / Advance).Should().Equal(0, 5, 16, 18, 29);
    }

    [Fact]
    public void WhatFollowsAPart_SaysItsOwnWordsAlone()
    {
        const string code = "return a + 中 + amount + 1;";
        var texts = Texts(Drawn(Block(code)).Root).Select(node => (Text)node.Source).ToList();

        string.Concat(texts.Select(text => text.Content)).Should().Be(code);
        texts.Where(text => text.Spans is not null).Should().OnlyContain(text =>
            string.Concat(text.Spans!.Select(run => run.Content)) == text.Content, "the runs of a text are its content");
        texts.Should().Contain(text => text.Spans != null && text.Content.StartsWith("return"), "several colours come before the letter");
        texts.Should().Contain(text => text.Spans != null && text.Content.EndsWith("1;"), "and several follow it");
    }

    /// <summary>A line is as wide as its text, and what belongs to no line still crosses the code.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFoldedRun_AndAFiller_CrossTheCode(bool pressed)
    {
        var wash = new ColorToken(new Color(0x12, 0x34, 0x56, 0xFF));
        var (root, _) = Drawn(new CodeBlock("a\nb\nc\n" + new string('d', 60), "plaintext")
        {
            ShowLineNumbers = false,
            FillerColor = wash,
            Rows = new CodeRows(4, [new CodeFiller(1, 1)], [new CodeCollapse(1, 2)]),
            OnPlaceholderPressed = pressed ? _ => { } : null,
        });

        var rows = All(root).Where(node => node.Source is Box { Style.Background: var background } && background == wash).ToList();
        rows.Should().HaveCount(2);
        rows.Should().OnlyContain(row => row.Bounds.Width >= TextOf(root, new string('d', 60)).Bounds.Width);
        TextOf(root, "a").Bounds.Width.Should().BeApproximately(Advance, 0.01f);
    }

    /// <summary>The number of a line that starts no region is straight in its box, and stands under the number of one that
    /// does, whose box holds a chevron too.</summary>
    [Fact]
    public void AGutterLine_IsOneBox_AndTheNumbersStandInOneColumn()
    {
        var (root, _) = Drawn(new CodeBlock("class A\n{\n}\n", "csharp")
        {
            Folds = [new CodeFold(0, 2)],
            OnFoldPressed = _ => { },
        });

        LayoutNode Number(int line) => TextOf(root, line.ToString());
        Number(1).Bounds.Right.Should().BeApproximately(Number(2).Bounds.Right, 0.01f);
        All(root).Single(node => node.Children.Contains(Number(2))).Children.Should().ContainSingle();

        // With no fold in the block the numbers keep the gutter's end padding alone.
        var (plain, _) = Drawn(new CodeBlock("class A\n{\n}\n", "csharp"));
        var gutter = All(plain).Single(node => node.Children.Contains(TextOf(plain, "2")));
        (gutter.Bounds.Right - TextOf(plain, "2").Bounds.Right).Should().BeApproximately(Space.S3, 0.01f);
    }

    /// <summary>The active line's wash crosses the gutter, beside a chevron and beside none, and so does a filler's.</summary>
    [Fact]
    public void AWash_CrossesTheGutter()
    {
        var filler = new ColorToken(new Color(0x12, 0x34, 0x56, 0xFF));
        var wash = Theme.Colors(Variant.Primary).Subtle;
        var (root, _) = Drawn(new CodeBlock("class A\n{\n}\n", "csharp")
        {
            Folds = [new CodeFold(0, 2)],
            OnFoldPressed = _ => { },
            ActiveLines = [0, 1],
            FillerColor = filler,
            Rows = new CodeRows(4, [new CodeFiller(3, 1)], []),
        });

        var gutter = All(root).Where(node => node.Source is Row { Background: not null }).ToList();
        gutter.Select(row => ((Row)row.Source).Background).Should().Equal(wash, wash, filler);
        gutter.Select(row => (row.Bounds.X, row.Bounds.Width)).Distinct().Should().ContainSingle()
            .Which.Width.Should().BeGreaterThan(Space.S3 + IconSize.Sm + Space.S1);
    }

    /// <summary>A marker beside a number as long as the file's last leaves it whole, and inside the gutter (#3160).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMarker_LeavesTheLongestNumberWhole(bool folds)
    {
        var (root, _) = Drawn(new CodeBlock(string.Join('\n', Enumerable.Repeat("a", 12)), "plaintext")
        {
            GutterMarkers = [new CodeGutterMarker(11, CodeGutterKind.Warning)],
            Folds = folds ? [new CodeFold(10, 11)] : [],
            OnFoldPressed = folds ? _ => { } : null,
        });

        var number = TextOf(root, "12");
        number.Bounds.Width.Should().BeApproximately(2 * Advance, 0.01f);
        number.Bounds.Right.Should().BeApproximately(TextOf(root, "11").Bounds.Right, 0.01f);
        var row = All(root).Single(node => node.Children.Contains(number));
        row.Children.Should().HaveCount(2);
        row.Children[0].Bounds.X.Should().BeGreaterThanOrEqualTo(row.Bounds.X);
        row.Children[0].Bounds.Width.Should().Be(7);
    }

    [Fact]
    public void ANumberThatTakesAPress_StandsWhereItStood()
    {
        CodeBlock Numbered(Action<int>? pressed) => new("a\nb", "plaintext") { OnGutterPressed = pressed };
        var with = Drawn(Numbered(_ => { })).Root;
        var without = Drawn(Numbered(null)).Root;

        TextOf(with, "2").Bounds.Should().Be(TextOf(without, "2").Bounds);
        All(with).Count(node => node.Source is Pressable).Should().Be(2);
    }
}
