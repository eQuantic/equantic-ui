using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the web writes for a border that states a cutout (#3011): no <c>border</c> and no <c>outline</c> of the box's own,
/// its room as padding, the line's values as custom properties its state rules set, and the pieces the shell's sheet places
/// by the anchor of the marked child. The pixels are the browser suite's to read.
/// </summary>
public class ABorderCutoutLoweringTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private static ColorToken Edge => Theme.Border;
    private static ColorToken Strong => Theme.BorderStrong;

    private static BoxStyle Field => new()
    {
        Padding = EdgeInsets.All(8),
        CornerRadius = new CornerRadii(4),
        Border = new Border(1, Edge) { Overlay = true },
        Focus = new StyleDiff { Border = new Border(2, Strong) { Overlay = true, Cutout = true } },
        Transition = new TransitionSpec(StyleChannels.Size, 200),
    };

    private static Primitives.Box Marked(BoxStyle style, VisualNode? inside = null) =>
        new(style, inside ?? new BorderCutout(new Primitives.Box(new BoxStyle { Width = 60, Height = 16 }), padding: 4));

    private static (RealizedElement Element, List<string> Written) Lowered(VisualNode node)
    {
        var sink = new StyleSink();
        var element = (RealizedElement)WebRealizer.Lower(node, Theme, TypeScale.None, sink);
        // A box a state resizes stands in a slot: the box is what draws.
        if (Has(element, "eq-slot")) element = (RealizedElement)element.Children[0];
        var written = new List<string>();
        foreach (var cls in (element.ClassName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            foreach (Match rule in Regex.Matches(sink.Css, $@"([^{{}}]*\.{Regex.Escape(cls)}(?![\w-])[^{{}}]*)\{{([^{{}}]*)\}}"))
            {
                var selector = rule.Groups[1].Value;
                var family = selector.Contains(":active") ? "pressed " : selector.Contains(":focus") ? "focus "
                    : selector.Contains(":hover") ? "hover "
                    : selector.Contains(StyleSink.CollapseMarker) ? "collapsed " : "";
                written.Add(family + rule.Groups[2].Value);
            }
        return (element, written);
    }

    private static IEnumerable<HtmlElement> All(HtmlElement element) =>
        element.Children.OfType<HtmlElement>().SelectMany(All).Prepend(element);

    private static bool Has(HtmlElement element, string cls) => (element.ClassName ?? "").Split(' ').Contains(cls);

    [Fact]
    public void ABoxWithAGap_DrawsItsLineByThePieces_AndItsRoomByPadding()
    {
        var (element, written) = Lowered(Marked(Field));

        Has(element, "eq-cut").Should().BeTrue();
        element.Children.OfType<HtmlElement>().Select(child => child.ClassName).Should().ContainInOrder(
            "eq-cut-rest", "eq-cut-start", "eq-cut-end", "eq-cut-top", "eq-cut-bottom");
        written.Should().NotContain(declaration => declaration.StartsWith("border:") || declaration.StartsWith("outline:")
            || declaration.StartsWith("focus border:") || declaration.StartsWith("focus outline:"));
        written.Should().Contain("--eq-cut-t:1px", "--eq-cut-pad:4px", "--eq-cut-p:0", "focus --eq-cut-t:2px", "focus --eq-cut-p:1");
        written.Should().Contain(declaration => declaration.StartsWith("transition:") && declaration.Contains("--eq-cut-p "),
            "the gap glides on the geometry channel");
        All(element).Count(node => Has(node, "eq-cut-mark")).Should().Be(1);
    }

    [Fact]
    public void AnInsideBorderKeepsItsRoom_AsPadding()
    {
        var style = new BoxStyle { Padding = EdgeInsets.All(8), Border = new Border(2, Edge) { Cutout = true } };

        Lowered(Marked(style)).Written.Should().Contain("padding:10px 10px 10px 10px")
            .And.NotContain(declaration => declaration.StartsWith("border:"));
    }

    [Fact]
    public void AMarkIsClaimedByTheNearestBoxThatStatesACutout_ThroughABoxThatDoesNot()
    {
        var mark = new BorderCutout(new Primitives.Box(new BoxStyle { Width = 60, Height = 16 }));
        var (element, _) = Lowered(Marked(Field, new Primitives.Box(new BoxStyle(), mark)));

        All(element).Count(node => Has(node, "eq-cut-mark")).Should().Be(1);
    }

    [Fact]
    public void AMarkNoBoxClaims_IsItsChildAlone()
    {
        var (element, _) = Lowered(Marked(new BoxStyle { Border = new Border(1, Edge) }));

        All(element).Should().NotContain(node => Has(node, "eq-cut-mark") || Has(node, "eq-cut"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACutoutWithNothingToMakeWayFor_IsRefused(bool behindAnOverlay)
    {
        VisualNode inside = new Primitives.Box(new BoxStyle { Width = 40 });
        if (behindAnOverlay)
            inside = new Overlay(new BorderCutout(inside));

        var lower = () => Lowered(new Primitives.Box(Field, inside));

        lower.Should().Throw<InvalidOperationException>().WithMessage("*Border.Cutout*BorderCutout*");
    }

    /// <summary>The sheet keeps a gap off a corner and a side, at the reading direction's own ends (#3011): the pieces are
    /// placed by logical insets alone, so a right to left page's gap follows its child.</summary>
    [Fact]
    public void TheSheet_KeepsAGapClearOfCornersAndSides_FromTheReadingDirectionsStart()
    {
        var css = ThemeStylesheet.Generate(Theme);
        const string radius = "min(var(--eq-cut-x), anchor-size(--eq-cut-box height) / 2)";

        css.Should().Contain($"calc(max({radius}, var(--eq-cut-s)) - var(--eq-cut-o))")
            .And.Contain($"calc(max({radius}, var(--eq-cut-e)) - var(--eq-cut-o))")
            .And.Contain(".eq-cut > .eq-cut-top, .eq-cut > .eq-cut-bottom { inset-inline-start: min(max(")
            .And.Contain("@supports not (anchor-scope: --eq-cut)");
    }

    /// <summary>Every length the pieces compute with carries its unit: a square box with a border drawn over it writes
    /// zeros, and a unitless zero inside <c>calc</c> drops the declaration that reads it, so no piece was placed.</summary>
    [Fact]
    public void AZeroLength_CarriesItsUnit()
    {
        var style = new BoxStyle { Border = new Border(1, Edge) { Overlay = true, Cutout = true } };

        Lowered(Marked(style, new BorderCutout(new Primitives.Box(new BoxStyle { Width = 60, Height = 16 }))))
            .Written.Should().Contain("--eq-cut-o:0px", "--eq-cut-x:0px", "--eq-cut-pad:0px");
    }

    /// <summary>A cut box draws its states' borders by its pieces, so none of its shadow lists reads the slot a plain box
    /// draws a state's inset side in: no rule of its declares that property, and a list that reads it is dropped.</summary>
    [Fact]
    public void AStatesWiderSide_LeavesACutBoxsShadowListsWithNoBorderSlot()
    {
        var style = new BoxStyle
        {
            Elevation = 1,
            Border = new Border(1, Edge),
            Focus = new StyleDiff { Border = new Border(2, Strong) { Cutout = true } },
        };

        Lowered(Marked(style)).Written.Should().Contain(declaration => declaration.StartsWith("box-shadow:"))
            .And.NotContain(declaration => declaration.Contains("--eq-border-inset"));
    }

    /// <summary>A line drawn inside the box's edge is under the box's content, which the box holds in itself; a line drawn
    /// over the box, or on or outside its edge, is over it, and a box of one holds none of its content.</summary>
    [Theory]
    [InlineData("inside", true)]
    [InlineData("inside on focus", true)]
    [InlineData("overlaid", false)]
    [InlineData("centred", false)]
    [InlineData("outside", false)]
    public void OnlyALineDrawnInsideTheEdge_HoldsTheBoxsContentInIt(string drawn, bool holds)
    {
        var overlaid = new Border(1, Edge) { Overlay = true, Cutout = true };
        var style = new BoxStyle
        {
            Border = drawn switch
            {
                "inside" => new Border(1, Edge) { Cutout = true },
                "centred" => new Border(1, Edge) { Align = BorderAlign.Center, Cutout = true },
                "outside" => new Border(1, Edge) { Align = BorderAlign.Outside, Cutout = true },
                _ => overlaid,
            },
            Focus = drawn == "inside on focus" ? new StyleDiff { Border = new Border(2, Strong) { Cutout = true } } : null,
        };

        Has(Lowered(Marked(style)).Element, "eq-cut-under").Should().Be(holds);
    }

    [Fact]
    public void TheSheet_IsolatesOnlyTheBoxThatHoldsItsLineUnderItsContent()
    {
        var css = ThemeStylesheet.Generate(Theme);

        css.Should().Contain(".eq-cut-under { isolation: isolate; }");
        Regex.Match(css, @"\.eq-cut \{[^}]*\}").Value.Should().Contain("anchor-scope").And.NotContain("isolation");
    }

    /// <summary>A state of the corners alone says what they change and nothing of the border, which the state under it may
    /// have stated: its gap stays open and its line stands. How far the line reaches outside the box is the active
    /// border's, so the radius is grown by it where it is read.</summary>
    [Fact]
    public void AStateOfTheCornersAlone_WritesItsCorners_AndNothingElseOfTheLine()
    {
        var style = Field with
        {
            Focus = new StyleDiff { Border = new Border(2, Strong) { Align = BorderAlign.Outside, Cutout = true } },
            Pressed = new StyleDiff { CornerRadius = new CornerRadii(12) },
        };

        var written = Lowered(Marked(style)).Written;

        written.Where(declaration => declaration.StartsWith("pressed ")).Should().BeEquivalentTo(
            "pressed --eq-cut-r:calc(12px + var(--eq-cut-o))", "pressed --eq-cut-x:calc(12px + var(--eq-cut-o))",
            "pressed border-radius:12px");
        written.Should().Contain("--eq-cut-r:calc(4px + var(--eq-cut-o))", "focus --eq-cut-o:2px");
        written.Should().NotContain(declaration => declaration.StartsWith("focus --eq-cut-r:"),
            "a state of a border alone leaves the corners to whatever states them");
    }

    /// <summary>A state that only shrinks the box holds its corners to the size it takes, and the line's with them.</summary>
    [Fact]
    public void AStateOfTheSizeAlone_WritesTheCornersItHolds()
    {
        var style = new BoxStyle
        {
            Width = 200,
            Height = 56,
            CornerRadius = new CornerRadii(999),
            Border = new Border(1, Edge) { Overlay = true, Cutout = true },
            Hover = new StyleDiff { Height = 24 },
            Pressed = new StyleDiff { CornerRadius = new CornerRadii(999) },
        };

        var written = Lowered(Marked(style)).Written;

        written.Should().Contain("--eq-cut-r:calc(28px + var(--eq-cut-o))");
        written.Where(declaration => declaration.StartsWith("hover "))
            .Should().Contain("hover --eq-cut-r:calc(12px + var(--eq-cut-o))", "hover border-radius:12px");
    }

    /// <summary>A collapsed look's colour is blended into the properties the pieces read, and not into a border or an
    /// outline the box does not draw; its corners are the line's too.</summary>
    [Fact]
    public void ACollapsedLook_IsBlendedWhereThePiecesReadIt()
    {
        var line = new Border(1, Edge) { Overlay = true, Cutout = true };
        var style = new BoxStyle
        {
            CornerRadius = new CornerRadii(4),
            Border = line,
            Collapsed = new StyleDiff { Border = line.WithColor(Strong), CornerRadius = new CornerRadii(8) },
        };

        var written = Lowered(Marked(style)).Written.Where(declaration => declaration.StartsWith("collapsed ")).ToList();

        written.Should().Contain(declaration => declaration.StartsWith("collapsed --eq-cut-cb:color-mix("));
        written.Should().Contain(declaration => declaration.StartsWith("collapsed --eq-cut-ci:color-mix("));
        written.Should().Contain("collapsed --eq-cut-r:calc(calc(4px + 4px * var(--eq-collapse, 0)) + var(--eq-cut-o))");
        written.Should().NotContain(declaration => declaration.StartsWith("collapsed border-color:")
            || declaration.StartsWith("collapsed outline-color:"));
    }
}
