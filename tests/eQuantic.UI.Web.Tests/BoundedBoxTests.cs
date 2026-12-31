using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A box that states a least height or a greatest one, and no height, bounds its child as the layout engine does. What
/// asks for all of it is laid out in one row that shares the box's height, so it is as tall as the box (#3108), and what
/// asks for none keeps the content height a block gave it, in a column whose child a cap may shrink. As a block, a
/// <c>height: 100%</c> resolved against no height: a scroller grew with its content inside a box that clipped it and
/// scrolled nothing (defect 4 of docs/CODE-EDITOR-PLAN.md, measured at 2844px inside 520), and a list's row drew at its
/// top. The lowering the TypeScript twin writes is pinned by the parity fixture's <c>capped-scroller</c> and
/// <c>least-height-*</c>, and what a browser draws of it by <c>tests/e2e/tests/least-height.spec.ts</c>.
/// </summary>
public class BoundedBoxTests
{
    private static HtmlStyle? StyleOf(VisualNode node) =>
        WebRealizer.Lower(node, PhotonTheme.Instance).Style;

    /// <summary>What the box holds, through what draws no box: one element, or one for each arm of an adaptive node.</summary>
    private static List<HtmlStyle?> HeldIn(VisualNode box)
    {
        return [.. Drawn(WebRealizer.Lower(box, PhotonTheme.Instance)).Select(element => element.Style)];

        static IEnumerable<HtmlElement> Drawn(HtmlElement around) => around.Children.OfType<HtmlElement>().SelectMany(inner =>
            inner.Style?.Display == Display.Contents || inner is IAdaptiveGated { AdaptiveGate: not null } ? Drawn(inner) : [inner]);
    }

    private static ScrollView Scroller() => new(new Text("line", TypeRole.BodyM));

    private static Row Filling() => new(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };

    /// <summary>What asks for all the height, by what it is: a scroller, a row, a component that builds one, and an adaptive
    /// node whose arms all do.</summary>
    public static TheoryData<string> Fillers => ["a scroller", "a row", "a component", "an adaptive node"];

    private static VisualNode Filler(string name) => name switch
    {
        "a scroller" => Scroller(),
        "a row" => Filling(),
        "a component" => new Held(Filling()),
        _ => new AdaptiveNode(Filling(), Filling()),
    };

