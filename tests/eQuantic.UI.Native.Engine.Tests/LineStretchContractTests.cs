using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every measured line says which stretch of the text it holds (<see cref="MeasuredLine"/>), and every measurer this
/// machine hosts is asked: a field of several lines finds its caret, its selection and a press by it, so a platform that
/// counted a break in, or left out the line after the last one, would draw the caret where nothing is typed (#2925).
/// Android's answers are asked on the emulator, and the measurers are the ones <see cref="TruncationContractTests"/> lists.
/// </summary>
public class LineStretchContractTests
{
    private static readonly TypeStyle Style = PhotonTheme.Instance.Type(TypeRole.BodyM);

    public static TheoryData<string> Available => TruncationContractTests.Available;

    private static string[] Lines(string name, string content, float width = float.PositiveInfinity, int maxLines = 0) =>
        Stretches(name, content, width, maxLines).Select(line => content[line.Start..line.End]).ToArray();

    private static IReadOnlyList<MeasuredLine> Stretches(string name, string content, float width, int maxLines) =>
        TruncationContractTests.Named(name).Measure(content, Style, TypeScale.None, width, maxLines).Lines;

    [Theory]
    [MemberData(nameof(Available))]
    public void ABreakEndsItsLineAndIsOnNeither(string name)
    {
        Lines(name, "one\ntwo\r\nthree").Should().Equal("one", "two", "three");
    }

    [Theory]
    [MemberData(nameof(Available))]
    public void AnEmptyLineIsOne(string name)
    {
        Lines(name, "one\n\ntwo").Should().Equal("one", "", "two");
        Lines(name, "\none").Should().Equal("", "one");
    }

    /// <summary>An app's own value may hold a break that no key writes. A text is broken at it, and has a line after it,
    /// as at a line feed.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void EveryHardBreakIsOne(string name)
    {
        foreach (var mark in new[] { "\r", "\u2028", "\u2029" })
        {
            Lines(name, $"one{mark}two").Should().Equal(["one", "two"], "U+{0:X4} ends a line", (int)mark[0]);
            Lines(name, $"one{mark}").Should().Equal(["one", ""], "U+{0:X4} has a line after it", (int)mark[0]);
        }
    }

    /// <summary>The caret stands there after Enter, before anything is typed on the new line.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void ATextThatEndsInABreakHasALineAfterIt(string name)
    {
        const string text = "one\n";
        var lines = Stretches(name, text, float.PositiveInfinity, 0);

        lines.Should().HaveCount(2);
        (lines[1].Start, lines[1].End, lines[1].Width).Should().Be((4, 4, 0f));
        TruncationContractTests.Named(name).Measure(text, Style, TypeScale.None, 200, 0).Height
            .Should().Be(2 * Style.LineHeight);
    }

    [Theory]
    [MemberData(nameof(Available))]
    public void AnEmptyTextIsOneEmptyLine(string name)
    {
        var lines = Stretches(name, "", 100, 0);

        lines.Should().ContainSingle();
        (lines[0].Start, lines[0].End, lines[0].Width).Should().Be((0, 0, 0f));
    }

    /// <summary>Wrapped, the lines hold the text whole and in order: each starts where the one before it ended, the space
    /// the wrap fell on included.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void WrappedLinesHoldTheTextWhole(string name)
    {
        const string text = "the quick brown fox jumps over the lazy dog and keeps going";
        var lines = Stretches(name, text, 120, 0);

        lines.Should().HaveCountGreaterThan(2);
        lines[0].Start.Should().Be(0);
        lines[^1].End.Should().Be(text.Length);
        for (var i = 1; i < lines.Count; i++)
        {
            lines[i].Start.Should().Be(lines[i - 1].End, "no letter is lost between two lines");
            text[lines[i].Start - 1].Should().Be(' ', "a greedy wrap breaks between words, and the space stays above");
            text[lines[i].Start].Should().NotBe(' ');
        }
    }

    /// <summary>The mark stands for the rest of the paragraph, so the line that carries it holds it.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void ACutLineHoldsTheRestOfItsParagraph(string name)
    {
        const string paragraph = "the quick brown fox jumps over the lazy dog and keeps going";
        var lines = Stretches(name, paragraph + "\nanother", 120, 2);

        lines.Should().HaveCount(2);
        lines[1].Ellipsized.Should().BeTrue();
        lines[1].End.Should().Be(paragraph.Length);
    }

    /// <summary>A paragraph of runs is laid out by the layout itself, and its lines say the same of its joined text.</summary>
    [Fact]
    public void AParagraphOfRunsSaysTheSame()
    {
        var text = new Text("", TypeRole.BodyM, spans:
        [
            new TextRun("the quick "), new TextRun("brown fox ") { Weight = FontWeight.Bold }, new TextRun("jumps over the dog"),
        ]);
        var lines = LayoutEngine.Layout(text, 100, 400, new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance)).Text!.Lines;

        lines.Should().HaveCountGreaterThan(2);
        lines[0].Start.Should().Be(0);
        lines[^1].End.Should().Be(text.PlainContent.Length);
        for (var i = 1; i < lines.Count; i++) lines[i].Start.Should().Be(lines[i - 1].End);
        text.PlainContent[lines[0].Start..lines[0].End].Should().Be("the quick ");
    }
}
