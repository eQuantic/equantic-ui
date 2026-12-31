using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Web.Tests.CssSpecificity;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A box's <c>Collapsed</c> diff on the web (#1558): each member it names is written as a declaration that
/// interpolates, from the box's RESTING value, on the one number its collapsing header publishes
/// (<c>--eq-collapse</c>, 0 to 1), so the box follows the scroll with nothing built again. They are ordinary rules in a
/// family of their own at weight (0,1,2), over the header's scrolled look and under every state of the box and its
/// control, and the members they name leave the box's <c>transition</c>, or each frame would glide behind the finger.
/// <c>header-collapsed.spec.ts</c> asserts the same literals on the TypeScript twin.
/// </summary>
public class ACollapsedLookRealizerTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private const string F = "var(--eq-collapse, 0)";
    private const string UnderACollapsingHeader = "html body :where([data-eq-collapse]) .";

    private static ColorToken Solid(byte r) => new(Color.FromRgb(r, 0x40, 0x50));

    /// <summary>The CSS of a colour <see cref="Solid"/> makes.</summary>
    private static string Css(byte r) => TokenCss.Value(Solid(r));

    /// <summary>The blend toward <paramref name="to"/> from <paramref name="from"/> by the header's fraction.</summary>
    private static string Mix(byte to, string from) => $"color-mix(in srgb, {Css(to)} calc({F} * 100%), {from})";

    /// <summary>A collapsing header holding <paramref name="child"/>, lowered; the box's element and the sheet.</summary>
    private static (HtmlElement Box, string Css) InACollapsingHeader(VisualNode child)
    {
        var sink = new StyleSink();
        var header = WebRealizer.Lower(new Pinned(child, collapseExtent: 144), Theme, TypeScale.None, sink);
        return (header.Children.OfType<HtmlElement>().First(), sink.Css);
    }

    private static (HtmlElement Box, string Css) Lowered(BoxStyle style) =>
        InACollapsingHeader(new Primitives.Box(style));

    /// <summary>The rule that writes <paramref name="declaration"/> (a regex) for the box, in the collapsed family.</summary>
    private static string Collapsed((HtmlElement Box, string Css) lowered, string declaration)
    {
        var (selector, _) = RuleWriting(lowered.Css, lowered.Box, declaration);
        selector.Should().StartWith(UnderACollapsingHeader, "the collapse applies to a box under a collapsing header");
        return selector;
    }

    /// <summary>Every declaration the box's rules write for <paramref name="property"/>, in the sheet's order.</summary>
    private static List<string> Written((HtmlElement Box, string Css) lowered, string property) =>
        (lowered.Box.ClassName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(cls => Regex.Matches(lowered.Css, $@"\.{Regex.Escape(cls)}[^{{}}]*\{{({Regex.Escape(property)}:[^{{}}]*)\}}"))
            .Select(match => match.Groups[1].Value)
            .ToList();

    private static void Writes((HtmlElement Box, string Css) lowered, string declaration) =>
        Collapsed(lowered, Regex.Escape(declaration));

    [Fact]
    public void ANumber_InterpolatesFromItsRestingValue()
    {
        Writes(Lowered(new BoxStyle { Collapsed = new StyleDiff { Opacity = 0 } }),
            $"opacity:calc(1 + -1 * {F})");
        Writes(Lowered(new BoxStyle { Opacity = 0.8f, Collapsed = new StyleDiff { Opacity = 0 } }),
            $"opacity:calc(0.8 + -0.8 * {F})");
    }

    /// <summary>The wrong base, a scrolled value the web cannot know applies: the blend starts at the RESTING one.</summary>
    [Fact]
    public void TheBlend_StartsAtTheRestingValue_NotTheScrolledOne()
    {
        var lowered = Lowered(new BoxStyle
        {
            Opacity = 0.8f,
            Scrolled = new StyleDiff { Opacity = 0.3f },
            Collapsed = new StyleDiff { Opacity = 0 },
        });

        Writes(lowered, $"opacity:calc(0.8 + -0.8 * {F})");
        lowered.Css.Should().NotContain("calc(0.3", "the scrolled value is not where the collapse starts");
    }

    [Fact]
    public void AColour_BlendsInSrgb_FromItsRestingColour()
    {
        Writes(Lowered(new BoxStyle { Background = Solid(1), Collapsed = new StyleDiff { Background = Solid(2) } }),
            $"background-color:{Mix(2, Css(1))}");
        // No fill of its own is transparent, which blends premultiplied: the fill fades in.
        Writes(Lowered(new BoxStyle { Collapsed = new StyleDiff { Background = Solid(2) } }),
            $"background-color:{Mix(2, "transparent")}");
        // No foreground of its own is the one it inherits, which only `currentcolor` can name.
        Writes(Lowered(new BoxStyle { Collapsed = new StyleDiff { Foreground = Solid(3) } }),
            $"color:{Mix(3, "currentcolor")}");
        Writes(Lowered(new BoxStyle
            {
                Border = new Border(1, Solid(1)), Collapsed = new StyleDiff { Border = new Border(1, Solid(2)) },
            }),
            $"border-color:{Mix(2, Css(1))}");
    }

    /// <summary>A resting colour clipped otherwise than the layer above it is written as an image of its own, so the blend
    /// is painted by that image, under the layers, as Photon blends that colour (#2528). Written as a
    /// <c>background-color</c>, the image would cover it.</summary>
    [Fact]
    public void AColourWrittenAsTheBottomImage_BlendsInThatImage()
    {
        var lowered = Lowered(new BoxStyle
        {
            Background = Brush.Layered(new SolidBrush(Solid(0x10)) { ClipTo = BoxArea.Padding }, new GridPattern(8, Solid(0x30))),
            Collapsed = new StyleDiff { Background = Solid(0x90) },
        });
        var line = Css(0x30);
        var blend = Mix(0x90, Css(0x10));

        Writes(lowered, $"background-image:linear-gradient(to right, {line} 1px, transparent 1px), "
            + $"linear-gradient(to bottom, {line} 1px, transparent 1px), linear-gradient({blend}, {blend})");
        Written(lowered, "background-color").Should().BeEmpty("the colour under the images would be covered");
    }

    [Fact]
    public void ALength_InterpolatesInItsUnit()
    {
        var blur = $"blur(calc(0px + 12px * {F}))";
        Writes(Lowered(new BoxStyle { Collapsed = new StyleDiff { BackdropBlur = 12 } }),
            $"-webkit-backdrop-filter:{blur};backdrop-filter:{blur}");
    }

    [Fact]
    public void ATransform_InterpolatesComponentByComponent_InTheOrderTheWebLowersThem()
    {
        Writes(Lowered(new BoxStyle
            {
                Collapsed = new StyleDiff { Transform = Transform2D.Translate(0, -8) with { ScaleX = 0.5f, ScaleY = 0.5f } },
            }),
            $"transform:translate(0, calc(0px + -8px * {F})) scale(calc(1 + -0.5 * {F}), calc(1 + -0.5 * {F}))");
        Writes(Lowered(new BoxStyle { Collapsed = new StyleDiff { Transform = Transform2D.Rotate(90) } }),
            $"transform:rotate(calc(0deg + 90deg * {F}))");
        // From a transform of its own, and a translation by a fraction of the box's size.
        Writes(Lowered(new BoxStyle
            {
                Transform = Transform2D.Scale(2),
                Collapsed = new StyleDiff { Transform = Transform2D.Scale(1) },
            }),
            $"transform:scale(calc(2 + -1 * {F}), calc(2 + -1 * {F}))");
        Writes(Lowered(new BoxStyle
            {
                Collapsed = new StyleDiff { Transform = Transform2D.FractionalTranslate(0, -0.5f) },
            }),
            $"transform:translate(0, calc(0% + -50% * {F}))");
    }

    [Fact]
    public void ATransformThatIsIdentity_IsNone()
    {
        // A transform both sides share is the resting one, written as it is: the box's own rule and the collapsed one.
        Written(Lowered(new BoxStyle { Transform = Transform2D.Scale(2), Collapsed = new StyleDiff { Transform = Transform2D.Scale(2) } }),
            "transform").Should().Equal("transform:scale(2)", "transform:scale(2)");
        Writes(Lowered(new BoxStyle { Collapsed = new StyleDiff { Transform = Transform2D.Scale(1) } }),
            "transform:none");
    }

    /// <summary>
    /// A shadow list pairs its shadows by position, as CSS pairs two it interpolates, and pads the shorter one with a
    /// transparent shadow of no size: a shadow that appears fades in from nothing. The focus ring's slot leads both.
    /// </summary>
    [Fact]
    public void AShadowList_IsPaddedAsCssPadsIt()
    {
        var lowered = Lowered(new BoxStyle
        {
            Shadows = [new ShadowSpec(0, 2, 4, 0, Solid(1))],
            Collapsed = new StyleDiff
            {
                Shadows = [new ShadowSpec(0, 4, 8, 0, Solid(3)), new ShadowSpec(0, 1, 2, 3, Solid(4))],
            },
        });

        Writes(lowered,
            $"box-shadow:var(--eq-ring, 0 0 #0000), "
            + $"0 calc(2px + 2px * {F}) calc(4px + 4px * {F}) 0 {Mix(3, Css(1))}, "
            + $"0 calc(0px + 1px * {F}) calc(0px + 2px * {F}) calc(0px + 3px * {F}) {Mix(4, "transparent")}");
    }

    /// <summary>
    /// Two lists of mixed kinds are paired by kind first, then by position: an outer shadow travels to the collapsed list's
    /// outer one and an inner one to its inner one, wherever each stands in its list. Paired by position alone, the outer
    /// shadow at the head of the box's own list would travel to the inner one at the head of the collapsed one.
    /// </summary>
    [Fact]
    public void ListsOfMixedKinds_ArePairedByKind_WhereverEachShadowStands()
    {
        var lowered = Lowered(new BoxStyle
        {
            Shadows =
            [
                new ShadowSpec(0, 2, 4, 0, Solid(1)),
                new ShadowSpec(0, 1, 2, 0, Solid(2)) { Inner = true },
            ],
            Collapsed = new StyleDiff
            {
                Shadows =
                [
                    new ShadowSpec(0, 3, 6, 2, Solid(3)) { Inner = true },
                    new ShadowSpec(0, 4, 8, 0, Solid(4)),
                ],
            },
        });

        Writes(lowered,
            $"box-shadow:var(--eq-ring, 0 0 #0000, 0 0 #0000), "
            + $"0 calc(2px + 2px * {F}) calc(4px + 4px * {F}) 0 {Mix(4, Css(1))}, "
            + $"inset 0 calc(1px + 2px * {F}) calc(2px + 4px * {F}) calc(0px + 2px * {F}) {Mix(3, Css(2))}");
    }

    [Fact]
    public void AnOuterShadowTheCollapsedLookAdds_GrowsFromNothing_BesideTheInnerOne()
    {
        var lowered = Lowered(new BoxStyle
        {
            Shadows = [new ShadowSpec(0, 1, 2, 0, Solid(2)) { Inner = true }],
            Collapsed = new StyleDiff
            {
                Shadows =
                [
                    new ShadowSpec(0, 4, 8, 0, Solid(4)),
                    new ShadowSpec(0, 3, 6, 2, Solid(3)) { Inner = true },
                ],
            },
        });

        Writes(lowered,
            $"box-shadow:var(--eq-ring, 0 0 #0000, 0 0 #0000), "
            + $"0 calc(0px + 4px * {F}) calc(0px + 8px * {F}) 0 {Mix(4, "transparent")}, "
            + $"inset 0 calc(1px + 2px * {F}) calc(2px + 4px * {F}) calc(0px + 2px * {F}) {Mix(3, Css(2))}");
    }

    [Fact]
    public void AShadowThatGoes_FadesToNothing()
    {
        var lowered = Lowered(new BoxStyle
        {
            Shadows = [new ShadowSpec(0, 2, 4, 0, Solid(1))],
            Collapsed = new StyleDiff { Shadows = [] },
        });

        Writes(lowered,
            $"box-shadow:var(--eq-ring, 0 0 #0000), "
            + $"0 calc(2px + -2px * {F}) calc(4px + -4px * {F}) 0 color-mix(in srgb, transparent calc({F} * 100%), {Css(1)})");
    }

    /// <summary>
    /// The collapsed list takes its layers from the same place the resting one does, in the same order: a diff that
    /// changes nothing writes the resting list as the box's own rule writes it, with no calc in it.
    /// </summary>
    [Fact]
    public void ACollapsedLook_ThatChangesNoShadow_WritesTheRestingList()
    {
        var lowered = Lowered(new BoxStyle
        {
            Elevation = 2,
            Shadows =
            [
                new ShadowSpec(0, 1, 6, 0, Solid(1)), new ShadowSpec(0, 3, 9, 0, Solid(2)),
                new ShadowSpec(0, 1, 0, 0, Solid(9)) { Inner = true },
            ],
            Collapsed = new StyleDiff { Elevation = 2 },
        });

        var lists = Written(lowered, "box-shadow");
        lists.Should().HaveCount(2, "the box's own rule, and the collapsed one");
        lists[0].Should().Be(lists[1]);
        lists[0].Should().NotContain("calc");
    }

    /// <summary>
    /// The family's weight is its whole contract: over a header's scrolled look (0,1,1) and the box's own class, so a
    /// collapsing bar's look is the collapse's, and under the box's and its control's states (hover 0,2,0, focus 0,3,0,
    /// press 0,4,0), so a hovered action still lights up. The family is made of ordinary rules, which is what lets a
    /// hover win: a collapse scrubbed through a paused animation would sit in the animation origin, above every rule.
    /// </summary>
    [Fact]
    public void TheCollapse_BeatsTheScrolledLook_AndLosesToEveryState()
    {
        var (box, css) = InACollapsingHeader(new Pressable(new Primitives.Box(new BoxStyle
        {
            Width = 80, Height = 32,
            Background = Solid(1),
            Scrolled = new StyleDiff { Opacity = 0.9f },
            Collapsed = new StyleDiff { Opacity = 0 },
            Hover = new StyleDiff { Opacity = 0.7f },
            Focus = new StyleDiff { Opacity = 0.6f },
            Pressed = new StyleDiff { Opacity = 0.5f },
        }), () => { }));
        var surface = (HtmlElement)box.Children[0];

        (string Selector, (int, int, int) Weight) Opacity(string value) => RuleWriting(css, surface, value);
        var collapsed = Opacity($"opacity:calc\\(1 \\+ -1 \\* {Regex.Escape(F)}\\)");
        var scrolled = Opacity("opacity:0.9");

        collapsed.Weight.Should().Be((0, 1, 2));
        Compare(collapsed.Weight, scrolled.Weight).Should().BePositive("the collapse beats the scrolled look");
        foreach (var (state, value) in new[] { ("hover", "0.7"), ("focus", "0.6"), ("press", "0.5") })
            Compare(Opacity($"opacity:{value}").Weight, collapsed.Weight).Should()
                .BePositive($"the control's {state} beats `{collapsed.Selector}`");
        css.Should().NotContain("@keyframes").And.NotContain("animation");
    }

    [Fact]
    public void TheCollapse_AppliesOnlyUnderACollapsingHeader()
    {
        var selector = Collapsed(Lowered(new BoxStyle { Collapsed = new StyleDiff { Opacity = 0 } }), @"opacity:[^{}]*");

        selector.Should().Match($"{UnderACollapsingHeader}eq-*");
        CssSpecificity.Specificity(selector).Should().Be((0, 1, 2));
    }

    [Fact]
    public void AMemberTheCollapseNames_LeavesTheBoxsTransition_SoTheLookFollowsTheScroll()
    {
        var transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Opacity | StyleChannels.Transform);
        string? Resting(StyleDiff? collapsed) => WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Background = Solid(1), Transition = transition, Collapsed = collapsed,
        }), Theme).Style!.Transition;

        var gliding = Resting(null)!;
        gliding.Should().Contain("opacity ").And.Contain("background-color ").And.Contain("transform ");

        var following = Resting(new StyleDiff { Opacity = 0, Background = Solid(2) })!;
        following.Should().NotContain("opacity ").And.NotContain("background-color ",
            "those two follow the scroll exactly");
        following.Should().Contain("transform ").And.Contain("border-color ", "what the collapse does not name still glides");
    }

    [Fact]
    public void ABoxWhoseWholeTransitionIsCollapsed_HasNoTransition()
    {
        WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Transition = new TransitionSpec(StyleChannels.Opacity),
            Collapsed = new StyleDiff { Opacity = 0 },
        }), Theme).Style!.Transition.Should().BeNull();
    }

    /// <summary>
    /// A state a picture shows is written into the box's resting declarations, which the collapse outweighs, and a real
    /// hover beats the collapse member by member: so a member the shown state sets is the state's, and the collapse
    /// leaves it be.
    /// </summary>
    [Fact]
    public void AMemberASimulatedStateSets_IsTheStates_NotTheCollapses()
    {
        var sink = new StyleSink();
        var header = WebRealizer.Lower(new Pinned(new Simulated(SimulatedState.Hovered, new Primitives.Box(new BoxStyle
        {
            Width = 80, Height = 32,
            Collapsed = new StyleDiff { Opacity = 0, Background = Solid(2) },
            Hover = new StyleDiff { Opacity = 0.75f },
        })),
            collapseExtent: 144), Theme, TypeScale.None, sink);
        var box = (HtmlElement)header.Children[0];

        Written((box, sink.Css), "opacity").Should().ContainSingle("the resting rule the hover is written into")
            .Which.Should().Be("opacity:0.75");
        Written((box, sink.Css), "background-color").Should().ContainSingle().Which.Should().Contain("color-mix");
    }

    /// <summary>A disabled control shows no state, so a hover pictured inside one takes no member from the collapse.</summary>
    [Fact]
    public void AHoverPicturedInADisabledControl_TakesNoMemberFromTheCollapse()
    {
        var sink = new StyleSink();
        var header = WebRealizer.Lower(new Pinned(new Control(new Simulated(SimulatedState.Hovered, new Primitives.Box(new BoxStyle
        {
            Width = 80, Height = 32,
            Collapsed = new StyleDiff { Opacity = 0 },
            Hover = new StyleDiff { Opacity = 0.75f },
        })), disabled: true),
            collapseExtent: 144), Theme, TypeScale.None, sink);
        var box = (HtmlElement)header.Children[0].Children[0];

        Written((box, sink.Css), "opacity").Should().ContainSingle("the collapse's rule")
            .Which.Should().Be("opacity:calc(1 + -1 * var(--eq-collapse, 0))");
    }
}
