using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A link INSIDE a sentence, which nothing else in the vocabulary could express.
/// <para>
/// A <c>Link</c> around a <c>Text</c> makes the whole paragraph one link. A Row of Texts breaks
/// between RUNS rather than between words, so a sentence with three code spans wraps at the spans —
/// which is why mixed emphasis has to be one Text with Spans in the first place. Between those two,
/// a link mid-sentence had nowhere to live, and for anything that reads like prose that is most
/// paragraphs.
/// </para>
/// </summary>
public class InlineLinkTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static string Render(VisualNode node) =>
        HtmlRenderer.RenderNode(WebRealizer.Lower(node, Theme).Render());

    private static Text Sentence() => new("", TypeRole.BodyM, spans:
        [
            new TextRun("Read the "),
            new TextRun("getting started") { Weight = FontWeight.SemiBold, Destination = "/docs/start" },
            new TextRun(" guide, or the "),
            new TextRun("API", Mono: true) { Destination = "/api" },
            new TextRun(" reference."),
        ]);

    [Fact]
    public void ALinkedRun_BecomesAnAnchorCarryingItsHref()
    {
        var html = Render(Sentence());

        html.Should().Contain("href=\"/docs/start\"");
        html.Should().Contain("href=\"/api\"");
    }

    /// <summary>The runs that do NOT link stay spans — an anchor around plain prose would underline
    /// and colour text nobody can click.</summary>
    [Fact]
    public void UnlinkedRuns_StaySpans()
    {
        var html = Render(Sentence());

        // Five runs, two of them linked.
        System.Text.RegularExpressions.Regex.Matches(html, "<a ").Should().HaveCount(2);
        html.Should().Contain("Read the ").And.Contain(" reference.");
    }

    /// <summary>
    /// A linked run keeps its own emphasis. The whole reason this lives on the run is that a
    /// sentence mixes weights, faces and links in one flowing paragraph.
    /// </summary>
    [Fact]
    public void ALinkedRun_KeepsItsOwnEmphasis()
    {
        var html = Render(Sentence());

        html.Should().Contain("font-weight: 600", "the linked run was SemiBold");
        // The variable name, not the whole stack: the quotes inside it are HTML-escaped on the way
        // out, so comparing against the C# constant compares against a different string.
        html.Should().Contain("--eq-font-mono", "the linked API run was mono");
    }

    /// <summary>A run that links takes the pointer on its own element, as every node that takes it does: its paragraph
    /// inherits the <c>none</c> of a row or a column that paints nothing, and the browser clicked what was behind the
    /// link (#2825). A run that links nowhere takes none, one whose scheme no href carries among them.</summary>
    [Fact]
    public void ALinkedRun_TakesThePointer_WhereverItsParagraphStands()
    {
        var html = Render(new Column
        {
            new Text("", TypeRole.BodyM, spans:
            [
                new TextRun("Read the "),
                new TextRun("terms") { Destination = "/terms" },
                new TextRun(", not "),
                new TextRun("this") { Destination = "javascript:alert(1)" },
            ]),
        });

        html.Should().Contain("pointer-events: none", "the column paints nothing");
        System.Text.RegularExpressions.Regex.Matches(html, "<(a|span)[^>]*pointer-events: auto[^>]*>").Should()
            .ContainSingle().Which.Value.Should().StartWith("<a ").And.Contain("/terms");
    }

    /// <summary>Everything still flows in ONE paragraph — the anchors are inline, so the line breaks
    /// between words rather than at the links.</summary>
    [Fact]
    public void TheParagraphStaysOneElement()
    {
        var html = Render(Sentence());

        html.Should().StartWith("<span").And.EndWith("</span>");
    }

    /// <summary>
    /// A run can be a different SIZE from the prose around it — inline code at 13.5 inside a 16
    /// paragraph, which is what every documentation handoff asks for and what a run could not say.
    /// </summary>
    [Fact]
    public void ARunCanBeSmallerThanTheProseAroundIt()
    {
        var html = Render(new Text("", TypeRole.BodyM,
            spans: [
                new TextRun("Call "),
                new TextRun("Build()", Mono: true) { StyleOverride = TypeStyle.OfSize(13.5f, FontWeight.Regular, 0f, TypeScaling.Platform) },
                new TextRun(" first."),
            ]));

        html.Should().Contain("font-size: clamp(6.75px, calc(0.84375 * var(--eq-rem)), 27px)");
    }

    /// <summary>A run in a paragraph whose size follows the window grows as the paragraph's own scaling grows a size of that
    /// many dp (the preship review of #343): the web writes the paragraph's style at the run's size, and Photon's sibling is
    /// <c>ARunInAFluidParagraph_GrowsAsTheParagraphsScalingGrowsIt</c>.</summary>
    [Fact]
    public void ARunInAFluidParagraph_IsWrittenAsTheParagraphsScalingGrowsIt()
    {
        var heading = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54);
        var html = Render(new Text("", TypeRole.BodyM, spans: [new TextRun("big") { StyleOverride = TypeStyle.OfSize(20, FontWeight.Bold, 0f, TypeScaling.Fixed) }])
        {
            StyleOverride = heading,
        });

        html.Should().Contain("font-size: calc(1.25 * var(--eq-rem))", "20dp as the paragraph's platform curve grows it, not as the run's own Fixed");
    }

    /// <summary>It keeps the paragraph's LINE BOX — a run that set its own line-height would open a
    /// gap above and below itself, which is a line, not a run.</summary>
    [Fact]
    public void ASizedRun_DoesNotSetItsOwnLineHeight()
    {
        var html = Render(new Text("", TypeRole.BodyM,
            spans: [new TextRun("x") { StyleOverride = TypeStyle.OfSize(13.5f, FontWeight.Regular, 0f, TypeScaling.Platform) }]));

        // The run's own style is inline (that is where font-size landed); the paragraph's
        // line-height rides an atomic class, so its absence HERE is the run staying silent about it.
        html.Should().Contain("font-size: clamp(6.75px, calc(0.84375 * var(--eq-rem)), 27px)").And.NotContain("line-height");
    }
}
