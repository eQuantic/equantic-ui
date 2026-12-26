using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Material's icon buttons and chips are recipes of their slots (#2997), from Compose Material 3's token files at version
/// 41.1.19 (<c>IconButton*Tokens</c>, <c>*IconButtonTokens</c>, <c>*ChipTokens</c>, <c>StateLayerTokens</c>): each number
/// and role the change's design states, asserted by its name against the theme's roles.
/// </summary>
public class MaterialIconButtonAndChipTests
{
    private static readonly MaterialTheme M = MaterialTheme.Instance;
    private static MaterialColorRoles Roles => M.Value<MaterialColorRoles>();

    private sealed record Drawn(BoxStyle Container, BoxStyle Content);

    private static Drawn Button(IconButtonKind kind, SizeVariant? size = null, bool? toggle = null, bool disabled = false,
        IconButtonTheme? style = null)
    {
        var button = new IconButton(new Icon(Icons.Info), "Help", kind, size, style: style,
            selectedIcon: toggle is null ? null : new Icon(Icons.Check)) { Selected = toggle == true, Disabled = disabled };
        var box = (Box)((Pressable)button.BuildContainedAlone(new ComponentContext(M))).Child;
        return new Drawn(box.Style, InnerBox(box).Style);
    }

    /// <summary>The box that carries the glyph's ink and size, under the container.</summary>
    private static Box InnerBox(Box container)
    {
        var node = container.Child!;
        while (node is not Box)
        {
            node = node is Row row ? row.Children[0] : throw new InvalidOperationException($"no box under {node.GetType().Name}");
        }

        return (Box)node;
    }

    private static ColorToken? Fill(BoxStyle style) => style.Background is { } brush ? ((SolidBrush)brush).Color : null;

    [Theory]
    [InlineData(SizeVariant.XSmall, 32, 20)]
    [InlineData(SizeVariant.Small, 40, 24)]
    [InlineData(SizeVariant.Medium, 56, 24)]
    [InlineData(SizeVariant.Large, 96, 32)]
    [InlineData(SizeVariant.XLarge, 136, 40)]
    public void AnIconButton_IsItsSizesContainer_AroundItsSizesIcon(SizeVariant size, float side, float icon)
    {
        var drawn = Button(IconButtonKind.Standard, size);

        drawn.Container.Width.Should().Be((SizeValue)side, "ContainerHeight, and a uniform container is as wide");
        drawn.Container.Height.Should().Be((SizeValue)side);
        drawn.Content.Content!.IconSize.Should().Be(icon);
    }

    [Fact]
    public void AnIconButton_ThatNamesNoSize_IsTheSmallOne()
    {
        var drawn = Button(IconButtonKind.Standard);

        drawn.Container.Height.Should().Be((SizeValue)40, "IconButtonDefaults.smallContainerSize()");
        drawn.Content.Content!.IconSize.Should().Be(24);
    }

    [Theory]
    [InlineData(SizeVariant.XSmall, 8, 12, 1)]
    [InlineData(SizeVariant.Small, 8, 12, 1)]
    [InlineData(SizeVariant.Medium, 12, 16, 1)]
    [InlineData(SizeVariant.Large, 16, 28, 2)]
    [InlineData(SizeVariant.XLarge, 16, 28, 3)]
    public void AnIconButtonsShapes_AreItsSizes(SizeVariant size, float pressed, float selected, float outline)
    {
        var plain = Button(IconButtonKind.Outline, size);
        plain.Container.CornerRadius.Should().Be(new CornerRadii(999), "ContainerShapeRound is CornerFull");
        plain.Container.Pressed!.CornerRadius.Should().Be(new CornerRadii(pressed), "PressedContainerShape");
        plain.Container.Border.Start.Width.Should().Be(outline, "OutlinedOutlineWidth");

        Button(IconButtonKind.Filled, size, toggle: true).Container.CornerRadius
            .Should().Be(new CornerRadii(selected), "SelectedContainerShapeRound");
        Button(IconButtonKind.Filled, size, toggle: false).Container.CornerRadius.Should().Be(new CornerRadii(999));
    }

    [Fact]
    public void AStandardIconButton_IsOnSurfaceVariant_AndPrimaryWhenOn()
    {
        var primary = M.Colors(Variant.Primary);
        foreach (var plain in new[] { Button(IconButtonKind.Standard), Button(IconButtonKind.Standard, toggle: false) })
        {
            plain.Content.Foreground.Should().Be(Roles.OnSurfaceVariant);
            plain.Container.Background.Should().BeNull("a standard icon button has no container");
            Fill(Button(IconButtonKind.Standard).Container).Should().BeNull();
        }

        Button(IconButtonKind.Standard, toggle: true).Content.Foreground.Should().Be(primary.Base);
    }

