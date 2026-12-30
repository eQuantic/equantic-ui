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
        sideways.Attributes["style"].Should().Contain("display: flex").And.Contain("flex-direction: row");
        sideways.Children[0].Attributes["style"].Should().Contain("flex-grow: 1").And.Contain("flex-shrink: 0");
    }

    /// <summary>A length the child states on the scroll axis stands, as on Photon: it never shrinks, and it
    /// does not grow either (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AViewportFilledByItsChild_KeepsALengthTheChildStates()
    {
        var node = Render(new ScrollView(new Primitives.Box(new BoxStyle { Width = 40 }), ScrollAxis.Horizontal)
        {
            FillViewport = true,
        });

        node.Children[0].Attributes["style"].Should().Contain("flex-shrink: 0").And.NotContain("flex-grow");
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

    private static VisualNode Unsized() => new ScrollView(new Primitives.Box(new BoxStyle { Height = 20 }));

    private static Primitives.Stack Layered(VisualNode layer)
    {
        var stack = new Primitives.Stack();
        stack.Add(layer);
        return stack;
    }

    /// <summary>The declarations of the one scroll view under <paramref name="node"/>.</summary>
    private static string ViewIn(HtmlNode node) =>
        Descendants(node).Prepend(node).Select(n => n.Attributes.GetValueOrDefault("style") ?? "").Single(style => style.Contains("overflow-y: auto"));

    /// <summary>
    /// A view that states no height is as tall as its content where nothing decides one for it, in a line and as a layer of
    /// a stack, there or through what draws no element of its own, and never past the line or the stack (#2697).
    /// CROSS-PIN with the TS twin (scrollview.spec.ts). Where a browser puts each is <c>view-heights.spec.ts</c>'s.
    /// </summary>
    [Theory]
    [InlineData("a column")]
    [InlineData("a row")]
    [InlineData("a stack")]
    [InlineData("a theme in a stack")]
    [InlineData("a component in a stack")]
    [InlineData("a component in a theme in a stack")]
    public void AViewWithNoHeight_WhereNothingDecidesOne_HugsItsContent(string place)
    {
        VisualNode node = place switch
        {
            "a column" => new Primitives.Column { Unsized() },
            "a row" => new Primitives.Row { Unsized() },
            "a stack" => Layered(Unsized()),
            "a theme in a stack" => Layered(new Theme(PhotonTheme.Instance, Unsized())),
            "a component in a stack" => Layered(new Components.ListView(2, 40, _ => new Primitives.Box())),
            _ => Layered(new Theme(PhotonTheme.Instance, new Components.ListView(2, 40, _ => new Primitives.Box()))),
        };

        ViewIn(Render(node)).Should().Contain("max-height: 100%").And.NotMatchRegex("(?<!-)height: 100%");
    }

    /// <summary>
    /// The cell of a layer that holds a view gives way below the view's content, or the content sizes the stack and the
    /// view stops at nothing. The server's half did not see the view through a theme, and the browser's did, so a page was
    /// served 300 tall in a stack of 160 and shrank as its scripts ran. CROSS-PIN with the TS twin.
    /// </summary>
    [Fact]
    public void TheCellOfALayer_GivesWay_ThroughATheme()
    {
        string CellOf(VisualNode layer) => Render(Layered(layer)).Children[0].Attributes["style"]!;

        CellOf(new Theme(PhotonTheme.Instance, Unsized())).Should().Be(CellOf(Unsized())).And.Contain("min-height: 0");
        var sized = new Primitives.Box(new BoxStyle { Height = 80 }, Unsized());
        CellOf(new Theme(PhotonTheme.Instance, sized)).Should().Be(CellOf(sized)).And.NotContain("min-height");
    }

    /// <summary>What holds the view decides its height everywhere else, and it takes all of it.</summary>
    [Theory]
    [InlineData("nothing")]
    [InlineData("a box")]
    [InlineData("a share of a column")]
    [InlineData("a share of a row")]
    [InlineData("two edges of a stack")]
    public void AViewWithNoHeight_WhereItsParentDecidesOne_TakesIt(string place)
    {
        VisualNode node = place switch
        {
            "a box" => new Primitives.Box(new BoxStyle(), Unsized()),
            "a share of a column" => new Primitives.Column { new Flexible(Unsized()) },
            "a share of a row" => new Primitives.Row { new Flexible(Unsized()) },
            "two edges of a stack" => Layered(new Positioned(Unsized(), top: 12, bottom: 18)),
            _ => Unsized(),
        };

        ViewIn(Render(node)).Should().MatchRegex("(?<!-)height: 100%").And.NotContain("max-height");
    }

    /// <summary>
    /// Between two edges of a stack the view's <c>height: 100%</c> is the anchor's, unless a wrapper draws an element of its
    /// own in between, which is as tall as its content. Photon answers for the same wrappers by name.
    /// CROSS-PIN: <c>BetweenTwoEdges_TheViewTakesTheRoom_AndAWrapperDoesNot</c>.
    /// </summary>
    [Theory]
    [InlineData("a theme", false)]
    [InlineData("a direction", false)]
    [InlineData("a component in a theme", false)]
    [InlineData("a shortcut", false)]
    [InlineData("a presence", false)]
    [InlineData("a draggable", false)]
    [InlineData("a drag to dismiss", false)]
    [InlineData("an observer", false)]
    [InlineData("a hero", false)]
    [InlineData("a layout id", false)]
    [InlineData("a simulated state", false)]
    [InlineData("a control", false)]
    [InlineData("a flow", false)]
    [InlineData("a sortable", false)]
    [InlineData("a drop zone", false)]
    [InlineData("a drag item", false)]
    [InlineData("a group", true)]
    [InlineData("a press", true)]
    [InlineData("a link", true)]
    [InlineData("a hover", true)]
    [InlineData("a focus", true)]
    [InlineData("a safe area", true)]
    public void BetweenTwoEdges_AWrapperDrawsAnElementAroundTheView(string held, bool draws)
    {
        var view = Unsized();
        VisualNode child = held switch
        {
            "a theme" => new Theme(PhotonTheme.Instance, view),
            "a direction" => new Directionality(TextDirection.RightToLeft, view),
            "a component in a theme" => new Theme(PhotonTheme.Instance, new Built(view)),
            "a shortcut" => new Shortcut(view, KeyChord.Escape, () => { }),
            "a presence" => new Presence(view),
            "a draggable" => new Draggable(view),
            "a drag to dismiss" => new DragDismiss(view),
            "an observer" => new InView(view, _ => { }),
            "a hero" => new Hero("view", view),
            "a layout id" => new LayoutId("view", view),
            "a simulated state" => new Simulated(SimulatedState.Hovered, view),
            "a control" => new Control(view),
            "a flow" => new InFlow(view),
            "a sortable" => new Sortable(new SortableItem(view, "item"), "list", _ => { }),
            "a drop zone" => new DropZone(view, "zone", _ => { }),
            "a drag item" => new DragItem(view, "item"),
            "a group" => new Group(view),
            "a press" => new Pressable(view, () => { }),
            "a link" => new Link("/", view),
            "a hover" => new Hoverable(view, _ => { }),
            "a focus" => new Focus(view),
            "a safe area" => new SafeArea(view),
            _ => throw new ArgumentOutOfRangeException(nameof(held), held, null),
        };

        var between = new List<string>();
        var node = Render(Layered(new Positioned(child, top: 12, bottom: 18))).Children[0].Children.Single();
        while (!StyleOf(node).Contains("overflow-y: auto"))
        {
            if (!StyleOf(node).Contains("display: contents")) between.Add($"{node.Tag} {StyleOf(node)}");
            node = node.Children.Single();
        }

        between.Any().Should().Be(draws, string.Join(" | ", between));
    }

    private static string StyleOf(HtmlNode node) => node.Attributes.GetValueOrDefault("style") ?? "";

    private sealed class Built(VisualNode child) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => child;
    }

    /// <summary>A height the view states stands wherever it is.</summary>
    [Fact]
    public void AViewsOwnHeight_Stands()
    {
        VisualNode Sized(SizeValue height) => new ScrollView(new Primitives.Box()) { Height = height };

        ViewIn(Render(new Primitives.Column { Sized(80) })).Should().Contain("height: 80px").And.NotContain("max-height");
        ViewIn(Render(Layered(Sized(SizeValue.Fill)))).Should().MatchRegex("(?<!-)height: 100%").And.NotContain("max-height");
    }

    /// <summary>
    /// A row that does not stretch leaves its share as tall as what it holds, so the share of a view that states no height
    /// stops at the row, or the view was as tall as its content past it and scrolled nothing (#2697). No other share says
    /// so. CROSS-PIN with the TS twin.
    /// </summary>
    [Fact]
    public void TheShareOfAViewWithNoHeight_StopsAtItsRow()
    {
        string ShareIn(FlexNode line, VisualNode child)
        {
            line.Add(new Flexible(child));
            return Render(line).Children[0].Attributes["style"]!;
        }

        ShareIn(new Primitives.Row(), Unsized()).Should().Contain("max-height: 100%");
        ShareIn(new Primitives.Row(), new Group(Unsized())).Should().Contain("max-height: 100%", "through a wrapper, which takes its size");
        ShareIn(new Primitives.Row(), new AdaptiveNode(new Primitives.Box(), expanded: Unsized())).Should().Contain("max-height: 100%", "in the last arm");
        ShareIn(new Primitives.Row(), new AdaptiveNode(Unsized(), expanded: new Primitives.Box())).Should().Contain("max-height: 100%", "in the first arm");
        ShareIn(new Primitives.Row(), new Primitives.Box(new BoxStyle(), Unsized())).Should().NotContain("max-height", "the box is sized by itself");
        ShareIn(new Primitives.Row(), new ScrollView(new Primitives.Box()) { Height = 80 }).Should().NotContain("max-height");
        ShareIn(new Primitives.Column(), Unsized()).Should().NotContain("max-height");
    }
}
