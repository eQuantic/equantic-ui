using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Theme = eQuantic.UI.Primitives.Theme;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every member of the layout vocabulary that takes a distance, given a step (#2468): the web writes the variable the
/// nearest scale declares, or a <c>calc</c> of it, and never the px the default scale would make of it. The runtime's twin
/// writes the same text, which the <c>space-*</c> cases of the parity fixture compare. A literal is the px it always was.
/// </summary>
public class LayoutVocabularySpaceTests
{
    private static readonly IAppTheme App = PhotonTheme.Instance;
    private static readonly Space S4 = new(SpaceStep.S4, 1);
    private static readonly Space TwiceS2 = 2 * new Space(SpaceStep.S2, 1);

    private static Box Leaf() => new(new BoxStyle { Width = 40, Height = 40 });

    /// <summary>What <paramref name="node"/> is drawn with in a section on a grid of six: its rules and its markup.</summary>
    private static string Drawn(VisualNode node)
    {
        var sink = new StyleSink();
        var html = HtmlRenderer.RenderNode(
            WebRealizer.Lower(new Theme(App.With(spacing: SpaceScale.OnGrid(6)), node), App, styles: sink).Render());
        return sink.Css + html;
    }

    public static TheoryData<string, Func<VisualNode>, string[]> Members => new()
    {
        { "Row.Gap", () => new Row(gap: S4) { Leaf() }, ["gap:var(--eq-space-s4)"] },
        { "Column.Gap", () => new Column(gap: TwiceS2) { Leaf() }, ["gap:calc(var(--eq-space-s2) * 2)"] },
        { "Row.RunGap", () => new Row(gap: S4, wrap: true, runGap: TwiceS2) { Leaf() }, ["gap:calc(var(--eq-space-s2) * 2) var(--eq-space-s4)"] },
        { "Column.RunGap", () => new Column(gap: 4, wrap: true, runGap: S4) { Leaf() }, ["gap:4px var(--eq-space-s4)"] },
        { "Row.Padding", () => new Row(padding: EdgeInsets.All(S4)) { Leaf() },
            ["padding:var(--eq-space-s4) var(--eq-space-s4) var(--eq-space-s4) var(--eq-space-s4)"] },
        { "BoxStyle.Padding", () => new Box(new BoxStyle { Padding = new EdgeInsets(S4, 8, 2, TwiceS2) }, Leaf()),
            ["padding-block:8px calc(var(--eq-space-s2) * 2)", "padding-inline:var(--eq-space-s4) 2px"] },
        { "Grid.Gap", () => new Grid([GridTrack.Flex(1)], gap: S4) { Leaf() }, ["gap:var(--eq-space-s4)"] },
        { "Grid.RowGap", () => new Grid([GridTrack.Flex(1)], gap: S4, rowGap: TwiceS2) { Leaf() },
            ["gap:calc(var(--eq-space-s2) * 2) var(--eq-space-s4)"] },
        { "Spacer.FixedLength in a Row", () => new Row { Spacer.Fixed(S4) }, ["width:var(--eq-space-s4)"] },
        { "Spacer.FixedLength in a Column", () => new Column { Spacer.Fixed(TwiceS2) }, ["height:calc(var(--eq-space-s2) * 2)"] },
        { "Positioned", () => new Primitives.Stack { Children = { new Positioned(Leaf(), top: S4, start: -S4), new Positioned(Leaf(), end: TwiceS2, bottom: 6) } },
            ["top:var(--eq-space-s4)", "inset-inline-start:calc(var(--eq-space-s4) * -1)", "inset-inline-end:calc(var(--eq-space-s2) * 2)", "bottom:6px"] },
        { "Positioned beside a fraction", () => new Primitives.Stack { Children = { new Positioned(Leaf(), top: S4, start: -S4) { TopFraction = 0.5f, StartFraction = 0.3f } } },
            ["top:calc(50% + var(--eq-space-s4))", "inset-inline-start:calc(30% - var(--eq-space-s4))"] },
        { "Pinned.Offset", () => new Pinned(Leaf(), S4), ["top:var(--eq-space-s4)"] },
        { "Pinned.Offset that collapses", () => new Pinned(Leaf(), TwiceS2) { CollapseExtent = 40 }, ["top:calc(calc(var(--eq-space-s2) * 2) - 40px)"] },
        { "Anchored.Gap", () => new Anchored(Leaf(), Leaf(), gap: S4, open: true), ["margin-top:var(--eq-space-s4)"] },
        { "Anchored.Gap on hover", () => new Anchored(Leaf(), Leaf(), AnchorPlacement.TopStart, gap: S4, openOnHover: true), ["padding-bottom:var(--eq-space-s4)"] },
        { "Anchored.Gap at a point", () => new Anchored(Leaf(), Leaf(), at: new Point(3, 5), gap: S4, open: true),
            ["margin-left:var(--eq-space-s4)", "margin-top:var(--eq-space-s4)"] },
        { "SafeArea.Extra", () => new SafeArea(Leaf(), SafeEdges.Top) { Extra = new EdgeInsets(S4, TwiceS2, 0, 8) },
            ["calc(env(safe-area-inset-top, 0px) + calc(var(--eq-space-s2) * 2))", "var(--eq-space-s4)"] },
        { "Divider.LeadingInset", () => new Divider(DividerInset.Leading) { LeadingInset = S4 }, ["padding-inline:var(--eq-space-s4) 0"] },
        // The controller divides the pointer's travel by an indent, so it is the number the section's scale gives it.
        { "Sortable.Indent", () => Outline(), ["data-eq-sort-indent=\"24\""] },
    };

    private static Sortable Outline() => new(new Column { new SortableItem(Leaf(), "a") }, "outline", _ => { }) { Indent = S4 };

    [Theory]
    [MemberData(nameof(Members))]
    public void AStepInAMember_IsWrittenOnTheScaleInEffect(string member, Func<VisualNode> node, string[] css)
    {
        var drawn = Drawn(node());

        foreach (var declaration in css) drawn.Should().Contain(declaration, member);
    }

    /// <summary>An indent is a number, so nothing in the cascade puts it right: each list reads the scale where it stands.</summary>
    [Fact]
    public void TwoListsInTwoSections_EachIndentsOnItsOwnScale()
    {
        var html = HtmlRenderer.RenderNode(WebRealizer.Lower(new Column
        {
            Outline(),
            new Theme(App.With(spacing: SpaceScale.OnGrid(6)), new Column { Outline(), new Theme(App.With(spacing: SpaceScale.OnGrid(8)), Outline()), Outline() }),
            Outline(),
        }, App).Render());

        System.Text.RegularExpressions.Regex.Matches(html, "data-eq-sort-indent=\"([^\"]*)\"").Select(match => match.Groups[1].Value)
            .Should().Equal("16", "24", "32", "24", "16");
    }

    /// <summary>A literal is the dp it says under every scale, and sums in px where the sum is known.</summary>
    [Fact]
    public void ALiteralInAMember_IsItsPx_InAnySection()
    {
        Drawn(new Row(gap: Space.S4, padding: EdgeInsets.All(Space.S2)) { Leaf() }).Should()
            .Contain("gap:16px").And.Contain("padding:8px 8px 8px 8px").And.NotContain("var(--eq-space-s4)");
        Drawn(new Pinned(Leaf(), 56) { CollapseExtent = 144 }).Should().Contain("top:-88px");
    }
}
