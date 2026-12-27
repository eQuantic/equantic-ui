using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="PartStyle"/> and <see cref="PartDiff"/> (#2568): a look laid over a box, member by member, and over another
/// look.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): a <c>PartStyle.Merge</c> that takes the over look's diff whole instead of merging it
/// (<c>Hover = over.Hover ?? under.Hover</c>) fails <see cref="ALookLaidOverAnother_RestatesOnlyWhatDiffers"/> on the
/// recipe's own hover fill; a <c>disabled</c> branch of <c>ApplyTo</c> that keeps the look's hover fails
/// <see cref="ADisabledLook_HasNoHoverFocusOrPressed_HoweverItIsStated"/>. Each was written into the code and the test seen
/// to fail on it.
/// </para>
/// </summary>
public class PartStyleTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly BoxStyle Anatomy = new()
    {
        Height = 44,
        Padding = EdgeInsets.Symmetric(12, 0),
        Border = new Border(1, default),
        Content = new ContentStyle { MaxLines = 1, IconSize = 20 },
    };

    [Fact]
    public void ALookLaidOverABox_SetsWhatItStates_AndKeepsTheRest()
    {
        var box = new PartStyle { Border = new ThemeBorder(2, ColorRole.BorderStrong), Elevation = 1 }.ApplyTo(Anatomy, Theme);

        box.Height.Should().Be(Anatomy.Height);
        box.Border.Start.Width.Should().Be(2);
        box.Elevation.Should().Be(1);
        box.Padding.Should().Be(Anatomy.Padding);
        box.Content.Should().Be(Anatomy.Content);
        box.Background.Should().BeNull();
    }

    /// <summary>The gap a border leaves for a child that sits on it (#3011) is the box's anatomy: a look draws the line, at
    /// rest and in each state, and never fills the gap in.</summary>
    [Fact]
    public void ALooksBorder_KeepsTheGapTheBoxStates()
    {
        static Border Line(float width, bool cutout = true) => new(width, Theme.Border) { Cutout = cutout };
        static ThemeBorder Drawn(float width) => new(width, ColorRole.BorderStrong);
        var look = new PartStyle
        {
            Border = Drawn(2),
            Hover = new PartDiff { Border = Drawn(3) },
            Focus = new PartDiff { Border = Drawn(4) },
            Pressed = new PartDiff { Background = ColorRole.SurfaceSubtle },
            Populated = new PartDiff { Border = Drawn(5) },
            Disabled = new PartDiff { Border = Drawn(6) },
        };
        static (float, bool)?[] Gaps(BoxStyle box) =>
        [
            .. new[] { box.Border, box.Hover?.Border, box.Focus?.Border, box.Pressed?.Border, box.Populated?.Border }
                .Select(border => border is { } line ? (line.Start.Width, line.Cutout) : ((float, bool)?)null),
        ];

        Gaps(look.ApplyTo(new BoxStyle { Border = Line(1) }, Theme))
            .Should().Equal([(2, true), (3, true), (4, true), null, (5, true)], "a gap at rest is there in each state");
        var opening = new BoxStyle
        {
            Border = Line(1, cutout: false),
            Focus = new StyleDiff { Border = Line(1) },
            Populated = new StyleDiff { Border = Line(1) },
        };
        Gaps(look.ApplyTo(opening, Theme))
            .Should().Equal([(2, false), (3, false), (4, true), null, (5, true)], "one that opens with a state opens with it");
        var closing = new BoxStyle { Border = Line(1), Hover = new StyleDiff { Border = Line(1, cutout: false) } };
        Gaps(look.ApplyTo(closing, Theme))[1].Should().Be((3f, false), "and one a state closes is closed");
        Gaps(look.ApplyTo(new BoxStyle { Border = Line(1) }, Theme, disabled: true))[0].Should().Be((6f, true));

        var stated = () => (ThemeBorder)Line(1);
        stated.Should().Throw<ArgumentException>().WithParameterName("border");
    }

    [Fact]
    public void EveryMemberOfTheLook_IsSetOnTheBox_ColoursReadFromTheTheme()
    {
        var look = new PartStyle
        {
            Padding = EdgeInsets.Symmetric(6, 2),
            Background = ColorRole.Surface,
            Foreground = ColorRole.TextSecondary,
            Border = new ThemeBorder(3, ColorRole.BorderStrong),
            CornerRadius = new CornerRadii(5),
            Elevation = 2,
            Opacity = 0.7f,
            Shadows = [new ThemeShadow(0, 0, 0, 1, ColorRole.BorderStrong) { Inner = true }],
            Role = TypeRole.Caption,
            Type = TypeStyle.OfSize(12, FontWeight.Bold, 0f, TypeScaling.Platform),
            IconSize = 16,
            Transition = TransitionSpec.Colors(),
            Hover = new PartDiff { Background = ColorRole.SurfaceSubtle },
            Focus = new PartDiff { Border = new ThemeBorder(3, ColorRole.FocusRing) },
            Pressed = new PartDiff { Background = ColorRole.SurfaceHighlight, Elevation = 0 },
        };

        var box = look.ApplyTo(Anatomy, Theme);

        box.Padding.Should().Be(EdgeInsets.Symmetric(6, 2));
        box.Background.Should().Be(Brush.Solid(Theme.Surface));
        box.Foreground.Should().Be(Theme.TextSecondary);
        box.Border.Should().Be(new Border(3, Theme.BorderStrong));
        box.CornerRadius.Should().Be(new CornerRadii(5));
        box.Elevation.Should().Be(2);
        box.Opacity.Should().Be(0.7f);
        box.Shadows.Should().Equal(new ShadowSpec(0, 0, 0, 1, Theme.BorderStrong) { Inner = true });
        box.Content.Should().Be(new ContentStyle
        {
            Role = TypeRole.Caption, Type = TypeStyle.OfSize(12, FontWeight.Bold, 0f, TypeScaling.Platform), MaxLines = 1, IconSize = 16,
        }, "the look's role, type and icon size merge into the component's, which keeps its line limit");
        box.Transition.Should().Be(TransitionSpec.Colors());
        box.Hover.Should().Be(new StyleDiff { Background = Theme.SurfaceSubtle });
        box.Focus.Should().Be(new StyleDiff { Border = new Border(3, Theme.FocusRing) });
        box.Pressed.Should().Be(new StyleDiff { Background = Theme.SurfaceHighlight, Elevation = 0 });
    }

    [Fact]
    public void TheShape_IsTheCornersOfItsOwn_OverTheThemesStep_OverTheBoxs()
    {
        var own = new CornerRadii(3);
        var box = Anatomy with { CornerRadius = new CornerRadii(9) };

        new PartStyle().ApplyTo(box, Theme).CornerRadius.Should().Be(new CornerRadii(9), "a look that states none keeps the box's");
        new PartStyle { Shape = ShapeScale.Large }.ApplyTo(box, Theme).CornerRadius
            .Should().Be(new CornerRadii(Theme.Shape(ShapeScale.Large)), "a step of the theme's scale, read from the theme");
        new PartStyle { Shape = ShapeScale.Large, CornerRadius = own }.ApplyTo(box, Theme).CornerRadius
            .Should().Be(own, "the corners of its own win over the step");
        Theme.Shape(ShapeScale.Large).Should().NotBe(9, "the step is not the box's value, or the case proves nothing");
    }

    [Fact]
    public void ANoneColour_ErasesWhatTheBoxStates_AndANullOneKeepsIt()
    {
        var filled = Anatomy with { Background = Theme.Surface, Foreground = Theme.TextPrimary };

        new PartStyle().ApplyTo(filled, Theme).Background.Should().Be(Brush.Solid(Theme.Surface));
        new PartStyle { Background = ThemeColor.None }.ApplyTo(filled, Theme).Background.Should().BeNull();
        new PartStyle { Foreground = ThemeColor.None }.ApplyTo(filled, Theme).Foreground.Should().BeNull();
    }

    [Fact]
    public void AColourOfAVariant_IsReadForTheVariantThePartIsDrawnIn()
    {
        var look = new PartStyle { Background = ColorRole.Base, Hover = new PartDiff { Background = ColorRole.Hover } };

        var box = look.ApplyTo(Anatomy, Theme, Variant.Destructive);

        box.Background.Should().Be(Brush.Solid(Theme.Colors(Variant.Destructive).Base));
        box.Hover!.Background.Should().Be(Brush.Solid(Theme.Colors(Variant.Destructive).Hover));
    }

    [Fact]
    public void ALookLaidOverAnother_RestatesOnlyWhatDiffers()
    {
        var recipe = new PartStyle
        {
            Background = ColorRole.Base,
            Foreground = ColorRole.OnBase,
            Hover = new PartDiff { Background = ColorRole.Hover, Elevation = 1 },
        };
        var restated = new PartStyle { Hover = new PartDiff { Elevation = 3 } };

        var merged = PartStyle.Merge(recipe, restated)!;

        merged.Background.Should().Be((ThemeBrush)ColorRole.Base);
        merged.Hover!.Elevation.Should().Be(3);
        merged.Hover.Background.Should().Be((ThemeBrush)ColorRole.Hover, "the recipe's hover fill is kept: a diff is merged, not replaced");
        PartStyle.Merge(null, null).Should().BeNull();
        PartStyle.Merge(recipe, null).Should().BeSameAs(recipe);
        PartStyle.Merge(null, recipe).Should().BeSameAs(recipe);
    }

    [Fact]
    public void ATypeRidesTheRoleItWasWrittenFor_WhenLooksAreMerged()
    {
        var under = new PartStyle { Role = TypeRole.Label, Type = TypeStyle.OfSize(13, FontWeight.SemiBold, 0f, TypeScaling.Platform) };

        PartStyle.Merge(under, new PartStyle { IconSize = 16 })!.Type.Should().Be(under.Type, "a look that names no role keeps the type");
        PartStyle.Merge(under, new PartStyle { Role = TypeRole.Caption })!.Type
            .Should().BeNull("a role named without a type must not inherit a type cut for the role under it");
    }

    [Fact]
    public void AStatesNearerShape_BeatsTheCornersUnderIt()
    {
        var under = new PartDiff { CornerRadius = new CornerRadii(999), Elevation = 1 };

        var merged = PartDiff.Merge(under, new PartDiff { Shape = ShapeScale.Small })!;

        merged.CornerRadius.Should().BeNull("corners farther down win over a step, so they go when a nearer diff names one");
        merged.Shape.Should().Be(ShapeScale.Small);
        merged.Elevation.Should().Be(1);
        PartDiff.Merge(under, new PartDiff { Elevation = 2 })!.CornerRadius.Should().Be(new CornerRadii(999));
    }

    [Fact]
    public void ANearerStepOfTheScale_WinsOverTheCornersStatedBeneathIt()
    {
        // Corners win over a step within ONE look. Across two, the nearer look wins whole: a page that asks for full corners
        // over a theme that states 4 drew the theme's 4 (#2568's review).
        var cornered = new PartStyle { CornerRadius = new CornerRadii(4), Shape = ShapeScale.Small };

        PartStyle.Merge(cornered, new PartStyle { Shape = ShapeScale.Full })!.ApplyTo(Anatomy, Theme).CornerRadius
            .Should().Be(new CornerRadii(Theme.Shape(ShapeScale.Full)));
        PartStyle.Merge(cornered, new PartStyle { Border = new ThemeBorder(1, ColorRole.Border) })!.CornerRadius
            .Should().Be(new CornerRadii(4), "a look that names no step keeps the corners beneath it");
        PartStyle.Merge(cornered, new PartStyle { Shape = ShapeScale.Full, CornerRadius = new CornerRadii(7) })!
            .ApplyTo(Anatomy, Theme).CornerRadius.Should().Be(new CornerRadii(7), "corners stated beside the step win over it");
    }

    [Fact]
    public void EveryMemberOfTheLook_IsMergedByTheLookOverIt()
    {
        // Each member, named alone by the look laid over, wins; every other one is the look under's.
        var under = Populated(1);
        foreach (var member in typeof(PartStyle).GetProperties().Where(p => p.SetMethod is { IsPublic: true }))
        {
            var over = new PartStyle();
            member.SetValue(over, member.GetValue(Populated(2)));
            var merged = PartStyle.Merge(under, over)!;
            // A transition is the one member laid over by channel rather than replaced (#2728).
            var expected = member.Name == nameof(PartStyle.Transition)
                ? TransitionSpec.Merge(under.Transition, over.Transition)
                : member.GetValue(over);
            member.GetValue(merged).Should().Be(expected, $"{member.Name}: the look laid over wins it");
            foreach (var other in typeof(PartStyle).GetProperties().Where(p => p.SetMethod is { IsPublic: true } && p != member))
            {
                // A type is dropped with the role that came with another one, and by no other member.
                if (other.Name == nameof(PartStyle.Type) && member.Name == nameof(PartStyle.Role)) continue;
                // And corners with the step that came over them.
                if (other.Name == nameof(PartStyle.CornerRadius) && member.Name == nameof(PartStyle.Shape)) continue;
                other.GetValue(merged).Should().Be(other.GetValue(under), $"{other.Name} dropped when {member.Name} is laid over");
            }
        }

        static PartStyle Populated(int seed) => new()
        {
            Padding = EdgeInsets.All(seed),
            Background = seed == 1 ? ColorRole.Surface : ColorRole.SurfaceSubtle,
            Foreground = seed == 1 ? ColorRole.TextPrimary : ColorRole.TextMuted,
            Border = new ThemeBorder(seed, seed == 1 ? ColorRole.Border : ColorRole.BorderStrong),
            CornerRadius = new CornerRadii(seed),
            Shape = seed == 1 ? ShapeScale.Small : ShapeScale.Large,
            Elevation = seed,
            Opacity = seed / 10f,
            Shadows = [new ThemeShadow(0, seed, 0, 0, ColorRole.Surface)],
            Role = seed == 1 ? TypeRole.Label : TypeRole.Caption,
            Type = TypeStyle.OfSize(10 + seed, FontWeight.Bold, 0f, TypeScaling.Platform),
            IconSize = seed == 1 ? 16 : 20,
            Transition = TransitionSpec.Colors(100 * seed),
            Hover = new PartDiff { Elevation = seed },
            Focus = new PartDiff { Elevation = seed },
            Pressed = new PartDiff { Elevation = seed },
            Disabled = new PartDiff { Elevation = seed },
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnOutlineWhoseColourIsNone_DrawsNoSide_AndALookThatStatesNoneKeepsTheBoxs(bool disabled)
    {
        var none = new PartStyle { Border = new ThemeBorder(2, ThemeColor.None) }.ApplyTo(Anatomy, Theme, disabled: disabled);

        none.Border.IsNone.Should().BeTrue("no colour is no line: the server drew a transparent 2dp border where the web drew none");
        new PartStyle { Border = new ThemeBorder(2, ColorRole.BorderStrong) }.ApplyTo(Anatomy, Theme, disabled: disabled)
            .Border.Start.Width.Should().Be(2);
        new PartStyle().ApplyTo(Anatomy, Theme, disabled: disabled).Border.Should().Be(Anatomy.Border);
    }

    // ---- shadows (#2482) ----------------------------------------------------------------------------------------------

    /// <summary>A recipe names a role, and a theme that recolours the role recolours the shadow: the list is resolved where
    /// the component builds, from the theme in hand.</summary>
    [Fact]
    public void AShadowThatNamesARole_IsReadFromTheTheme_InEveryState()
    {
        var look = new PartStyle
        {
            Shadows = [new ThemeShadow(0, 1, 2, 0, ColorRole.Border), new ShadowSpec(0, 2, 4, 0, Theme.TextPrimary)],
            Hover = new PartDiff { Shadows = [new ThemeShadow(0, 0, 0, 2, ColorRole.FocusRing)] },
        };
        // Photon but for the Border, recoloured.
        var brand = new BorderTokenTheme(Theme, Theme.Surface);

        look.ApplyTo(Anatomy, Theme).Shadows.Should().Equal(
            new ShadowSpec(0, 1, 2, 0, Theme.Border), new ShadowSpec(0, 2, 4, 0, Theme.TextPrimary));
        look.ApplyTo(Anatomy, brand).Shadows![0].Color.Should().Be(Theme.Surface);
        look.ApplyTo(Anatomy, Theme).Hover!.Shadows.Should().Equal(new ShadowSpec(0, 0, 0, 2, Theme.FocusRing));
    }

    /// <summary>A shadow whose colour is none is left out, a list laid over another replaces it whole, and an empty one is
    /// no shadow where none keeps the box's.</summary>
    [Fact]
    public void AShadowList_ReplacesTheOneBeneathWhole_AndAnEmptyOneIsNoShadow()
    {
        var box = Anatomy with { Shadows = [new ShadowSpec(0, 2, 4, 0, Theme.TextPrimary)] };

        new PartStyle().ApplyTo(box, Theme).Shadows.Should().BeSameAs(box.Shadows);
        new PartStyle { Shadows = [] }.ApplyTo(box, Theme).Shadows.Should().BeEmpty();
        new PartStyle { Shadows = [new ThemeShadow(0, 1, 2, 0, ThemeColor.None)] }.ApplyTo(box, Theme).Shadows.Should().BeEmpty();
        var merged = PartStyle.Merge(
            new PartStyle { Shadows = [new ThemeShadow(0, 1, 2, 0, ColorRole.Border), new ThemeShadow(0, 3, 4, 0, ColorRole.Border)] },
            new PartStyle { Shadows = [new ThemeShadow(0, 5, 6, 0, ColorRole.Border)] })!;
        merged.Shadows.Should().ContainSingle().Which.OffsetY.Should().Be(5);
        new PartStyle
        {
            Shadows = [new ThemeShadow(0, 1, 2, 0, ColorRole.Border)],
            Disabled = new PartDiff { Shadows = [] },
        }.ApplyTo(Anatomy, Theme, disabled: true).Shadows.Should().BeEmpty();
    }

    /// <summary><see cref="ThemeShadow"/> states what <see cref="ShadowSpec"/> states: a member added to one and not the
    /// other fails here, naming it, and the conversion from a literal carries each.</summary>
    [Fact]
    public void AThemeShadow_StatesEveryMemberAShadowStates()
    {
        var spec = typeof(ShadowSpec).GetProperties().Where(p => p.SetMethod is { IsPublic: true }).Select(p => p.Name);
        var theme = typeof(ThemeShadow).GetProperties().Where(p => p.SetMethod is { IsPublic: true }).Select(p => p.Name);
        theme.Should().BeEquivalentTo(spec);

        var literal = new ShadowSpec(1, 2, 3, 4, Theme.TextPrimary) { Inner = true };
        ((ThemeShadow)literal).Resolve(Theme).Should().Be(literal);
    }

    // ---- disabled -----------------------------------------------------------------------------------------------------

    private static PartStyle Filled() => new()
    {
        Background = ColorRole.Base,
        Foreground = ColorRole.OnBase,
        Border = new ThemeBorder(1, ColorRole.BorderStrong),
        Hover = new PartDiff { Background = ColorRole.Hover },
        Focus = new PartDiff { Border = new ThemeBorder(1, ColorRole.FocusRing) },
        Pressed = new PartDiff { Background = ColorRole.Pressed },
    };

    [Fact]
    public void ADisabledLook_ThatStatesNone_IsDimmedByTheThemesOpacity()
    {
        var colours = Theme.Colors(Variant.Primary);
        var box = Filled().ApplyTo(Anatomy, Theme, disabled: true);

        box.Background.Should().Be(Brush.Solid(colours.Base.WithOpacity(Theme.DisabledOpacity)));
        box.Foreground.Should().Be(colours.OnBase.WithOpacity(Theme.DisabledOpacity));
        box.Border.Start.Color.Should().Be(Theme.BorderStrong.WithOpacity(Theme.DisabledOpacity));

        // A theme with its own opacity (falei.pt's 0.45, where the SDK's is 0.38) is dimmed by it.
        var brand = new OpacityTheme(0.45f);
        Filled().ApplyTo(Anatomy, brand, disabled: true).Background
            .Should().Be(Brush.Solid(brand.Colors(Variant.Primary).Base.WithOpacity(0.45f)));
        brand.DisabledOpacity.Should().NotBe(Theme.DisabledOpacity);
    }

    [Fact]
    public void ADisabledLook_ThatStatesADiff_IsThatDiffLaidOverTheLookAtRest()
    {
        var look = Filled() with
        {
            Elevation = 1,
            Disabled = new PartDiff { Background = ColorRole.TextPrimary.WithOpacity(0.1f), Elevation = 0 },
        };

        var box = look.ApplyTo(Anatomy, Theme, disabled: true);

        box.Background.Should().Be(Brush.Solid(Theme.TextPrimary.WithOpacity(0.1f)));
        box.Elevation.Should().Be(0);
        box.Foreground.Should().Be(Theme.Colors(Variant.Primary).OnBase, "what the diff leaves is the look at rest, not dimmed");
        box.Border.Start.Color.Should().Be(Theme.BorderStrong);
    }

    [Fact]
    public void ADisabledLook_HasNoHoverFocusOrPressed_HoweverItIsStated()
    {
        foreach (var look in new[] { Filled(), Filled() with { Disabled = new PartDiff { Elevation = 0 } } })
        {
            var box = look.ApplyTo(Anatomy, Theme, disabled: true);
            box.Hover.Should().BeNull();
            box.Focus.Should().BeNull();
            box.Pressed.Should().BeNull();
        }

        var enabled = Filled().ApplyTo(Anatomy, Theme);
        enabled.Hover.Should().NotBeNull("the same look, enabled, has its states");
        enabled.Focus.Should().NotBeNull();
        enabled.Pressed.Should().NotBeNull();
    }

    [Fact]
    public void ARecipeThatStatesNoFill_StaysWithoutOne_WhenDisabled()
    {
        var look = new PartStyle { Foreground = ColorRole.OnBase, Disabled = new PartDiff { Foreground = ColorRole.TextMuted } };

        var box = look.ApplyTo(Anatomy, Theme, disabled: true);

        box.Background.Should().BeNull();
        box.Foreground.Should().Be(Theme.TextMuted);
    }

    /// <summary>A theme that is Photon's but for the opacity it dims a disabled control by.</summary>
    private sealed class OpacityTheme(float opacity) : IAppTheme
    {
        private static readonly IAppTheme Inner = PhotonTheme.Instance;
        public ColorToken Background => Inner.Background;
        public ColorToken Surface => Inner.Surface;
        public ColorToken SurfaceSubtle => Inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => Inner.SurfaceHighlight;
        public ColorToken Border => Inner.Border;
        public ColorToken BorderStrong => Inner.BorderStrong;
        public ColorToken TextPrimary => Inner.TextPrimary;
        public ColorToken TextSecondary => Inner.TextSecondary;
        public ColorToken TextMuted => Inner.TextMuted;
        public ColorToken TextInverse => Inner.TextInverse;
        public ColorToken FocusRing => Inner.FocusRing;
        public ColorToken LinkColor => Inner.LinkColor;
        public ColorToken Scrim => Inner.Scrim;
        public float DisabledOpacity => opacity;
        public VariantColors Colors(Variant variant) => Inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => Inner.Type(role);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => Inner.Elevation(level);
        public float Shape(ShapeScale scale) => Inner.Shape(scale);
    }
}
