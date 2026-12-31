using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A state changes a box's corners and its own size on the web (#2569): the corners each look writes held to half its
/// shorter side, and a box a state sizes standing in a slot of its resting size. <c>state-shapes.spec.ts</c> asserts the
/// same literals on the TypeScript twin, and <c>StateShapeNativeTests</c> the rectangles on Photon.
/// </summary>
public class StateShapeRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static (HtmlElement Root, string Css) Lowered(VisualNode node)
    {
        var sink = new StyleSink();
        var root = WebRealizer.Lower(node, Theme, TypeScale.None, sink);
        return (root, sink.Css);
    }

    private static HtmlElement Child(HtmlElement element) => element.Children.OfType<HtmlElement>().First();

    /// <summary>What a control over a box of <paramref name="style"/> writes: the element the control holds.</summary>
    private static (HtmlElement Held, string Css) Pressed(BoxStyle style)
    {
        var lowered = Lowered(new Pressable(new Box(style), () => { }));
        return (Child(lowered.Root), lowered.Css);
    }

    private static string[] Classes(HtmlElement element) =>
        (element.ClassName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The declarations the element's atomic classes write at rest, or under the pressed family, in order.</summary>
    private static string Written(HtmlElement element, string css, bool pressed = false) =>
        Written(element, css, pressed ? ":active" : null);

    /// <summary>The declarations the element's atomic classes write under the family whose selector holds
    /// <paramref name="family"/>, or at rest where it is null.</summary>
    private static string Written(HtmlElement element, string css, string? family) => string.Join("; ",
        Classes(element).SelectMany(cls => Regex.Matches(css, $@"(?:^|[{{}}])([^{{}}@]*\.{Regex.Escape(cls)}(?![\w-])[^{{}}]*)\{{([^{{}}]*)\}}"))
            .Where(rule => family is not null
                ? rule.Groups[1].Value.Contains(family, StringComparison.Ordinal)
                : rule.Groups[1].Value.Trim().StartsWith('.') && !rule.Groups[1].Value.Contains(':'))
            .Select(rule => rule.Groups[2].Value.Replace(":", ": "))
            .Order(StringComparer.Ordinal));

    private static BoxStyle Squaring() => new()
    {
        Height = 40,
        CornerRadius = new CornerRadii(999),
        Pressed = new StyleDiff { CornerRadius = new CornerRadii(8) },
    };

    private static BoxStyle Handle() => new()
    {
        Width = 16,
        Height = 16,
        Pressed = new StyleDiff { Width = 28, Height = 28 },
    };

    [Fact]
    public void AFullCorner_IsWrittenAsHalfTheSideItStates_AndThePressedCornerUnderThePress()
    {
        var (box, css) = Pressed(Squaring());

        Written(box, css).Should().Contain("border-radius: 20px");
        Written(box, css, pressed: true).Should().Be("border-radius: 8px");
        Classes(box).Should().NotContain("eq-slot");
    }

    /// <summary>A fill that is a brush (#2528) is the box's, as its states' are: the slot a state's size stands the box in
    /// paints nothing, and the gradient and the layers grow with the box.</summary>
    [Fact]
    public void AResizedBoxWithABrushForAFill_PaintsItOnTheBox_NotOnItsSlot()
    {
        var gradient = Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.Border);
        var (slot, css) = Pressed(new BoxStyle
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadii(999),
            Background = gradient,
            Pressed = new StyleDiff
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadii(10),
                Background = Brush.Layered(Theme.Surface, gradient),
            },
        });
        var box = Child(slot);

        Written(slot, css).Should().NotContain("background");
        Written(box, css).Should().Contain("background-image: linear-gradient(").And.Contain("border-radius: 8px");
        Written(box, css, pressed: true).Should().Contain("background-image: linear-gradient(")
            .And.Contain("border-radius: 10px").And.Contain("height: calc(100% + 12px)").And.Contain("width: calc(100% + 12px)");
    }

    [Fact]
    public void APicturedPress_HasItsCorners_NothingHeld()
    {
        var (root, css) = Lowered(new Simulated(SimulatedState.Pressed, new Pressable(new Box(Squaring()), () => { })));

        Written(Child(root), css).Should().Contain("border-radius: 8px");
    }

    /// <summary>The wrong base: a corner written as the author wrote it, 999, which glides to 8 only at the end.</summary>
    [Fact]
    public void CornersNoStateNames_AreWrittenAsTheyAre()
    {
        var (box, css) = Pressed(new BoxStyle { Height = 40, CornerRadius = new CornerRadii(999) });

        Written(box, css).Should().Contain("border-radius: 999px");
    }

    [Fact]
    public void ABoxAStateSizes_StandsInASlotOfItsRestingSize()
    {
        var (slot, css) = Pressed(Handle());

        Classes(slot).Should().Contain("eq-slot");
        Written(slot, css).Should().Be("flex-shrink: 0; height: 16px; width: 16px");
        var box = Child(slot);
        Classes(box).Should().Contain("eq-box");
        Written(box, css).Should().Contain("height: 100%").And.Contain("width: 100%");
        Written(box, css, pressed: true).Should().Be("height: calc(100% + 12px); width: calc(100% + 12px)");
        Written(slot, css, pressed: true).Should().BeEmpty();
    }

    [Fact]
    public void APicturedSize_IsTheBoxs_AndItsSlotStays()
    {
        var (root, css) = Lowered(new Simulated(SimulatedState.Pressed, new Pressable(new Box(Handle()), () => { })));
        var slot = Child(root);

        Written(slot, css).Should().Contain("width: 16px");
        Written(Child(slot), css).Should().Contain("width: calc(100% + 12px)");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStatesWidth_OnABoxThatDoesNotStateBothSides_IsRefused(bool statesItsWidth)
    {
        var style = new BoxStyle { Hover = new StyleDiff { Width = 28 } };
        var box = new Box(statesItsWidth ? style with { Width = 16 } : style);

        var lower = () => Lowered(box);

        lower.Should().Throw<InvalidOperationException>()
            .WithMessage("A state sets Width on a box that does not state both its Width and its Height as numbers:*");
    }

    [Fact]
    public void ASizeInACollapsedLook_IsRefusedWhereItIsWritten()
    {
        var write = () => new BoxStyle { Collapsed = new StyleDiff { Height = 20 } };

        write.Should().Throw<ArgumentException>().WithMessage("A collapsed look cannot set Height*");
    }

    [Fact]
    public void ASizeInAHeadersScrolledStyle_WhichStylesNoBox_IsRefused()
    {
        var lower = () => Lowered(new Pinned(new Box(new BoxStyle()), scrolledStyle: new StyleDiff { Height = 20 }));

        lower.Should().Throw<InvalidOperationException>().WithMessage("A state sets Height*");
    }

    /// <summary>A state that changes only the size draws the box's own full corner at the new size, unless a state under it
    /// names corners, which then stand.</summary>
    [Fact]
    public void TheBoxsOwnCorners_AreHeldToTheSizeAStateStates()
    {
        var collapsing = Handle() with
        {
            CornerRadius = new CornerRadii(999),
            Collapsed = new StyleDiff { CornerRadius = new CornerRadii(2) },
        };
        var (slot, css) = Pressed(collapsing);
        Written(Child(slot), css, pressed: true).Should().Be("border-radius: 14px; height: calc(100% + 12px); width: calc(100% + 12px)");

        var (hovered, hoveredCss) = Pressed(collapsing with { Hover = new StyleDiff { CornerRadius = new CornerRadii(4) } });
        Written(Child(hovered), hoveredCss, pressed: true).Should().Be("height: calc(100% + 12px); width: calc(100% + 12px)");
    }

    /// <summary>A state's corners are held to the longest the box can be while it is in force, since a state beside it
    /// can size the box: held to the resting side alone, a corner under a press drawn 28 wide by the hover was written
    /// 8.</summary>
    [Fact]
    public void AStatesCorners_AreHeldToTheSizeAnotherStateGivesTheBox()
    {
        var sized = new StyleDiff { Width = 28, Height = 28 };
        var full = new StyleDiff { CornerRadius = new CornerRadii(999) };

        var (pressedOverAHover, css) = Pressed(new BoxStyle { Width = 16, Height = 16, Hover = sized, Pressed = full });
        Written(Child(pressedOverAHover), css, pressed: true).Should().Be("border-radius: 14px");

        var (hoverUnderAPress, hoverCss) = Pressed(new BoxStyle { Width = 16, Height = 16, Hover = full, Pressed = sized });
        Written(Child(hoverUnderAPress), hoverCss, ":hover").Should().Be("border-radius: 14px");

        // A state under it counts only on an axis it names no size on: the press states both.
        var (withItsOwn, ownCss) = Pressed(new BoxStyle
        {
            Width = 16,
            Height = 16,
            Hover = sized,
            Pressed = full with { Width = 20, Height = 20 },
        });
        Written(Child(withItsOwn), ownCss, pressed: true).Should().Be("border-radius: 10px; height: calc(100% + 4px); width: calc(100% + 4px)");
    }

    /// <summary>The resting size glides where it is, on the slot, and only the size: the box fills the slot, and a
    /// state's size is written over that, so a resting size and a state's glide together add up, as Photon's two tracks
    /// do, where a state's length gliding to a moving 100% fell under both ends.</summary>
    [Fact]
    public void TheSlot_GlidesTheRestingSize_AndNothingElse()
    {
        var (slot, css) = Pressed(Handle() with
        {
            Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, 100),
            Pressed = new StyleDiff { Width = 12, Height = 16 },
        });

        var glide = Written(slot, css);
        foreach (var property in new[] { "width", "height", "max-width", "max-height" })
            glide.Should().MatchRegex($"(transition: |, ){property} calc\\(100ms \\* var\\(--eq-motion, 1\\)\\)");
        glide.Should().NotContain("border-radius").And.NotContain("color");
        // Smaller than the box rests at, and as high as it rests.
        Written(Child(slot), css, pressed: true).Should().Be("height: 100%; width: calc(100% - 4px)");

        var (still, stillCss) = Pressed(Handle() with { Transition = TransitionSpec.Colors() });
        Written(still, stillCss).Should().NotContain("transition");
    }

    [Fact]
    public void TheCorners_GlideOnTheGeometryChannel_AndNotOnTheColours()
    {
        var (geometry, css) = Pressed(new BoxStyle { Transition = new TransitionSpec(StyleChannels.Size, 100) });
        // The time carries the variable less motion sets to 0, so the corners are drawn at once under it (#2673).
        Written(geometry, css).Should().Contain("border-radius calc(100ms * var(--eq-motion, 1))");

        var (colours, coloursCss) = Pressed(new BoxStyle { Transition = TransitionSpec.Colors() });
        Written(colours, coloursCss).Should().NotContain("border-radius");
    }

    [Fact]
    public void ACollapsedCorner_BlendsFromTheHeldRestingOne()
    {
        var lowered = Lowered(new Pinned(new Box(new BoxStyle
        {
            Height = 40,
            CornerRadius = new CornerRadii(999),
            Collapsed = new StyleDiff { CornerRadius = new CornerRadii(8) },
        }),
            collapseExtent: 144));

        lowered.Css.Should().Contain("{border-radius:calc(20px + -12px * var(--eq-collapse, 0))}");
    }

    /// <summary>The slot is no surface: the ring is drawn round the box it holds, and its own rules keep it from taking the
    /// pointer or gliding (#2569).</summary>
    [Fact]
    public void TheFocusRing_ReachesThroughTheSlotToTheBox()
    {
        var css = ThemeStylesheet.Generate(Theme);

        css.Should().Contain(":where(.eq-slot) { position: relative; pointer-events: none; }");
        css.Should().Contain(".eq-pressable:not([data-eq-ring]):focus-visible > .eq-slot:first-child, "
            + ".eq-focused > .eq-slot:first-child { --eq-ring: initial; }");
        css.Should().Contain(".eq-pressable:not([data-eq-ring]):focus-visible > .eq-slot:first-child > .eq-box, "
            + ".eq-focused > .eq-slot:first-child > .eq-box "
            + "{ --eq-ring: 0 0 0 2px var(--eq-color-surface), 0 0 0 4px var(--eq-color-focus); }");
    }
}
