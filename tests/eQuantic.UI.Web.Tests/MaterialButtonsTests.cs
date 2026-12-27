using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Material's buttons are recipes of its slot, each from Compose Material 3's token files at 41.1.19 (#2568, task 6.3): every
/// recipe is complete, so that laid over <see cref="ButtonTheme.Default"/> it draws what it draws alone and nothing of
/// Photon's shows through; the elevated button draws the same whatever variant it is handed to; and each value the design
/// states is asserted by its name against the theme's role.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): a text recipe that states a padding of its own fails
/// <see cref="Text_HasNoContainer_APrimaryLabel_AndItsSizesPadding"/>, and an elevated look that leaves its outline out fails
/// <see cref="TheElevatedButton_DrawsTheSame_InEveryVariant"/> on the outline variant.
/// </para>
/// </summary>
public class MaterialButtonsTests
{
    private static readonly IAppTheme[] Themes = [MaterialTheme.Instance, MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x6A, 0x60))];

    /// <summary>The box a button builds before its look is laid over it, which the recipes meet.</summary>
    private static readonly BoxStyle Anatomy = new()
    {
        Height = 40,
        Padding = EdgeInsets.Symmetric(24, 0),
        Content = new ContentStyle { MaxLines = 1, IconSize = 20 },
    };

    public static TheoryData<int, Variant, bool> Cells()
    {
        var cells = new TheoryData<int, Variant, bool>();
        for (var theme = 0; theme < Themes.Length; theme++)
            foreach (var variant in Enum.GetValues<Variant>())
                foreach (var disabled in new[] { false, true }) cells.Add(theme, variant, disabled);
        return cells;
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void EveryRecipe_IsComplete_LaidOverThePhotonDefault(int themeIndex, Variant variant, bool disabled)
    {
        var theme = Themes[themeIndex];
        var alone = theme.Button!.Container!.Of(variant);
        var over = PartStyle.Merge(ButtonTheme.Default.Container!.Of(variant), alone)!;

        over.ApplyTo(Anatomy, theme, variant, disabled).Should().Be(alone.ApplyTo(Anatomy, theme, variant, disabled),
            $"{variant}{(disabled ? " disabled" : "")}: a member Photon's recipe states and Material's does not would show through");
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void EveryRecipe_IsCompleteAtEverySize_LaidOverThePhotonDefault(int themeIndex, Variant variant, bool disabled)
    {
        var theme = Themes[themeIndex];
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            // Within a layer the size's look and then the kind's, as the button lays them (#2570).
            PartStyle Layer(ButtonTheme slot) =>
                PartStyle.Merge(slot.Controls!.Container!.Of(size), slot.Container!.Of(variant))!;
            var alone = Layer(theme.Button!);
            var over = PartStyle.Merge(Layer(ButtonTheme.Default), alone)!;

            over.ApplyTo(Anatomy, theme, variant, disabled).Should().Be(alone.ApplyTo(Anatomy, theme, variant, disabled),
                $"{variant} {size}{(disabled ? " disabled" : "")}: a member Photon's button states and Material's does not would show through");
        }
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void TheElevatedButton_DrawsTheSame_InEveryVariant(int themeIndex, Variant variant, bool disabled)
    {
        var theme = Themes[themeIndex];
        BoxStyle Drawn(Variant of) => ((Box)((Pressable)new Components.Button("Save", of, style: MaterialButtons.Elevated)
            { Disabled = disabled }.BuildContainedAlone(new ComponentContext(theme))).Child).Style;

        Drawn(variant).Should().Be(Drawn(Variant.Primary), $"{variant}: a style that is a whole kind draws as itself in every variant");
    }

    [Fact]
    public void TheButtonsFloor_AndLabel_AreMaterials()
    {
        MaterialTheme.Instance.Button!.MinWidth.Should().Be(58, "ButtonDefaults.MinWidth");
        foreach (var variant in Enum.GetValues<Variant>())
            Built(variant).Content!.Type.Should().Be(new TypeStyle(14, 20, FontWeight.Medium, 0.1f, TypeScaling.Platform),
                $"{variant}: Label large, the small button's: 14, weight 500, tracking 0.1, in sp");
    }

    // ---- each value of the design's table, by its name --------------------------------------------------------------

    private static BoxStyle Drawn(Variant variant, bool disabled = false, ButtonTheme? style = null)
    {
        var theme = MaterialTheme.Instance;
        var slot = ButtonTheme.Merge(ButtonTheme.Default, ButtonTheme.Merge(theme.Button, style))!;
        return slot.Container!.Of(variant).ApplyTo(Anatomy, theme, variant, disabled);
    }

    private static readonly IAppTheme M = MaterialTheme.Instance;

    /// <summary>The box a button that states no size builds, its size's look and its kind's.</summary>
    private static BoxStyle Built(Variant variant, ButtonTheme? style = null) =>
        ((Box)((Pressable)new Components.Button("Save", variant, style: style).BuildContainedAlone(new ComponentContext(M))).Child).Style;

    [Fact]
    public void APressedButton_TakesTheSmallShape_AndGlidesToItOnTheGeometryChannel()
    {
        foreach (var variant in Enum.GetValues<Variant>())
        {
            var box = Built(variant);
            box.Pressed!.CornerRadius.Should().Be(new CornerRadii(8), $"{variant}: PressedContainerShape is CornerSmall");
            box.Transition!.Value.MotionOf(StyleChannels.Corners).Should().NotBeNull($"{variant}: a corner glides");
        }
        Built(Variant.Primary, MaterialButtons.Elevated).Pressed!.CornerRadius.Should().Be(new CornerRadii(8));
    }

    // Compose's Ripple.kt and internal/Elevation.kt (androidx-main, tokens VERSION 41.1.19), entry by entry.
    [Fact]
    public void EachChannelOfAButton_MovesAsComposeMovesIt()
    {
        var linear = new Curve(0, 0, 1, 1);
        foreach (var variant in Enum.GetValues<Variant>())
        {
            var box = Drawn(variant);
            var rest = box.Transition!.Value;
            rest.MotionOf(StyleChannels.Colors).Should().Be(new TransitionSpec(StyleChannels.Colors, 15) { Easing = linear },
                $"{variant}: a state layer comes and goes over DefaultTweenSpec, 15 ms linear");
            rest.MotionOf(StyleChannels.Shadow).Should().Be(
                new TransitionSpec(StyleChannels.Shadow, 120) { Easing = new Curve(0.4f, 0, 0.6f, 1) },
                $"{variant}: a shadow goes back over HoveredOutgoingSpec");
            rest.MotionOf(StyleChannels.Corners).Should().Be(TransitionSpec.Of(StyleChannels.Corners, Motion.Press),
                $"{variant}: the shape keeps what it had, until a spring can be said (#2465, #341)");

            box.Focus!.Transition!.Value.MotionOf(StyleChannels.Colors).Should().Be(
                new TransitionSpec(StyleChannels.Colors, 45) { Easing = linear }, $"{variant}: a focus comes over FocusTweenSpec");

            var disabled = Drawn(variant, disabled: true).Transition!.Value;
            foreach (var channel in (StyleChannels[])[StyleChannels.Colors, StyleChannels.Shadow, StyleChannels.Corners])
                disabled.MotionOf(channel)!.Value.DurationMs.Should().Be(0, $"{variant}: a button is disabled at once");
        }

        var incoming = new TransitionSpec(StyleChannels.Shadow, 120) { Easing = new Curve(0.4f, 0, 0.2f, 1) };
        foreach (var box in (BoxStyle[])[Drawn(Variant.Primary), Drawn(Variant.Secondary),
                     Drawn(Variant.Primary, style: MaterialButtons.Elevated)])
            box.Hover!.Transition!.Value.MotionOf(StyleChannels.Shadow).Should().Be(incoming, "DefaultIncomingSpec");
    }

    [Fact]
    public void ADisabledIcon_IsOnSurface_WhereItsLabelIsOnSurfaceVariant_BothAtThirtyEightPercent()
    {
        (Box Container, Box Lead) Built(bool disabled)
        {
            var button = new Components.Button("Save", leading: new Icon(Icons.Check), disabled: disabled);
            var container = (Box)((Pressable)button.BuildContainedAlone(new ComponentContext(M))).Child;
            return (container, (Box)((Row)container.Child!).Children[0]);
        }

        var (label, lead) = Built(disabled: true);
        lead.Style.Foreground.Should().Be(M.TextPrimary.WithOpacity(0.38f), "DisabledIconColor is OnSurface");
        label.Style.Foreground.Should().Be(M.TextSecondary.WithOpacity(0.38f), "DisabledLabelTextColor is OnSurfaceVariant");
        Built(disabled: false).Lead.Style.Foreground.Should().BeNull("an enabled icon takes the label's colour");
    }

    [Fact]
    public void Filled_IsPrimary_UnderOnPrimary_WithItsStateLayersAndElevations()
    {
        var primary = M.Colors(Variant.Primary);
        var box = Drawn(Variant.Primary);

        box.Background.Should().Be(Brush.Solid(primary.Base), "FilledButtonTokens.ContainerColor is Primary");
        box.Foreground.Should().Be(primary.OnBase, "its label is OnPrimary");
        box.Elevation.Should().Be(0);
        box.Hover!.Background.Should().Be(Brush.Solid(primary.OnBase.WithOpacity(0.08f).Over(primary.Base)), "StateLayerTokens.HoverOpacity over the container");
        box.Hover.Elevation.Should().Be(1, "HoveredContainerElevation is level 1");
        box.Focus!.Background.Should().Be(Brush.Solid(primary.OnBase.WithOpacity(0.1f).Over(primary.Base)), "StateLayerTokens.FocusOpacity");
        box.Focus.Elevation.Should().Be(0);
        box.Pressed!.Background.Should().Be(Brush.Solid(primary.OnBase.WithOpacity(0.1f).Over(primary.Base)), "StateLayerTokens.PressedOpacity");
        box.Pressed.Elevation.Should().Be(0);
    }

    [Fact]
    public void FilledTonal_IsTheSecondaryContainer_UnderItsInk()
    {
        var secondary = M.Colors(Variant.Secondary);
        var box = Drawn(Variant.Secondary);

        box.Background.Should().Be(Brush.Solid(secondary.Subtle), "FilledTonalButtonTokens.ContainerColor is SecondaryContainer");
        box.Foreground.Should().Be(secondary.OnSubtle, "OnSecondaryContainer");
        box.Hover!.Background.Should().Be(Brush.Solid(secondary.OnSubtle.WithOpacity(0.08f).Over(secondary.Subtle)));
        box.Hover.Elevation.Should().Be(1);
    }

    [Fact]
    public void TheDisabledContainer_IsOnSurfaceAtTenPercent_AndItsLabelOnSurfaceVariantAtThirtyEight()
    {
        foreach (var variant in new[] { Variant.Primary, Variant.Secondary, Variant.Destructive, Variant.Tertiary })
        {
            var box = Drawn(variant, disabled: true);
            box.Background.Should().Be(Brush.Solid(M.TextPrimary.WithOpacity(0.1f)), $"{variant}: DisabledContainerColor OnSurface at DisabledContainerOpacity");
            box.Foreground.Should().Be(M.TextSecondary.WithOpacity(0.38f), $"{variant}: DisabledLabelTextColor OnSurfaceVariant at 0.38");
            box.Elevation.Should().Be(0, "DisabledContainerElevation is level 0");
            box.Hover.Should().BeNull("a disabled control has no hover");
        }
    }

    [Fact]
    public void Outlined_HasNoContainer_AOneDpOutlineVariantOutline_AndAnOnSurfaceVariantLabel()
    {
        var box = Drawn(Variant.Outline);

        box.Background.Should().BeNull();
        box.Border.Start.Width.Should().Be(1, "ButtonSmallTokens.OutlinedOutlineWidth");
        box.Border.Start.Color.Should().Be(M.Border, "OutlineVariant");
        box.Border.Overlay.Should().BeTrue("Compose's border takes no room");
        box.Foreground.Should().Be(M.TextSecondary, "OnSurfaceVariant");
        box.Hover!.Background.Should().Be(Brush.Solid(M.TextSecondary.WithOpacity(0.08f)), "the label's colour at the hover layer, over nothing");

        var disabled = Drawn(Variant.Outline, disabled: true);
        disabled.Background.Should().BeNull("an outlined button has no container to dim");
        disabled.Foreground.Should().Be(M.TextSecondary.WithOpacity(0.38f));
        disabled.Border.Start.Color.Should().Be(M.Border, "DisabledOutlineColor is OutlineVariant, at full strength");
    }

    [Theory]
    [InlineData(Variant.Ghost)]
    [InlineData(Variant.Link)]
    public void Text_HasNoContainer_APrimaryLabel_AndItsSizesPadding(Variant variant)
    {
        // A link is the package's own, padded by 12 at every size, where a text button is padded as its size is.
        var (stated, built) = variant == Variant.Link ? (12f, 12f) : (24f, 16f);

        var box = Drawn(variant);

        box.Background.Should().BeNull();
        box.Border.IsNone.Should().BeTrue();
        box.Foreground.Should().Be(M.Colors(Variant.Primary).Base, "TextButtonTokens.LabelTextColor is Primary");
        box.Padding.Should().Be(EdgeInsets.Symmetric(stated, 0), "the recipe states none for a text button, so the box's holds");
        Built(variant).Padding.Should().Be(EdgeInsets.Symmetric(built, 0), "contentPaddingFor the small button");
        box.Hover!.Background.Should().Be(Brush.Solid(M.Colors(Variant.Primary).Base.WithOpacity(0.08f)));
        Drawn(variant, disabled: true).Foreground.Should().Be(M.TextSecondary.WithOpacity(0.38f));
    }

    [Fact]
    public void Elevated_IsSurfaceContainerLow_UnderAPrimaryLabel_AtLevelsOneTwoOneOneZero()
    {
        var primary = M.Colors(Variant.Primary);
        var box = Drawn(Variant.Link, style: MaterialButtons.Elevated);

        box.Background.Should().Be(Brush.Solid(M.Surface), "ElevatedButtonTokens.ContainerColor is SurfaceContainerLow");
        box.Foreground.Should().Be(primary.Base, "its label is Primary");
        box.Elevation.Should().Be(1);
        box.Hover!.Elevation.Should().Be(2, "HoveredContainerElevation is level 2");
        box.Hover.Background.Should().Be(Brush.Solid(primary.Base.WithOpacity(0.08f).Over(M.Surface)));
        box.Focus!.Elevation.Should().Be(1);
        box.Pressed!.Elevation.Should().Be(1);
        Drawn(Variant.Link, disabled: true, style: MaterialButtons.Elevated).Elevation.Should().Be(0);
    }

    [Fact]
    public void TheOtherVariants_TakeTheFilledRecipe_InTheirOwnColours()
    {
        foreach (var variant in new[] { Variant.Destructive, Variant.Tertiary, Variant.Success, Variant.Warning, Variant.Info })
        {
            var colours = M.Colors(variant);
            var box = Drawn(variant);
            box.Background.Should().Be(Brush.Solid(colours.Base), $"{variant}");
            box.Foreground.Should().Be(colours.OnBase);
            box.Hover!.Background.Should().Be(Brush.Solid(colours.OnBase.WithOpacity(0.08f).Over(colours.Base)));
        }
    }
}