    [Fact]
    public void AFilledIconButton_HasThreeLooks()
    {
        var primary = M.Colors(Variant.Primary);
        foreach (var filled in new[] { Button(IconButtonKind.Filled), Button(IconButtonKind.Filled, toggle: true) })
        {
            Fill(filled.Container).Should().Be(primary.Base);
            filled.Content.Foreground.Should().Be(primary.OnBase);
        }

        var off = Button(IconButtonKind.Filled, toggle: false);
        Fill(off.Container).Should().Be(Roles.SurfaceContainer, "UnselectedContainerColor");
        off.Content.Foreground.Should().Be(Roles.OnSurfaceVariant, "UnselectedColor");
    }

    [Fact]
    public void ATonalIconButton_IsTheSecondaryContainer_AndSecondaryWhenOn()
    {
        var secondary = M.Colors(Variant.Secondary);
        foreach (var tonal in new[] { Button(IconButtonKind.Tonal), Button(IconButtonKind.Tonal, toggle: false) })
        {
            Fill(tonal.Container).Should().Be(secondary.Subtle, "SecondaryContainer");
            tonal.Content.Foreground.Should().Be(secondary.OnSubtle);
        }

        var on = Button(IconButtonKind.Tonal, toggle: true);
        Fill(on.Container).Should().Be(secondary.Base);
        on.Content.Foreground.Should().Be(secondary.OnBase);
    }

    [Fact]
    public void AnOutlinedIconButton_IsOutlineVariant_AndInverseWhenOn()
    {
        foreach (var plain in new[] { Button(IconButtonKind.Outline), Button(IconButtonKind.Outline, toggle: false) })
        {
            plain.Container.Border.Start.Color.Should().Be(Roles.OutlineVariant);
            plain.Container.Border.Overlay.Should().BeTrue("Compose draws it over the container, so it takes no room");
            plain.Content.Foreground.Should().Be(Roles.OnSurfaceVariant);
        }

        var on = Button(IconButtonKind.Outline, toggle: true);
        Fill(on.Container).Should().Be(Roles.InverseSurface);
        on.Content.Foreground.Should().Be(Roles.InverseOnSurface);
        on.Container.Border.IsNone.Should().BeTrue("a selected outlined icon button has no outline");
    }

    [Fact]
    public void ADisabledIconButton_IsOnSurface_AtItsOpacities()
    {
        var filled = Button(IconButtonKind.Filled, disabled: true);
        Fill(filled.Container).Should().Be(Roles.OnSurface.WithOpacity(0.1f), "DisabledContainerOpacity");
        filled.Content.Foreground.Should().Be(Roles.OnSurface.WithOpacity(0.38f), "DisabledOpacity");
        filled.Container.Hover.Should().BeNull();

        var standard = Button(IconButtonKind.Standard, disabled: true);
        standard.Container.Background.Should().BeNull();
        standard.Content.Foreground.Should().Be(Roles.OnSurface.WithOpacity(0.38f));
    }

    [Fact]
    public void AnIconButtonsStateLayers_AreItsInk()
    {
        var box = Button(IconButtonKind.Filled).Container;
        var primary = M.Colors(Variant.Primary);

        box.Hover!.Background.Should().Be(Brush.Solid(primary.OnBase.WithOpacity(0.08f).Over(primary.Base)));
        box.Focus!.Background.Should().Be(Brush.Solid(primary.OnBase.WithOpacity(0.1f).Over(primary.Base)));
        box.Pressed!.Background.Should().Be(Brush.Solid(primary.OnBase.WithOpacity(0.1f).Over(primary.Base)));
    }

    private static (BoxStyle Box, Row Content) Chip(ChipKind kind, bool selected = false, ChipTheme? style = null,
        VisualNode? avatar = null, Action? onRemove = null)
    {
        var chip = new Components.Chip("Income", kind, selected, () => { }, onRemove, avatar, style);
        var node = chip.BuildContainedAlone(new ComponentContext(M));
        var box = (Box)(node is Pressable pressable ? pressable.Child : node);
        return (box.Style, (Row)box.Child!);
    }

    [Theory]
    [InlineData(ChipKind.Filter)]
    [InlineData(ChipKind.Input)]
    [InlineData(ChipKind.Tag)]
    public void AChip_IsThirtyTwoHigh_WithTheSmallShape_AndLabelLarge(ChipKind kind)
    {
        var (box, content) = Chip(kind);

        box.Height.Should().Be((SizeValue)32);
        box.CornerRadius.Should().Be(new CornerRadii(8), "ContainerShape is CornerSmall");
        box.Content!.Type.Should().Be(new TypeStyle(14, 20, FontWeight.Medium, 0.1f, TypeScaling.Platform));
        box.Content.IconSize.Should().Be(18);
        content.Gap.Should().Be(8);
    }

