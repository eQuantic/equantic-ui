using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Spec S1 on the web realizer: group opacity → CSS opacity, the center-anchored Transform2D → the
/// CSS transform list (translate → rotate → scale, same order as the native matrix), aspect-ratio,
/// and align-self overriding the container's cross alignment. Values are pinned as the LITERAL
/// strings the TS lowering mirrors (hydration parity by class identity).
/// </summary>
public class S1StyleRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static string StyleOf(VisualNode node)
    {
        var element = WebRealizer.Lower(node, Theme);
        return element.Style!.ToCssString();
    }

    [Fact]
    public void Opacity_LowersToTheCssDeclaration()
    {
        StyleOf(new Primitives.Box(new BoxStyle { Opacity = 0.85f, Width = 10, Height = 10 }))
            .Should().Contain("opacity: 0.85");
    }

    [Fact]
    public void Transform_EmitsTheOrderedList_OnlyNonNeutralParts()
    {
        StyleOf(new Primitives.Box(new BoxStyle
        {
            Transform = Transform2D.Translate(4, -2).WithRotate(8).WithScale(1.05f),
            Width = 10, Height = 10,
        })).Should().Contain("transform: translate(4px, -2px) rotate(8deg) scale(1.05)");

        StyleOf(new Primitives.Box(new BoxStyle { Transform = Transform2D.Rotate(90), Width = 10, Height = 10 }))
            .Should().Contain("transform: rotate(90deg)")
            .And.NotContain("translate(").And.NotContain("scale(");
    }

    [Fact]
    public void AspectRatio_LowersToTheCssDeclaration()
    {
        StyleOf(new Primitives.Box(new BoxStyle { AspectRatio = 16f / 9f, Width = SizeValue.Fill }))
            .Should().Contain("aspect-ratio: 1.7778");
    }

    [Fact]
    public void AlignSelf_OverridesTheContainerCross_OnTheChildOnly()
    {
        var row = new Row(gap: Space.S2, cross: CrossAlign.End);
        row.Add(new Primitives.Box(new BoxStyle { Width = 10, Height = 10 }));
        row.Add(new Primitives.Box(new BoxStyle { Width = 10, Height = 10 }) { AlignSelf = CrossAlign.Start });

        var element = WebRealizer.Lower(row, Theme);
        var first = (HtmlElement)element.Children[0];
        var second = (HtmlElement)element.Children[1];

        first.Style!.ToCssString().Should().NotContain("align-self");
        second.Style!.ToCssString().Should().Contain("align-self: flex-start");
    }

    [Fact]
    public void S1Declarations_RideTheAtomicPipeline()
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Opacity = 0.5f,
            Transform = Transform2D.Rotate(8),
            AspectRatio = 1f,
            Width = SizeValue.Fill,
        }), Theme, TypeScale.None, sink);

        sink.Css.Should().Contain("{opacity:0.5}")
            .And.Contain("{transform:rotate(8deg)}")
            .And.Contain("{aspect-ratio:1}");
    }

    [Fact]
    public void MonoText_KeepsItsIndentation()
    {
        // Mono text is CODE: leading spaces are meaning, not formatting. HTML collapses them by
        // default, which turned every snippet on the site into a flat left-aligned block.
        var node = WebRealizer.Lower(
            new Text("    row.Add(child);", TypeRole.BodyM) { Mono = true }, PhotonTheme.Instance).Render();

        node.Attributes["style"].Should().Contain("white-space: pre-wrap");
    }

    [Fact]
    public void SingleLineMonoText_KeepsItsSpaces()
    {
        // In code the SPACES are content. `nowrap` collapses runs of them, so every indented line
        // of an editor drew at column zero on web while Photon — which paints literal glyph runs —
        // indented it correctly. `pre` refuses to wrap exactly like nowrap.
        var node = WebRealizer.Lower(
            new Text("    private int _count;", TypeRole.BodyM, maxLines: 1) { Mono = true },
            PhotonTheme.Instance).Render();

        node.Attributes["style"].Should().Contain("white-space: pre")
            .And.NotContain("white-space: nowrap");
    }

    [Fact]
    public void SingleLinePlainText_KeepsItsSpaces_AndStillTruncates()
    {
        // A line's spaces are content, as Photon draws them and Flutter's Text keeps them: a cell's entry
        // `  a` drew its `a` at the start while the measured caret stood two spaces in (#983).
        var node = WebRealizer.Lower(
            new Text("  a very  long label", TypeRole.BodyM, maxLines: 1), PhotonTheme.Instance).Render();

        node.Attributes["style"].Should().Contain("white-space: pre")
            .And.Contain("text-overflow: ellipsis")
            .And.NotContain("nowrap");
    }

    [Fact]
    public void SingleLinePlainText_WithABreak_StillFoldsItIntoTheLine()
    {
        // `pre` would break there and draw a second line the single line has no room for.
        var node = WebRealizer.Lower(
            new Text("first\nsecond", TypeRole.BodyM, maxLines: 1), PhotonTheme.Instance).Render();

        node.Attributes["style"].Should().Contain("white-space: nowrap");
    }

    [Fact]
    public void AScrollView_CannotBePushedWiderThanItsWindow()
    {
        // The node's whole promise: it IS the window its parent gives it. A flex item's min-width
        // defaults to auto, so one long line of code grew the scroller and every ancestor — the
        // playground's 1440px page laid out at 3134px instead of scrolling.
        var node = WebRealizer.Lower(
            new ScrollView(new Text("a very long single line", TypeRole.BodyM) { Mono = true },
                ScrollAxis.Horizontal,
                width: SizeValue.Fill),
            PhotonTheme.Instance).Render();

        var style = node.Attributes["style"]!;
        style.Should().Contain("overflow-x: auto")
            .And.Contain("min-width: 0")
            .And.Contain("max-width: 100%");
    }

    [Fact]
    public void FillMeansTheParentsExtent_NeverMore()
    {
        // A flex item's automatic minimum size overrides width, so a Fill row grew past its
        // parent to fit one long line — the playground's panes laid out at 3134px inside a
        // 1440px page. Fill only means what it says with the minimum pinned to zero.
        var row = WebRealizer.Lower(
            new Row(gap: 0, width: SizeValue.Fill, height: SizeValue.Fill), PhotonTheme.Instance).Render();

        row.Attributes["style"].Should().Contain("min-width: 0").And.Contain("min-height: 0");

        // A HUG row keeps its content-driven minimum — nothing changes for it.
        WebRealizer.Lower(new Row(gap: 0), PhotonTheme.Instance).Render()
            .Attributes["style"].Should().NotContain("min-width: 0");
    }
}
