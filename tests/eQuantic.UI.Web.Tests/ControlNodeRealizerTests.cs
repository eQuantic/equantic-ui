using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A control of several nodes on the web (#2602): a host that draws no box, three families of its own for the boxes
/// inside it, and a disabled control that writes no state. <c>control-node.spec.ts</c> asserts the same selectors on
/// the TypeScript twin, and <c>ControlNodeNativeTests</c> the same scenarios on Photon.
/// </summary>
public class ControlNodeRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static (HtmlElement Root, string Css) Lowered(VisualNode node)
    {
        var sink = new StyleSink();
        var root = WebRealizer.Lower(node, Theme, TypeScale.None, sink);
        return (root, sink.Css);
    }

    private static HtmlElement Child(HtmlElement element, int at = 0) =>
        element.Children.OfType<HtmlElement>().ElementAt(at);

    private static string[] Classes(HtmlElement element) =>
        (element.ClassName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The selectors of the rules that write <paramref name="declaration"/> for a class of the element.</summary>
    private static string[] Selectors(HtmlElement element, string css, string declaration) =>
        [.. css.Split('}').Where(rule => rule.Contains('{') && rule.EndsWith(declaration, StringComparison.Ordinal))
            .Select(rule => rule[..rule.LastIndexOf('{')].Replace("@media (hover: hover){", ""))
            .Where(selector => Classes(element).Any(cls => selector.Contains("." + cls)))];

    private static BoxStyle Part() => new()
    {
        Height = 20,
        Hover = new StyleDiff { Opacity = 0.75f },
        Focus = new StyleDiff { Opacity = 0.5f },
        Pressed = new StyleDiff { Opacity = 0.25f },
    };

    private static string Only(string[] selectors)
    {
        selectors.Should().ContainSingle();
        return selectors[0];
    }

    [Fact]
    public void AControl_IsAHostThatDrawsNoBox_AndCarriesItsMarker()
    {
        var (root, css) = Lowered(new Control(new Box(Part())));

        Classes(root).Should().Contain("eq-control");
        Selectors(root, css, "display:contents").Should().ContainSingle();
        root.Children.Should().ContainSingle();
    }

    [Fact]
    public void ABoxInIt_WritesTheControlsThreeFamilies_WithTheWeightsOfTheirOrder()
    {
        var (root, css) = Lowered(new Control(new Box(Part())));
        var box = Child(root);

        var hover = Only(Selectors(box, css, "opacity:0.75"));
        var focus = Only(Selectors(box, css, "opacity:0.5"));
        var pressed = Only(Selectors(box, css, "opacity:0.25"));

        var cls = Classes(box).Single(c => hover.Contains("." + c));
        hover.Should().Be($":where(.eq-control:hover) .{cls}.{cls}:not(:where(.eq-control:not(:hover) .{cls}))");
        // A control nested in it, disabled or not, keeps its focus and its press from it.
        focus.Should().Contain(":where(.eq-control:has(:focus-visible)"
            + ":not(:has(:is(.eq-control, .eq-control-disabled) :focus-visible))) .");
        focus.Count(c => c == '.').Should().BeGreaterThan(hover.Count(c => c == '.'));
        pressed.Should().Contain(":where(.eq-control:active:not(:has(:is(.eq-control, .eq-control-disabled):active))) .");
        css.Should().Contain("@media (hover: hover){:where(.eq-control:hover)");
    }

    [Fact]
    public void ABoxInAPressableInsideTheControl_FollowsThePressable()
    {
        var (root, css) = Lowered(new Control(new Pressable(new Box(Part()), () => { })));
        var box = Child(Child(root));

        Only(Selectors(box, css, "opacity:0.25")).Should().StartWith(".eq-pressable.eq-pressable:active");
    }

    [Fact]
    public void ABoxInAControlInsideAPressable_FollowsTheControl()
    {
        var (root, css) = Lowered(new Pressable(new Control(new Box(Part())), () => { }));
        var box = Child(Child(root));

        Only(Selectors(box, css, "opacity:0.25")).Should().StartWith(":where(.eq-control:active");
    }

    [Fact]
    public void ADisabledControl_WritesNoState_PicturedOrReal_UpToAnEnabledOneInIt()
    {
        var (root, css) = Lowered(new Simulated(SimulatedState.Hovered | SimulatedState.Focused | SimulatedState.Pressed,
            new Control(new Column {
                new Box(Part()),
                new Pressable(new Box(Part() with { Height = 30 }), () => { }),
            }, disabled: true)));
        var column = Child(root);
        var direct = Child(column);
        var nested = Child(Child(column, 1));

        Classes(root).Should().NotContain("eq-control");
        Classes(root).Should().Contain("eq-control-disabled");
        Selectors(direct, css, "opacity:0.75").Should().BeEmpty();
        Selectors(direct, css, "opacity:0.5").Should().BeEmpty();
        Selectors(direct, css, "opacity:0.25").Should().BeEmpty();
        Only(Selectors(nested, css, "opacity:0.25")).Should().StartWith(".eq-pressable");
    }

    [Fact]
    public void ADisabledPressable_WritesNoHover()
    {
        var (root, css) = Lowered(new Pressable(new Box(Part()), () => { }) { Disabled = true });
        var box = Child(root);

        Selectors(box, css, "opacity:0.75").Should().BeEmpty();
    }

    [Fact]
    public void APicturedControl_HasItsStateInItsBoxes_AndNotInThePartThatIsAControl()
    {
        var (root, css) = Lowered(new Simulated(SimulatedState.Pressed, new Control(new Column {
            new Box(Part()),
            new Pressable(new Box(Part() with { Height = 30 }), () => { }),
        })));
        var column = Child(root);
        var direct = Child(column);
        var nested = Child(Child(column, 1));

        // Written into the box's resting declarations, under no control's selector.
        Selectors(direct, css, "opacity:0.25").Should().ContainSingle().Which.Should().NotContain("eq-control").And.NotContain(":active");
        Selectors(nested, css, "opacity:0.25").Should().ContainSingle().Which.Should().StartWith(".eq-pressable");
    }
}