    [Fact]
    public void AFilterChip_IsOutlinedWhileOff_AndTheSecondaryContainerWhileOn()
    {
        var secondary = M.Colors(Variant.Secondary);

        var (off, _) = Chip(ChipKind.Filter);
        off.Background.Should().BeNull("FlatContainerColor is none");
        off.Border.Start.Width.Should().Be(1);
        off.Border.Start.Color.Should().Be(Roles.OutlineVariant, "FlatUnselectedOutlineColor");
        off.Foreground.Should().Be(Roles.OnSurfaceVariant, "UnselectedLabelTextColor");

        var (on, content) = Chip(ChipKind.Filter, selected: true);
        Fill(on).Should().Be(secondary.Subtle, "FlatSelectedContainerColor is SecondaryContainer");
        on.Border.IsNone.Should().BeTrue("FlatSelectedOutlineWidth is 0");
        on.Foreground.Should().Be(secondary.OnSubtle);
        on.Hover!.Elevation.Should().Be(1, "FlatSelectedHoverContainerElevation is Level1");
        on.Hover.Background.Should().Be(Brush.Solid(secondary.OnSubtle.WithOpacity(0.08f).Over(secondary.Subtle)));
        ((Box)content.Children[0]).Style.Foreground.Should().Be(secondary.OnSubtle, "SelectedLeadingIconColor");
    }

    [Fact]
    public void WhatLeadsAChipsLabel_TakesTheRoleOfItsKindAndCondition()
    {
        var primary = M.Colors(Variant.Primary);
        static BoxStyle Leading((BoxStyle Box, Row Content) chip) => ((Box)chip.Content.Children[0]).Style;
        var avatar = new Icon(Icons.Info);

        Leading(Chip(ChipKind.Filter, avatar: avatar)).Foreground.Should().Be(primary.Base, "UnselectedLeadingIconColor");
        Leading(Chip(ChipKind.Tag, avatar: avatar)).Foreground.Should().Be(primary.Base, "SuggestionChipTokens.LeadingIconColor");
        Leading(Chip(ChipKind.Input, avatar: avatar)).Foreground.Should().Be(Roles.OnSurfaceVariant,
            "InputChipTokens.UnselectedLeadingIconColor");
        Leading(Chip(ChipKind.Input, selected: true, avatar: avatar)).Foreground.Should().Be(primary.Base,
            "InputChipTokens.SelectedLeadingIconColor");
    }

    [Fact]
    public void AnInputChipsRemoveGlyph_IsItsLabelsInk_AtEighteen()
    {
        var (box, content) = Chip(ChipKind.Input, onRemove: () => { });
        var remove = (Icon)((Pressable)content.Children[^1]).Child;

        remove.Size.Should().Be(18, "TrailingIconSize");
        remove.Color.Should().BeNull("UnselectedTrailingIconColor is the label's, OnSurfaceVariant");
        box.Foreground.Should().Be(Roles.OnSurfaceVariant);
    }

    // Chip.kt, InputChipDefaults.contentPadding (lines 2678 to 2688) and inputChipPadding (4292 to 4302):
    //     val start = if (hasAvatar || !hasLeadingIcon) 4.dp else 8.dp
    //     val end = if (hasTrailingIcon) 8.dp else 4.dp
    // and ChipContent (3380 to 3415) lays a zero-wide Spacer where nothing leads or trails, with the arrangement's 8 around
    // it, so the label stands 12 from an edge that holds nothing.
    [Theory]
    [InlineData(false, false, 12, 12)]
    [InlineData(false, true, 12, 8)]
    [InlineData(true, false, 4, 12)]
    [InlineData(true, true, 4, 8)]
    public void AnInputChipsSides_FollowWhatLeadsAndTrailsItsLabel(bool avatar, bool removes, float start, float end)
    {
        var (box, content) = Chip(ChipKind.Input, avatar: avatar ? new Icon(Icons.Person) : null,
            onRemove: removes ? () => { } : null);

        box.Padding.Should().Be(new EdgeInsets(start, 0, end, 0));
        content.Gap.Should().Be(8);
    }

    [Fact]
    public void AChipNobodyCanPress_HasNoStates_InWhatLeadsItsLabelEither()
    {
        // Material's input chip states a hover, a focus and a press for what leads it, and the chip is not pressed.
        var (box, content) = Chip(ChipKind.Input, avatar: new Icon(Icons.Person));
        var lead = ((Box)content.Children[0]).Style;

        box.Hover.Should().BeNull();
        lead.Foreground.Should().Be(Roles.OnSurfaceVariant, "what leads keeps its look at rest");
        lead.Hover.Should().BeNull("the icon alone would change colour under the pointer");
        lead.Focus.Should().BeNull();
        lead.Pressed.Should().BeNull();

        var lit = new ChipTheme
        {
            Icon = ChipStyles.Every(new PartStyle { Hover = new PartDiff { Foreground = ColorRole.Base } }),
        };
        var (_, pressed) = Chip(ChipKind.Filter, style: lit, avatar: new Icon(Icons.Person));
        ((Box)pressed.Children[0]).Style.Hover.Should().NotBeNull("a chip that is pressed keeps them");
    }