    private sealed class Held(VisualNode child) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => child;
    }

    [Theory]
    [MemberData(nameof(Fillers))]
    public void WhatAsksForAllTheHeight_IsLaidOutInARowThatSharesIt(string name)
    {
        foreach (var bounds in (BoxStyle[])
                 [
                     new() { MaxHeight = 120 }, new() { MinHeight = 60 }, new() { MinHeight = 60, MaxHeight = 120 },
                     new() { Height = SizeValue.Fill, MinHeight = 60 },
                 ])
        {
            var style = StyleOf(new Box(bounds, Filler(name)))!;

            style.Display.Should().Be(Display.Grid);
            style.FlexDirection.Should().BeNull();
            style.GridTemplateRows.Should().Be("minmax(0, 1fr)", "it takes the least height, and never more than the greatest");
            style.GridTemplateColumns.Should().Be("100%", "the column is the box's width, as a block's is");
            style.JustifyItems.Should().BeNull();
        }
    }

    /// <summary>A button is as wide as what it holds in a block too, and a grid would stretch it. A link is a block.</summary>
    [Fact]
    public void AControl_KeepsItsOwnWidth()
    {
        var hugs = new Pressable(new Box(new BoxStyle { Width = 40, Height = SizeValue.Fill }), () => { }, "Press");
        var fills = new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }), () => { }, "Press");

        HeldIn(new Box(new BoxStyle { MinHeight = 60 }, hugs)).Should().ContainSingle().Which!.JustifySelf.Should().Be("start");
        HeldIn(new Box(new BoxStyle { MinHeight = 60 }, fills)).Should().ContainSingle().Which!.JustifySelf.Should()
            .BeNull("it asks for the width itself");
        HeldIn(new Box(new BoxStyle { MinHeight = 60 }, new Link("/one", new Box(new BoxStyle { Width = 40, Height = SizeValue.Fill }))))
            .Should().ContainSingle().Which!.JustifySelf.Should().BeNull("a block of its own is as wide as the box");
    }

    /// <summary>The server's page holds every arm, and each keeps the width it would have alone: the box said it for all of
    /// them, so an arm that states no width was drawn as wide as what it held, beside one that states its own.</summary>
    [Fact]
    public void EachArmOfAnAdaptiveNode_AnswersForItsOwnWidth()
    {
        var control = new Pressable(new Box(new BoxStyle { Width = 40, Height = SizeValue.Fill }), () => { }, "Press");
        var auto = new Row(gap: 0) { Height = SizeValue.Fill };
        var box = new Box(new BoxStyle { MinHeight = 60 }, new AdaptiveNode(Filling(), auto, control));

        StyleOf(box)!.JustifyItems.Should().BeNull("it would be every arm's");
        HeldIn(box).Select(arm => (arm!.Width, arm.JustifySelf)).Should().Equal(("100%", null), (null, null), (null, "start"));
    }

    /// <summary>One arm that fills is enough for the box to share its height, since the server cannot know which one the window
    /// shows: where every arm had to, the row stood at the top until the page hydrated and held it alone. An arm that states
    /// no height keeps its own, and one that cuts what it holds is no taller than a cap.</summary>
    [Fact]
    public void AnArmThatStatesNoHeight_KeepsItsOwn_BesideOneThatFills()
    {
        var clipped = new Box(new BoxStyle { Clip = true }, new Text("line", TypeRole.BodyM));
        var box = new Box(new BoxStyle { MinHeight = 60, MaxHeight = 120 }, new AdaptiveNode(new Row(gap: 0), clipped, Filling()));

        StyleOf(box)!.Display.Should().Be(Display.Grid);
        HeldIn(box).Select(arm => (arm!.Height, arm.AlignSelf, arm.MaxHeight)).Should()
            .Equal((null, "start", null), (null, "start", "100%"), ("100%", null, null));
        StyleOf(new Box(new BoxStyle { MinHeight = 60 }, new AdaptiveNode(new Row(gap: 0), new Row(gap: 0))))!.Display.Should()
            .BeNull("no arm fills the box");
    }

    private static HtmlStyle BesideOneThatFills(BoxStyle box, VisualNode arm) =>
        HeldIn(new Box(box, new AdaptiveNode(arm, Filling())))[0] ?? new HtmlStyle();

    private static Pressable Control() => new(new Text("line", TypeRole.BodyM), () => { }, "Press");

    private static Box Clipped(SizeValue cap = default) =>
        new(new BoxStyle { Clip = true, MaxHeight = cap }, new Text("line", TypeRole.BodyM));

    /// <summary>Alone, an arm that does not fill is laid out by the flex column a capped box is, which stretches it over the
    /// box's width and shrinks what states a height or cuts what it holds. Beside one that fills it was laid out as in a block,
    /// so a button was as wide as its words until the page hydrated, and what the window's height is of stood past the cap.</summary>
    [Fact]
    public void AnArmThatDoesNotFill_IsLaidOutAsInAColumn_UnderACap()
    {
        var capped = new BoxStyle { MaxHeight = 120, Padding = EdgeInsets.All(8), Border = new Border(1, PhotonTheme.Instance.Border) };

        BesideOneThatFills(capped, Control()).JustifySelf.Should().BeNull("a column stretches it");
        BesideOneThatFills(capped, new Box(new BoxStyle { Height = SizeValue.WindowMinus(0) })).MaxHeight.Should().Be("100%");
        BesideOneThatFills(capped, new Box(new BoxStyle { Height = 300 })).MaxHeight.Should().BeNull("a fixed size does not shrink");
        BesideOneThatFills(capped, Clipped()).MaxHeight.Should().Be("100%");
        BesideOneThatFills(capped, Clipped(300)).MaxHeight.Should().Be("min(300px, 120px - 18px)", "its own cap, and the box's");
        BesideOneThatFills(new BoxStyle { MaxHeight = SizeValue.WindowMinus(88) }, Clipped(300)).MaxHeight.Should()
            .Be("min(300px, calc(100vh - 88px))");

        var stepped = new BoxStyle { MaxHeight = 120, Padding = new EdgeInsets(0, new Space(SpaceStep.S2, 1), 0, 2 * new Space(SpaceStep.S4, 1)), Border = new Border(1, PhotonTheme.Instance.Border) };
        BesideOneThatFills(stepped, Clipped(300)).MaxHeight.Should().Be(
            "min(300px, 120px - 2px - var(--eq-space-s2) - calc(var(--eq-space-s4) * 2))", "only the cascade knows what a step is");
        BesideOneThatFills(stepped with { Padding = new EdgeInsets(0, 8, 0, new Space(SpaceStep.S4, 1)) }, Clipped(300)).MaxHeight.Should()
            .Be("min(300px, 120px - 10px - var(--eq-space-s4))", "a number is a term with the border");
    }

    /// <summary>A box that states a height, or a least one alone, is a block around an arm that does not fill: a control is as
    /// wide as what it holds, and nothing is cut at the box's height.</summary>
    [Fact]
    public void AnArmThatDoesNotFill_IsLaidOutAsInABlock_WhereNothingCapsIt()
    {
        foreach (var box in (BoxStyle[])[new() { MinHeight = 60 }, new() { Height = SizeValue.Fill, MinHeight = 60 }])
        {
            BesideOneThatFills(box, Control()).JustifySelf.Should().Be("start");
            BesideOneThatFills(box, new Link("/one", new Text("line", TypeRole.BodyM))).JustifySelf.Should().BeNull();
            BesideOneThatFills(box, Clipped()).MaxHeight.Should().BeNull();
            BesideOneThatFills(box, Clipped(300)).MaxHeight.Should().Be("300px");
        }
    }

    /// <summary>An overlay's layer is as large as the window because its four edges are the window's, and an alignment of its
    /// own made it as tall as what it holds: the page showed under the scrim until it hydrated.</summary>
    [Fact]
    public void AnOverlaysLayer_IsNoItemOfTheRow()
    {
        var layer = new Overlay(new Text("Saved", TypeRole.BodyM));

        foreach (var box in (BoxStyle[])[new() { MinHeight = 60 }, new() { MaxHeight = 120 }])
            BesideOneThatFills(box, layer).Should().Match<HtmlStyle>(style =>
                style.AlignSelf == null && style.JustifySelf == null && style.MaxHeight == null);
    }

    [Fact]
    public void ACapOverWhatAsksForNoHeight_LaysItOutAsAColumn()
    {
        var style = StyleOf(new Box(new BoxStyle { MaxHeight = 120 }, new Text("line", TypeRole.BodyM)));

        style!.Display.Should().Be(Display.Flex);
        style.FlexDirection.Should().Be(FlexDirection.Column);
        style.GridTemplateRows.Should().BeNull();
    }

    [Fact]
    public void ADecidedHeight_OrNoCap_OrNoChild_LeavesTheBoxABlock()
    {
        StyleOf(new Box(new BoxStyle { Height = 80, MaxHeight = 120 }, Scroller()))!.Display.Should().BeNull(
            "a decided height already reaches the child as 100%");
        StyleOf(new Box(new BoxStyle { Width = SizeValue.Fill }, Scroller()))!.Display.Should().BeNull(
            "no cap, nothing to bound");
        StyleOf(new Box(new BoxStyle { MinHeight = 60 }, new Row(gap: 0)))!.Display.Should().BeNull(
            "a child that asks for no height keeps its own, at the box's top");
        StyleOf(new Box(new BoxStyle { Height = 80, MinHeight = 60 }, Filling()))!.Display.Should().BeNull(
            "a decided height is one a percentage is of");
        StyleOf(new Box(new BoxStyle { MaxHeight = 120 }))!.Display.Should().BeNull("no child to bound");
    }
}
