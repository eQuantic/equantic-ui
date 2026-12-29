using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>Spec A6 web lowering: native browser scrolling (overflow auto on the axis, hidden cross).</summary>
public class ScrollViewRealizerTests
{
    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, PhotonTheme.Instance).Render();

    [Fact]
    public void Vertical_LowersToOverflowYAuto()
    {
        var node = Render(new ScrollView(new Primitives.Text("content")) { Height = SizeValue.Fixed(100) });
        var style = node.Attributes["style"]!;
        style.Should().Contain("height: 100px");
        // CROSS-PIN: the same fragment the TS lowering emits (canonical order overflow-x before -y).
        style.Should().Contain("overflow-x: hidden; overflow-y: auto");
    }

    [Fact]
    public void Horizontal_LowersToOverflowXAuto()
    {
        Render(new ScrollView(new Primitives.Text("row"), ScrollAxis.Horizontal))
            .Attributes["style"].Should().Contain("overflow-x: auto; overflow-y: hidden");
    }

    /// <summary>
    /// Content that fills its viewport (#1143) is a flex line on the scroller's axis: the child grows to the
    /// scroller's content box, which leaves a scrollbar that takes space out, never shrinks under its content,
    /// and is stretched across. CROSS-PIN with the TS twin (scroll-viewport.spec.ts).
    /// </summary>
    [Fact]
    public void AViewportFilledByItsChild_LaysItOutAsAGrowingFlexItem()
    {
        var vertical = Render(new ScrollView(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill }))
        {
            Height = SizeValue.Fixed(100),
            FillViewport = true,
        });
        vertical.Attributes["style"].Should().Contain("display: flex").And.Contain("flex-direction: column");
        vertical.Children[0].Attributes["style"].Should().Contain("flex-grow: 1").And.Contain("flex-shrink: 0");

        var sideways = Render(new ScrollView(new Primitives.Box(new BoxStyle { Height = 20 }), ScrollAxis.Horizontal)
        {
            FillViewport = true,
        });
        sideways.Attributes["style"].Should().Contain("display: flex").And.NotContain("align-items", "the line's stretch gives it the breadth");
        sideways.Children[0].Attributes["style"].Should().Contain("flex: 1 0 max-content")
            .And.Contain("display: grid", "the room it stands in stretches it both ways");
    }

    /// <summary>
    /// What a horizontal scroll view holds is as wide as it takes and at least as wide as the view, whether it fills the viewport
    /// or not (#2938): as a block it stopped at the view's end, and there was nothing to scroll to. The room it stands in says so:
    /// what it holds is lowered as anywhere else, and keeps its own height. CROSS-PIN with the TS twin (scroll-viewport.spec.ts).
    /// </summary>
    [Fact]
    public void AHorizontalScrollView_GivesWhatItHoldsTheWidthItTakes()
    {
        var line = () => new Primitives.Text("a line of a log", maxLines: 1);
        var node = Render(new ScrollView(line(), ScrollAxis.Horizontal));

        node.Attributes["style"].Should().Contain("display: flex").And.NotContain("flex-direction");
        node.Children[0].Attributes["style"].Should().Be("flex: 1 0 max-content");
        node.Children[0].Children[0].Attributes["style"].Should().Be(Render(line()).Attributes["style"]);
    }

    /// <summary>A width it states stands, and so does the most it says it may be.</summary>
    [Fact]
    public void AHorizontalScrollView_LeavesAWidthItsChildStates()
    {
        Render(new ScrollView(new Primitives.Box(new BoxStyle { Width = 500 }), ScrollAxis.Horizontal))
            .Children[0].Children[0].Attributes["style"].Should().Contain("width: 500px").And.NotContain("max-width");

        Render(new ScrollView(new Primitives.Box(new BoxStyle { MaxWidth = 500 }), ScrollAxis.Horizontal))
            .Children[0].Children[0].Attributes["style"].Should().Contain("max-width: 500px").And.NotContain("; width");
    }

    /// <summary>
    /// A box that fills a sideways view and states the least it may be has no room around it (#2722): it is as wide as the
    /// wider of the two, and a room as wide as what it holds would draw every text in it on one line. One that states no least
    /// width has the room, and so does every other view. CROSS-PIN with the TS twin (scroll-viewport.spec.ts).
    /// </summary>
    [Theory]
    [InlineData(300, true, true)]
    [InlineData(0, true, false)]
    [InlineData(300, false, false)]
    public void ABoxThatFillsASidewaysView_AndStatesItsLeastWidth_IsItsOwnRoom(int least, bool fills, bool alone)
    {
        var node = Render(new ScrollView(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, MinWidth = least }), ScrollAxis.Horizontal)
        {
            FillViewport = fills,
        });

        node.Children[0].Attributes["style"]!.Contains("max-content").Should().Be(!alone);
        if (alone)
            node.Children[0].Attributes["style"].Should().Contain("width: 100%").And.Contain("min-width: 300px")
                .And.Contain("flex-grow: 1").And.Contain("flex-shrink: 0");
    }

    /// <summary>A box that fills and states its least width says so by its class, for whatever draws it stands between it and the
    /// view: the theme's rule has it ask the room of a filled view for no more than it states. A line in one is as long as it is in a
    /// view that does not fill its viewport, and where the outermost element of the view takes its width from what it holds
    /// (#2938). CROSS-PIN with the TS twin.</summary>
    [Theory]
    [InlineData(true, 300, "eq-box eq-fill-least")]
    [InlineData(true, 0, "eq-box")]
    [InlineData(false, 300, "eq-box")]
    public void ABoxThatFills_AndStatesItsLeastWidth_SaysSoByItsClass(bool fills, int least, string classes)
    {
        var box = new Primitives.Box(new BoxStyle { Width = fills ? SizeValue.Fill : SizeValue.Hug, MinWidth = least }, new Text("A row", TypeRole.BodyM));

        Render(box).Attributes["class"].Should().Be(classes);
        ThemeStylesheet.Generate(PhotonTheme.Instance).Should().Contain(":where(.eq-own-room) { --eq-fills: inline-size; --eq-least: none; }")
            .And.MatchRegex(@":where\(\.eq-own-room\.eq-[a-z0-9]+\) \{ --eq-least: initial; --eq-outermost: none; \}")
            .And.MatchRegex(@"\.eq-own-room\)\):where\(:not\(\.eq-[a-z0-9]+, \.eq-[a-z0-9]+\)\) \{ --eq-least: var\(--eq-outermost, inherit\); \}")
            .And.Contain(".eq-fill-least { contain: var(--eq-least, var(--eq-fills, none)); }");
    }

    /// <summary>The room is as wide as what it holds, and a browser gives a picture or a frame that fills 300 pixels of its own:
    /// each carries the class the theme's rule finds inside a room, and one that states its width does not (#2938). CROSS-PIN with
    /// the TS twin.</summary>
    [Theory]
    [MemberData(nameof(PicturesAndFrames))]
    public void WhatFillsWithAWidthOfTheBrowsers_CarriesTheClassARoomFindsItBy(VisualNode picture, string? classes)
    {
        var room = Render(new ScrollView(picture, ScrollAxis.Horizontal)).Children[0];

        Named(room).Should().Be("eq-own-room");
        Named(room.Children[0]).Should().Be(classes);
        ThemeStylesheet.Generate(PhotonTheme.Instance).Should().Contain(":where(.eq-own-room) { --eq-fills: inline-size;")
            .And.Contain(".eq-fill-w { contain: var(--eq-fills, none); }");
    }

    /// <summary>The theme's rule reads a share by what every share writes, so an item of a row that takes none says so, at any
    /// shrink and basis: a picture in it has no other width than its own (#2938). CROSS-PIN with the TS twin.</summary>
    [Theory]
    [InlineData(0, 0, 1, true)]
    [InlineData(0, 0, 2, true)]
    [InlineData(0, 120, 1, true)]
    [InlineData(1, 0, 1, false)]
    public void AnItemOfARowThatTakesNoShare_SaysSo(int flex, float basis, int shrink, bool own)
    {
        bool SaysSo(VisualNode line) =>
            (Render(line).Children[0].Attributes.GetValueOrDefault("class") ?? "").Split(' ').Contains("eq-own-width");

        SaysSo(new Row { new Flexible(new Text("x"), flex, basis, shrink) }).Should().Be(own);
        SaysSo(new Column { new Flexible(new Text("x"), flex, basis, shrink) }).Should().BeFalse();
    }

    public static TheoryData<VisualNode, string?> PicturesAndFrames() => new()
    {
        { new Canvas(_ => { }), "eq-ink eq-fill-w" },
        { new Canvas(_ => { }) { OnPointerDown = _ => { } }, "eq-fill-w" },
        { new Canvas(_ => { }, 96, 48), "eq-ink" },
        { new Drawing(SvgDocument.Parse("<svg viewBox=\"0 0 24 12\"/>"), SizeValue.Fill), "eq-ink eq-fill-w" },
        { new Drawing(SvgDocument.Parse("<svg viewBox=\"0 0 24 12\"/>"), 240), "eq-ink" },
        { new Primitives.Image("/a.jpg", SizeValue.Fill, 40), "eq-ink eq-fill-w" },
        { new Primitives.Image("/a.jpg", 240, 40), "eq-ink" },
        { new WebFrame(WebContent.Url("/map"), "Map"), "eq-fill-w" },
        { new WebFrame(WebContent.Url("/map"), "Map", width: 240), null },
    };

    /// <summary>The classes an element was given a name for, without the ones hashed from its style.</summary>
    private static string? Named(HtmlNode node) =>
        node.Attributes.GetValueOrDefault("class") is { } all
        && string.Join(' ', all.Split(' ').Where(name => name is "eq-ink" || name.Count(letter => letter == '-') > 1)) is { Length: > 0 } named
            ? named
            : null;

    /// <summary>A length the child states on the scroll axis stands, as on Photon: it does
    /// not grow (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AViewportFilledByItsChild_KeepsALengthTheChildStates()
    {
        var node = Render(new ScrollView(new Primitives.Box(new BoxStyle { Width = 40 }), ScrollAxis.Horizontal)
        {
            FillViewport = true,
        });

        node.Children[0].Children[0].Attributes["style"].Should().Contain("width: 40px").And.NotContain("100%");
    }

    /// <summary>The window's own size stands too, which lowers to a bare <c>100vh</c> with no inset (found by
    /// Copilot reviewing #1158). CROSS-PIN with the TS twin.</summary>
    [Fact]
    public void AViewportFilledByAWindowSizedChild_KeepsTheWindowsSize()
    {
        var node = Render(new ScrollView(new Primitives.Box(new BoxStyle { Height = SizeValue.WindowMinus(0) }))
        {
            Height = SizeValue.Fixed(1000),
            FillViewport = true,
        });

        node.Children[0].Attributes["style"].Should().Contain("height: 100vh").And.NotContain("flex-grow");
    }

    /// <summary>A <see cref="Pinned"/> is as tall as its content whatever holds it, a viewport that is filled included, as on
    /// Photon (#2590). CROSS-PIN with the TS twin.</summary>
    [Fact]
    public void AViewportFilledByAPinned_LeavesItAsTallAsItsContent()
    {
        var node = Render(new ScrollView(new Pinned(new Primitives.Box(new BoxStyle { Height = SizeValue.Fill })))
        {
            Height = SizeValue.Fixed(100),
            FillViewport = true,
        });

        node.Children[0].Attributes["style"].Should().Contain("height: fit-content").And.Contain("flex-shrink: 0")
            .And.NotContain("flex-grow");
    }

    /// <summary>Each arm of an adaptive child is the line's item, since the gates are display:contents and a
    /// grow on one does nothing (found by Copilot reviewing #1158). CROSS-PIN with the TS twin.</summary>
    [Fact]
    public void AViewportFilledByAnAdaptiveChild_GrowsEachArm()
    {
        var node = Render(new ScrollView(new AdaptiveNode(
            new Primitives.Box(new BoxStyle { Width = SizeValue.Fill }),
            expanded: new Primitives.Box(new BoxStyle { Width = SizeValue.Fill })))
        {
            Height = SizeValue.Fixed(100),
            FillViewport = true,
        });

        var arms = Descendants(node).Where(n => n.Attributes.TryGetValue("style", out var style)
            && style!.Contains("width: 100%")).ToList();
        arms.Should().HaveCount(2);
        arms.Should().OnlyContain(arm => arm.Attributes["style"]!.Contains("flex-grow: 1"));
    }

    /// <summary>Through a wrapper that draws no box, an InView's, the item is the box inside, since a grow on a
    /// display:contents element does nothing (found by Copilot reviewing #1158). CROSS-PIN with the TS twin.</summary>
    [Fact]
    public void AViewportFilledThroughAWrapperThatDrawsNoBox_GrowsTheBoxInside()
    {
        var node = Render(new ScrollView(new InView(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill }), _ => { }))
        {
            Height = SizeValue.Fixed(100),
            FillViewport = true,
        });

        var box = Descendants(node).Single(n => n.Attributes.TryGetValue("style", out var style) && style!.Contains("width: 100%"));
        box.Attributes["style"].Should().Contain("flex-grow: 1").And.Contain("flex-shrink: 0");
    }

    private static IEnumerable<HtmlNode> Descendants(HtmlNode node) =>
        node.Children.SelectMany(child => new[] { child }.Concat(Descendants(child)));

    [Fact]
    public void AViewportNotFilled_LaysItsChildOutAsABlock()
    {
        var node = Render(new ScrollView(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill })) { Height = SizeValue.Fixed(100) });

        node.Attributes["style"].Should().NotContain("display: flex");
        node.Children[0].Attributes["style"].Should().NotContain("flex-grow");
    }
}