    // IconButtonDefaults.kt, outlinedIconButtonVibrantBorder (lines 851 to 859): OutlinedIconButtonTokens.OutlineColor
    // .copy(alpha = OutlinedIconButtonTokens.DisabledOpacity) while disabled.
    [Theory]
    [InlineData(SizeVariant.Small, 1)]
    [InlineData(SizeVariant.Large, 2)]
    public void ADisabledOutlinedIconButton_KeepsItsOutline_AtThirtyEight(SizeVariant size, float width)
    {
        foreach (var disabled in new[]
        {
            Button(IconButtonKind.Outline, size, disabled: true),
            Button(IconButtonKind.Outline, size, toggle: false, disabled: true),
        })
        {
            disabled.Container.Border.Start.Color.Should().Be(Roles.OutlineVariant.WithOpacity(0.38f));
            disabled.Container.Border.Start.Width.Should().Be(width);
            disabled.Container.Border.Overlay.Should().BeTrue();
        }

        Button(IconButtonKind.Outline, size, toggle: true, disabled: true).Container.Border.IsNone
            .Should().BeTrue("a selected outlined icon button has no outline, disabled or not");
    }

    // The narrow and wide containers: each size's icon between its NarrowLeadingSpace and NarrowTrailingSpace, or its
    // WideLeadingSpace and WideTrailingSpace (IconButtonXSmallTokens to IconButtonXLargeTokens).
    [Theory]
    [InlineData(SizeVariant.XSmall, 32, 28, 40)]
    [InlineData(SizeVariant.Small, 40, 32, 52)]
    [InlineData(SizeVariant.Medium, 56, 48, 72)]
    [InlineData(SizeVariant.Large, 96, 64, 128)]
    [InlineData(SizeVariant.XLarge, 136, 104, 184)]
    public void ANarrowAndAWideIconButton_KeepTheirSizesHeight(SizeVariant size, float height, float narrow, float wide)
    {
        foreach (var (style, width) in new[] { (MaterialIconButtons.Narrow, narrow), (MaterialIconButtons.Wide, wide) })
        {
            var drawn = Button(IconButtonKind.Filled, size, style: style);

            drawn.Container.Width.Should().Be((SizeValue)width);
            drawn.Container.Height.Should().Be((SizeValue)height);
        }
    }

    // AssistChipTokens: LabelTextColor OnSurface, IconColor Primary, FlatOutlineColor OutlineVariant,
    // FlatFocusOutlineColor OnSurface. SuggestionChipTokens: OnSurfaceVariant for the label and the focused outline,
    // Primary for what leads.
    [Fact]
    public void AnAssistChipAndASuggestionChip_DifferInTheirInk()
    {
        var primary = M.Colors(Variant.Primary);
        foreach (var (style, ink) in new[]
        {
            (MaterialChips.Assist, Roles.OnSurface),
            (MaterialChips.Suggestion, Roles.OnSurfaceVariant),
        })
        {
            var (box, content) = Chip(ChipKind.Filter, style: style, avatar: new Icon(Icons.Info));

            box.Foreground.Should().Be(ink);
            box.Background.Should().BeNull("a flat chip has no container");
            box.Border.Start.Color.Should().Be(Roles.OutlineVariant);
            box.Focus!.Border!.Value.Start.Color.Should().Be(ink, "FlatFocusOutlineColor");
            box.Hover!.Background.Should().Be(Brush.Solid(ink.WithOpacity(0.08f)));
            ((Box)content.Children[0]).Style.Foreground.Should().Be(primary.Base);
        }
    }

    [Fact]
    public void ADisabledFilterChipThatIsOff_IsOnSurface_AtItsOpacities()
    {
        var chip = new Components.Chip("Income", onPressed: () => { }, disabled: true);
        var box = ((Box)((Pressable)chip.BuildContainedAlone(new ComponentContext(M))).Child).Style;

        box.Foreground.Should().Be(Roles.OnSurface.WithOpacity(0.38f), "DisabledLabelTextColor at its opacity");
        box.Border.Start.Color.Should().Be(Roles.OnSurface.WithOpacity(0.12f), "FlatDisabledUnselectedOutlineColor");
        box.Background.Should().BeNull();
        box.Hover.Should().BeNull();
    }
}
