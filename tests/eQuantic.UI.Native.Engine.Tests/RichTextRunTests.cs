using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A SENTENCE IS NOT ONE STYLE. Photon drew a rich paragraph as a single raster of the joined
/// text, so the bold word, the inline code and the link all arrived as flat prose — the web twin
/// had been emitting a span per run since the day runs existed.
/// <para>
/// The unit is a FRAGMENT: a run on a line. It is the only piece with a rectangle, which is what
/// both halves of this need — the raster to draw in its own style, and the link to be pressable.
/// </para>
/// </summary>
public class RichTextRunTests
{
    /// <summary>Eight dp per character, and bold twice that — a fake with an OPINION, so a
    /// paragraph measured in the base style comes out visibly wrong rather than close.</summary>
    private sealed class WidthByStyle : ITextMeasurer, ITextRasterizer
    {
        public readonly List<TypeStyle> Rasterized = new();

        private static float Advance(TypeStyle style) => style.Weight >= FontWeight.Bold ? 16 : 8;

        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            var width = content.Length * Advance(style);
            return new TextMeasurement(width, style.LineHeight, style.LineHeight,
                [new MeasuredLine(width, false, 0, content.Length)]);
        }

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth,
            int maxLines, float scale, TextAlignment align)
        {
            if (content.Length == 0) return null;
            Rasterized.Add(style);
            var w = (int)(content.Length * Advance(style) * scale);
            var h = (int)(style.LineHeight * scale);
            return new TextRaster(w, h, new byte[w * h]);
        }
    }

    private static Text Sentence() => new("", TypeRole.BodyM, spans:
        [
            new TextRun("Read the "),
            new TextRun("guide") { Weight = FontWeight.Bold, Destination = "/docs/start" },
            new TextRun(" now"),
        ]);

    private static LayoutNode LayoutOf(Text text, float width = 400)
    {
        var ctx = new LayoutContext(PhotonTheme.Instance, new WidthByStyle());
        return LayoutEngine.Layout(text, width, 200, ctx);
    }

    [Fact]
    public void EachRunIsPlacedInItsOwnStyle()
    {
        var node = LayoutOf(Sentence());

        node.TextRuns.Should().NotBeNull();
        var pieces = node.TextRuns!.Where(f => f.Content != " ").ToList();
        pieces.Select(f => f.Content).Should().Equal("Read", "the", "guide", "now");
        pieces.Single(f => f.Content == "guide").Style.Weight.Should().Be(FontWeight.Bold);
        pieces.Single(f => f.Content == "Read").Style.Weight.Should().NotBe(FontWeight.Bold);
    }

    /// <summary>
    /// The width comes from EACH run's own style. Measured in the base style, this paragraph is
    /// 5 characters of "guide" too narrow — and the difference is exactly what overflows a card.
    /// </summary>
    [Fact]
    public void TheWidthAddsUpTheRunsAsTheyAreDrawn()
    {
        var node = LayoutOf(Sentence());

        // "Read the " at 8 + "guide" at 16 + " now" at 8.
        node.Bounds.Width.Should().Be(9 * 8 + 5 * 16 + 4 * 8);
    }

    /// <summary>A paragraph breaks between WORDS and never between runs — the distinction runs
    /// exist for, since a Row of Texts breaks at the run boundaries.</summary>
    [Fact]
    public void ItWrapsBetweenWordsNotBetweenRuns()
    {
        var node = LayoutOf(Sentence(), width: 120);

        var lines = node.TextRuns!.Where(f => f.Content != " ").Select(f => f.Y).Distinct().ToList();
        lines.Count.Should().BeGreaterThan(1, "120dp cannot hold this sentence");
        // "guide" is one piece wherever it lands: a run is never cut in half by a break.
        node.TextRuns!.Count(f => f.Content == "guide").Should().Be(1);
    }

    [Fact]
    public void ALinkedRunCarriesItsDestination()
    {
        var node = LayoutOf(Sentence());

        var linked = node.TextRuns!.Where(f => f.Destination is not null).ToList();
        linked.Should().ContainSingle();
        linked[0].Content.Should().Be("guide");
        linked[0].Destination.Should().Be("/docs/start");
    }

    /// <summary>
    /// The realizer draws ONE raster per piece, each in its own style — the test the flat path
    /// cannot pass, because it asks the rasterizer for the joined string exactly once.
    /// </summary>
    [Fact]
    public void TheRasterizerIsAskedForEachRunSeparately()
    {
        var service = new WidthByStyle();
        var host = new PhotonHost(new Paragraph(), PhotonTheme.Instance, TestSettings.Light, 400, 200,
            measurer: service)
        {
            TextRasterizer = service,
        };

        host.RenderFrame(new DisplayListBuilder());

        service.Rasterized.Should().Contain(s => s.Weight == FontWeight.Bold);
        service.Rasterized.Should().Contain(s => s.Weight != FontWeight.Bold);
    }

    /// <summary>A link in the middle of a sentence is pressable: the region is the fragment's own
    /// rectangle, and a tap on it navigates through the same seam a Link node uses.</summary>
    [Fact]
    public void TappingALinkedRunNavigates()
    {
        var service = new WidthByStyle();
        var host = new PhotonHost(new Paragraph(), PhotonTheme.Instance, TestSettings.Light, 400, 200,
            measurer: service)
        {
            TextRasterizer = service,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        string? navigated = null;
        host.NavigationRequested = href => navigated = href;

        var region = frame.LinkRegions.Should().ContainSingle().Subject;
        region.Destination.Should().Be("/docs/start");
        host.PressDown(region.Bounds.Center.X, region.Bounds.Center.Y);
        host.PressUp(region.Bounds.Center.X, region.Bounds.Center.Y);

        navigated.Should().Be("/docs/start");
    }

    /// <summary>A plain paragraph keeps the single-raster path: nothing to place, nothing to key.</summary>
    [Fact]
    public void APlainParagraphIsStillOnePiece()
    {
        var node = LayoutOf(new Text("just prose", TypeRole.BodyM));

        node.TextRuns.Should().BeNull();
        node.Text.Should().NotBeNull();
    }

    /// <summary>
    /// The REAL text stack, on the pixels: the same word drawn in the paragraph's style and in the
    /// bold run's covers more ink in the second. Every assertion above rides a fake measurer, which
    /// proves the placement and nothing about the face — this is the one that proves the style
    /// reaches CoreText, and it is the whole point of drawing a run separately.
    /// </summary>
    [MacFact]
    public void EachRunReachesTheRealFaceInItsOwnStyle()
    {
        var service = new eQuantic.UI.Native.Shell.Apple.CoreTextService();
        var body = PhotonTheme.Instance.Type(TypeRole.BodyM);

        static int Ink(TextRaster raster)
        {
            var lit = 0;
            foreach (var a in raster.Alpha) if (a > 0) lit++;
            return lit;
        }

        var plain = service.Rasterize("guide", body, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;
        var bold = service.Rasterize("guide", body with { Weight = FontWeight.Bold }, TypeScale.None,
            float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;

        Ink(bold).Should().BeGreaterThan(Ink(plain), "a bold run is drawn in the bold cut");
    }

    /// <summary>
    /// The stand-in measurer's space against the one CoreText draws (#285). The stand-in measures
    /// every golden and every layout test, and it charges a gap between two words as a Mac does,
    /// within a tenth of the font's size, the error its own letter advances already carry.
    /// </summary>
    [MacFact]
    public void TheStandInsSpace_IsCoreTextsWithinATenthOfTheSize()
    {
        var service = new eQuantic.UI.Native.Shell.Apple.CoreTextService();
        var body = PhotonTheme.Instance.Type(TypeRole.BodyM);

        float Gap(ITextMeasurer measurer) =>
            measurer.Measure("a b", body, TypeScale.None, float.PositiveInfinity, 1).Width
            - measurer.Measure("ab", body, TypeScale.None, float.PositiveInfinity, 1).Width;

        var drawn = Gap(service);
        var stood = Gap(ApproximateTextMeasurer.Instance);

        drawn.Should().BeGreaterThan(0, "CoreText charges the space");
        stood.Should().BeApproximately(drawn, body.Size / 10, $"CoreText draws a {drawn}dp space and the stand-in charges {stood}");
    }

    /// <summary>
    /// A linked RUN is reached exactly like a <see cref="Link"/> node, which is the decision #255
    /// had to make: a run has no node, so <c>RichTextRuns</c> gives it the paragraph's path with the
    /// link's index after a <c>#</c> — a spelling <c>ChildPath</c> never produces, so it can collide
    /// with neither a position nor a key — and the region, the focus stop and the announcement all
    /// carry that same string.
    /// <para>Mutation: drop the stop from <c>EmitTextNode</c> and the Tab half and the activate half
    /// both fail; drop the announcement and the reader has a stop it cannot name.</para>
    /// </summary>
    [Fact]
    public void ALinkedRunIsATabStopAndIsAnnounced()
    {
        var service = new WidthByStyle();
        var host = new PhotonHost(new Paragraph(), PhotonTheme.Instance, TestSettings.Light, 400, 200,
            measurer: service)
        {
            TextRasterizer = service,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        string? followed = null;
        host.NavigationRequested = destination => followed = destination;

        var link = host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.Link)
            .Which;
        link.Label.Should().Be("guide", "the link's own words name it, not the sentence around it");
        var paragraph = frame.FocusStops.Single(stop => stop.Id == link.Id).Element;
        link.Id.Should().Be(((NodeElement)paragraph).PartId(0),
            "a run has no node of its own, so its paragraph's position names it");
        link.Id.Should().NotBe(paragraph.Id, "and never by the paragraph's own id");

        frame.LinkRegions.Should().ContainSingle().Which.Id.Should().Be(link.Id);
        frame.FocusStops.Should().ContainSingle(stop => stop.Id == link.Id);
        frame.LinkRegions.Should().ContainSingle().Which.Destination.Should().Be("/docs/start");

        host.Activate(link.Id).Should().BeTrue();
        followed.Should().Be("/docs/start");
    }

    /// <summary>
    /// A link that WRAPS is two things to the pointer and one to the keyboard, which is exactly why
    /// the region count and the stop count are allowed to differ: both lines stay pressable, Tab
    /// stops once, and the reader is told once.
    /// </summary>
    [Fact]
    public void AWrappedLinkIsOneStopOverSeveralRectangles()
    {
        var service = new WidthByStyle();
        var wrapped = new Text("", TypeRole.BodyM, spans: [new TextRun("alpha beta") { Destination = "/wrapped" }]);

        var host = new PhotonHost(new Rich(wrapped), PhotonTheme.Instance, TestSettings.Light, 60, 200,
            measurer: service)
        {
            TextRasterizer = service,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());

        var link = host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.Link)
            .Which;
        link.Label.Should().Be("alpha beta", "the pieces are one link, however many lines it took");

        frame.LinkRegions.Should().HaveCountGreaterThan(1, "the words cover two lines of pixels")
            .And.OnlyContain(region => region.Id == link.Id);
        frame.FocusStops.Should().ContainSingle(stop => stop.Id == link.Id);
    }

    /// <summary>
    /// A word wider than its line is broken inside it, as a plain text's is and as the web breaks one (#2912): on a line of its
    /// own, as much of it on each line as fits, and what comes after it goes on where it ends. It ran out of its line, and what
    /// was past the room was clipped. The spaces a text opens with are a line too, where the word fits no room after them, but
    /// on the last line the word is cut after them. A <c>|</c> splits the sentence into runs. The room is 40, five letters of this measurer.
    /// </summary>
    [Theory]
    [InlineData("alphabetical", 0, "alpha/betic/al")]
    [InlineData("see alphabetical", 0, "see /alpha/betic/al")]
    [InlineData("see |alphabetical| of", 0, "see /alpha/betic/al of")]
    [InlineData("alphabetical now", 0, "alpha/betic/al /now")]
    [InlineData("  alphabetical", 0, "  /alpha/betic/al")]
    [InlineData("  alpha", 0, "  /alpha")]
    [InlineData("  alp", 0, "  alp")]
    [InlineData("  alphabetical", 1, "  al…")]
    [InlineData("  alpha", 1, "  al…")]
    [InlineData("  alphabetical", 2, "  /alph…")]
    [InlineData("          alphabetical", 0, "          /alpha/betic/al")]
    [InlineData("alphabetical", 3, "alpha/betic/al")]
    [InlineData("alphabetical", 2, "alpha/beti…")]
    [InlineData("alphabetical now", 1, "alph…")]
    [InlineData("alpha beta", 0, "alpha /beta")]
    public void AWordWiderThanItsLine_IsBrokenInsideIt(string runs, int maxLines, string lines)
    {
        var text = new Text("", TypeRole.BodyM, maxLines: maxLines, spans: [.. runs.Split('|').Select(run => new TextRun(run))]);

        var node = LayoutOf(text, width: 40);

        string.Join("/", node.TextRuns!.GroupBy(piece => piece.Line).Select(line => string.Concat(line.Select(piece => piece.Content))))
            .Should().Be(lines);
        node.TextRuns!.Where(piece => piece.Content != " ")
            .Should().OnlyContain(piece => piece.X >= 0 && piece.X + piece.Width <= 40, "each piece is drawn in the room");
        node.Text!.Lines.Should().HaveCount(lines.Split('/').Length);
        node.Text!.Lines[^1].Ellipsized.Should().Be(lines.EndsWith('…'), "a line says it was cut");
        var said = runs.Replace("|", "");
        node.Text!.Lines.SkipLast(1).Select(line => said[line.Start..line.End]).Should().Equal(lines.Split('/').SkipLast(1),
            "each line says which letters are its own");
        node.Text!.Lines[^1].End.Should().Be(said.Length, "the last line ends the text, cut or not");
        node.Bounds.Height.Should().Be(node.Text!.Lines.Count * PhotonTheme.Instance.Type(TypeRole.BodyM).LineHeight,
            "the text is as tall as the lines it drew");
    }

    /// <summary>
    /// A long word is laid out in every frame, so what breaking it costs follows its length: a line is found by a few words as
    /// long as the line, asked near the count that fits. Halving what was left for each line asked for the whole of it again
    /// each time, which came to 24 ms a frame for a token of 2,000 letters. The letters are of three widths, so the
    /// count that fits is another one on each line, and every line holds as many as fit.
    /// </summary>
    [Theory]
    [InlineData(200)]
    [InlineData(2_000)]
    public void WhatBreakingAWordCosts_FollowsItsLength(int letters)
    {
        var word = string.Concat(Enumerable.Range(0, letters).Select(i => "ilmaWe.jiiiiiWWWWW"[i % 18]));
        var asked = new CountsLetters();

        var node = LayoutEngine.Layout(new Text("", TypeRole.BodyM, spans: [new TextRun(word)]), 120, 100_000,
            new LayoutContext(PhotonTheme.Instance, asked));

        string.Concat(node.TextRuns!.Select(piece => piece.Content)).Should().Be(word);
        asked.Letters.Should().BeLessThan(12 * letters);
        var style = node.TextRuns![0].Style;
        foreach (var (piece, next) in node.TextRuns!.Zip(node.TextRuns!.Skip(1)))
            ApproximateTextMeasurer.Instance.Measure(piece.Content + next.Content[0], style, TypeScale.None, float.PositiveInfinity, 1).Width
                .Should().BeGreaterThan(120, "the line \"{0}\" has no room for one more", piece.Content);
    }

    /// <summary>The stand-in, and how many letters it was asked to measure.</summary>
    private sealed class CountsLetters : ITextMeasurer
    {
        public int Letters { get; private set; }

        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            Letters += content.Length;
            return ApproximateTextMeasurer.Instance.Measure(content, style, typeScale, maxWidth, maxLines);
        }
    }

    /// <summary>The cut falls between two letters as a reader sees them. A family is eight code units and one letter: wider than
    /// the room by itself, it takes a line whole.</summary>
    [Fact]
    public void ABrokenWord_KeepsEachLetterWhole()
    {
        var node = LayoutOf(new Text("", TypeRole.BodyM, spans: [new TextRun("ab👨‍👩‍👧cde\u0301f")]), width: 32);

        node.TextRuns!.Select(piece => piece.Content).Should().Equal("ab", "👨‍👩‍👧", "cde\u0301", "f");
    }

    /// <summary>A word measured again in the room its own width made is whole, whatever the sums on the way rounded; and a room
    /// of nothing, which a row with nothing left to give hands down, makes no line of each letter.</summary>
    [Theory]
    [InlineData(96f)]
    [InlineData(95.995f)]
    [InlineData(0f)]
    public void AWordInARoomItsOwnWidthMade_OrInNone_IsWhole(float room)
    {
        var node = LayoutOf(new Text("", TypeRole.BodyM, spans: [new TextRun("alphabetical")]), room);

        node.TextRuns!.Select(piece => piece.Content).Should().Equal("alphabetical");
    }

    /// <summary>A link that is one word over three lines is one stop, heard by the whole word.</summary>
    [Fact]
    public void ABrokenLink_IsOneStop_HeardWhole()
    {
        var service = new WidthByStyle();
        var broken = new Text("", TypeRole.BodyM, spans: [new TextRun("alphabetical") { Destination = "/broken" }]);
        var host = new PhotonHost(new Rich(broken), PhotonTheme.Instance, TestSettings.Light, 40, 200, measurer: service)
        {
            TextRasterizer = service,
        };

        var frame = host.RenderFrame(new DisplayListBuilder());

        var link = host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.Link).Which;
        link.Label.Should().Be("alphabetical");
        frame.LinkRegions.Should().HaveCount(3).And.OnlyContain(region => region.Id == link.Id);
        frame.FocusStops.Should().ContainSingle(stop => stop.Id == link.Id);
    }

    /// <summary>
    /// Two links in one sentence are told apart, and what ends the first is the words between them:
    /// the rule is ADJACENCY plus the same destination, which needs nothing added to
    /// <see cref="TextFragment"/> — a measurement's shape, not an input route's.
    /// </summary>
    [Fact]
    public void TwoLinksInOneSentenceAreToldApart()
    {
        var service = new WidthByStyle();
        var sentence = new Text("", TypeRole.BodyM,
            spans: [
                new TextRun("terms") { Destination = "/terms" },
                new TextRun(" and "),
                new TextRun("privacy") { Destination = "/privacy" },
            ]);

        var host = new PhotonHost(new Rich(sentence), PhotonTheme.Instance, TestSettings.Light, 400, 200,
            measurer: service)
        {
            TextRasterizer = service,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());

        var links = host.Semantics().Where(node => node.Role == SemanticRole.Link).ToList();
        links.Select(link => link.Label).Should().Equal("terms", "privacy");
        links.Select(link => link.Id).Should().OnlyHaveUniqueItems();
        frame.LinkRegions.Select(region => region.Destination).Distinct()
            .Should().Equal("/terms", "/privacy");
        frame.FocusStops.Select(stop => stop.Id).Should().Contain(links.Select(link => link.Id));
    }

    /// <summary>
    /// The other half of that rule: two ADJACENT runs sharing a destination are ONE link, which is
    /// what a link with a bold word inside it is. Counting runs instead would have announced it
    /// twice and stopped Tab on it twice.
    /// </summary>
    [Fact]
    public void AdjacentRunsWithOneDestinationAreOneLink()
    {
        var service = new WidthByStyle();
        var styled = new Text("", TypeRole.BodyM,
            spans: [
                new TextRun("read the ") { Destination = "/docs" },
                new TextRun("guide") { Weight = FontWeight.Bold, Destination = "/docs" },
            ]);

        var host = new PhotonHost(new Rich(styled), PhotonTheme.Instance, TestSettings.Light, 400, 200,
            measurer: service)
        {
            TextRasterizer = service,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());

        host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.Link)
            .Which.Label.Should().Be("read the guide");
        frame.LinkRegions.Select(region => region.Destination).Distinct().Should().Equal("/docs");
    }

    private sealed class Rich(Text text) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => text;
    }

    private sealed class Paragraph : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Sentence();
    }
}
