using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Letters of two cells that follow each other are one text, spaced so that each stands on its cells (#2932). Each was a box,
/// a text and what holds them, laid out and painted at every frame, so a page of Chinese scrolled far slower than one of
/// Latin letters.
/// </summary>
public class CodeWideLettersTests
{
    private const float Column = 7.829f;

    /// <summary>A face of 7.83 dp a character whose wide ones come from fonts of their own, 13 an ideograph and 11 a Hangul
    /// syllable, on a target that spaces letters or one that does not.</summary>
    private sealed class Fallbacks(bool spaces) : ITextMeasurer
    {
        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            var width = 0f;
            foreach (var rune in content.EnumerateRunes())
            {
                width += rune.Value switch { < 0x1100 => Column, >= 0xAC00 and <= 0xD7A3 => 11, _ => 13 };
                if (spaces) width += style.Tracking;
            }
            return new TextMeasurement(MathF.Min(width, maxWidth), style.LineHeight, style.LineHeight,
                [new MeasuredLine(width, width > maxWidth, 0, content.Length)]);
        }
    }

    /// <summary>The texts <paramref name="line"/> is drawn as in a view that holds all of it, in order.</summary>
    private static List<LayoutNode> TextsOf(string line, bool spaces = true, params CodeDecoration[] marks) =>
        TextsOf(line, new Fallbacks(spaces), new FixedWidthRasterizer(), marks);

    private static List<LayoutNode> TextsOf(string line, ITextMeasurer measurer, ITextRasterizer rasterizer, CodeDecoration[] marks)
    {
        var host = new PhotonHost(new CodeBlock(line) { ShowLineNumbers = false, Decorations = marks }, PhotonTheme.Instance, TestSettings.Light,
            6000, 300, measurer) { TextRasterizer = rasterizer };
        host.RenderFrame(new DisplayListBuilder());
        var texts = All(host.RenderFrame(new DisplayListBuilder()).Root).Where(node => node.Source is Text { Mono: true }).ToList();
        texts.Should().OnlyContain(text => !text.Text!.Lines.Any(shown => shown.Ellipsized), "a text is never wider than its room");
        return texts;
    }

    private static IEnumerable<LayoutNode> All(LayoutNode node) => node.Children.SelectMany(All).Prepend(node);

    private static string Content(LayoutNode text) => ((Text)text.Source).Content;

    /// <summary>Every character of <paramref name="texts"/> starts within a third of a dp of its cells.</summary>
    private static void StandOnTheirCells(List<LayoutNode> texts)
    {
        var measurer = new Fallbacks(true);
        var cell = 0;
        foreach (var text in texts)
        {
            var content = Content(text);
            for (var at = 0; at < content.Length; at += char.IsHighSurrogate(content[at]) ? 2 : 1)
            {
                var before = measurer.Measure(content[..at], ((Text)text.Source).StyleOverride!.Value, TypeScale.None, float.PositiveInfinity, 1);
                (text.Bounds.X - texts[0].Bounds.X + before.Width).Should().BeApproximately(cell * Column, 0.34f,
                    "character {0} of {1} stands on its cells", at, content);
                cell += content[at] < 0x1100 ? 1 : 2;
            }
        }
    }

    [Fact]
    public void ThreeHundredIdeographs_AreTenTexts_EachLetterOnItsCells()
    {
        var texts = TextsOf(new string('\u6F22', 300) + "7");

        texts.Select(text => Content(text).Length).Should().Equal(32, 32, 32, 32, 32, 32, 32, 32, 32, 12, 1);
        StandOnTheirCells(texts);
    }

    [Fact]
    public void WhatStandsBetweenTheLetters_KeepsItsOwnPlace()
    {
        // An ideographic comma, which a browser sets closer to what is beside it, a space, and an emoji.
        var texts = TextsOf("a\u6F22\u5B57\u3001\u3072\u3089\u304C\u306A b\u30AB\u30CA\U0001F600\u6F22");

        texts.Select(Content).Should().Equal("a", "\u6F22\u5B57", "\u3001", "\u3072\u3089\u304C\u306A", " b", "\u30AB\u30CA",
            "\U0001F600", "\u6F22");
        StandOnTheirCells(texts);
    }

    [Fact]
    public void LettersOfTwoFonts_AreATextForEachStretchOfAnAdvance()
    {
        // Ideographs and Hangul here, as kanji and kana are on a Mac, whose browsers take them from two fonts.
        var texts = TextsOf("\u6F22\u5B57\uD55C\uAE00\uD55C\u6F22 \uD55C\uAE00");

        texts.Select(Content).Should().Equal("\u6F22\u5B57", "\uD55C\uAE00\uD55C", "\u6F22", " ", "\uD55C\uAE00");
        StandOnTheirCells(texts);
    }

    [Fact]
    public void ATargetThatSpacesNoLetters_DrawsEachInABoxOfItsOwn()
    {
        var texts = TextsOf("\u6F22\u5B57\u6F227", spaces: false);

        texts.Select(Content).Should().Equal("\u6F22", "\u5B57", "\u6F22", "7");
        StandOnTheirCells(texts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABuildMeasuresTheLettersOfALine_OnlyToSpaceThem(bool spaces)
    {
        // A target that spaces none draws a box for each letter whatever they measure, so it asks nothing of a line's.
        var measurer = new Fallbacks(spaces);
        var letters = 0;
        var context = new ComponentContext(PhotonTheme.Instance, measureText: (text, style) =>
        {
            if (text.Contains('\u6F22')) letters++;
            return measurer.Measure(text, style, TypeScale.None, float.PositiveInfinity, 1).Width;
        });

        Drawn(new CodeBlock(new string('\u6F22', 300)) { ShowLineNumbers = false }.Build(context)).Should().Be(1, "the block has one line");

        // Two for each of the ten texts, where they are spaced: the first letter and the text.
        letters.Should().Be(spaces ? 20 : 0);

        // Builds the rows, which a target asks for one by one, and says how many there were.
        int Drawn(VisualNode node) => node switch
        {
            Memo row => Drawn(row.Build(context)) + 1,
            FlexNode flex => flex.Children.Sum(Drawn),
            Stack stack => stack.Children.Sum(Drawn),
            Box { Child: { } child } => Drawn(child),
            SingleChildNode single => Drawn(single.Child),
            InheritedComponent inherited => Drawn(inherited.Child),
            _ => 0,
        };
    }

    [Fact]
    public void AnotherInk_EndsAText()
    {
        var red = new ColorToken(new Color(0xAA, 0, 0, 0xFF));
        var texts = TextsOf("\u6F22\u5B57\u6F22\u5B57", marks: new CodeDecoration(
            new CodeRange(new CodePosition(0, 1), new CodePosition(0, 3))) { Ink = red });

        texts.Select(Content).Should().Equal("\u6F22", "\u5B57\u6F22", "\u5B57");
        texts.Select(text => ((Text)text.Source).Color == red).Should().Equal(false, true, false);
        StandOnTheirCells(texts);
    }

    /// <summary>
    /// On the fonts of the machine the tests run on, where the shell itself spaces the letters (#2584). A run of ideographs is
    /// one text to a stretch of 32, each of its letters is on its cells to a third of a dp, and what follows the run stands
    /// where the engine puts its caret.
    /// </summary>
    private static void SpacesTheLettersOfTheMachine(ITextMeasurer measurer, ITextRasterizer rasterizer, string shell)
    {
        var texts = TextsOf(new string('\u6F22', 40) + "\uD55C\uAE00\uD55C\uAE00" + "7", measurer, rasterizer, []);

        // 32 and 8 ideographs, the four syllables and the digit, or the last twelve letters together where one advance is theirs all.
        texts.Count.Should().BeInRange(3, 4, $"{shell} spaces the letters, and a letter has no box of its own");
        float Width(string content, LayoutNode text) =>
            measurer.Measure(content, ((Text)text.Source).StyleOverride!.Value, TypeScale.None, float.PositiveInfinity, 1).Width;

        var column = Width("0000000000", texts[^1]) / 10;
        var cell = 0;
        foreach (var text in texts)
        {
            var content = Content(text);
            for (var at = 0; at < content.Length; at++)
            {
                var before = at == 0 ? 0 : Width(content[..at], text);
                (text.Bounds.X - texts[0].Bounds.X + before).Should().BeApproximately(cell * column, 0.45f,
                    $"{shell} puts letter {at} of {content} on its cells");
                cell += content[at] < 0x1100 ? 1 : 2;
            }
        }
    }

    [MacFact]
    public void CoreText_SpacesTheLetters()
    {
        var service = new CoreTextService();
        SpacesTheLettersOfTheMachine(service, service, "CoreText");
    }

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_SpacesTheLetters()
    {
        using var service = new DirectWriteTextService();
        SpacesTheLettersOfTheMachine(service, service, "DirectWrite");
    }
}
