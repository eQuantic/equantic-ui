using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material Design 3 as a write-once <see cref="IAppTheme"/> — themes every shared component on BOTH
/// targets (web realizer → DOM+CSS, native realizer → Photon pixels) purely by swapping the theme,
/// exactly the surface a developer uses to brand eQuantic.UI. Two flavours:
/// <list type="bullet">
///   <item><see cref="Instance"/> — the fixed M3 BASELINE scheme (dynamic-color seed #6750A4).</item>
///   <item><see cref="FromSeed"/> — DYNAMIC COLOR: a full theme DERIVED from any seed color via HCT
///   tonal palettes (the real M3 algorithm — CAM16 hue/chroma + CIE L* tone).</item>
/// </list>
/// Color comes from <see cref="MaterialColors"/>, and Material's roles under Material's names are published in
/// <see cref="Values"/> (<see cref="MaterialColorRoles"/>); type/shape/elevation (seed-independent) live here.
/// </summary>
public sealed class MaterialTheme : IAppTheme
{
    private readonly MaterialColors _colors;

    private MaterialTheme(MaterialColors colors)
    {
        _colors = colors;
        Values = ThemeValues.Of(colors.Roles);
    }

    /// <summary>The fixed M3 baseline theme (seed #6750A4).</summary>
    public static readonly MaterialTheme Instance = new(MaterialColors.Baseline);

    /// <summary>
    /// A Material theme DERIVED from a seed color — the M3 dynamic-color algorithm: the seed's HCT
    /// hue anchors the primary/secondary/tertiary/neutral tonal palettes, and every role reads its
    /// canonical M3 tone (e.g. brand blue #0050A0 → a coherent blue Material theme, light + dark).
    /// </summary>
    public static MaterialTheme FromSeed(Color seed) => new(MaterialColors.FromSeed(seed));

    // ---- Surfaces & text (delegated to the color scheme) -----------------------------------------
    public ColorToken Background => _colors.Background;
    public ColorToken Surface => _colors.Surface;
    public ColorToken SurfaceSubtle => _colors.SurfaceSubtle;
    public ColorToken SurfaceHighlight => _colors.SurfaceHighlight;
    public ColorToken Border => _colors.Border;
    public ColorToken BorderStrong => _colors.BorderStrong;
    public ColorToken TextPrimary => _colors.TextPrimary;
    public ColorToken TextSecondary => _colors.TextSecondary;
    public ColorToken TextMuted => _colors.TextMuted;
    public ColorToken TextInverse => _colors.TextInverse;
    public ColorToken FocusRing => _colors.FocusRing;
    public ColorToken LinkColor => _colors.LinkColor;
    public ColorToken Scrim => _colors.Scrim;

    public float DisabledOpacity => 0.38f;

    /// <summary>
    /// Material's colour roles under Material's names (<see cref="MaterialColorRoles"/>), for a component that
    /// needs a role the vocabulary does not name: <c>context.Theme.Value&lt;MaterialColorRoles&gt;().InverseSurface</c>.
    /// The baseline's, or the ones derived from the seed.
    /// </summary>
    public ThemeValues Values { get; }

    public VariantColors Colors(Variant variant)
    {
        var transparent = new ColorToken(Color.Transparent);
        return variant switch
        {
            Variant.Primary => _colors.Primary,
            Variant.Secondary => _colors.Secondary,
            Variant.Tertiary => _colors.Tertiary,
            Variant.Destructive => _colors.Destructive,
            Variant.Success => _colors.Success,
            Variant.Warning => _colors.Warning,
            Variant.Info => _colors.Info,
            Variant.Outline or Variant.Ghost => new VariantColors(
                Base: transparent, OnBase: TextPrimary, Pressed: SurfaceSubtle,
                Subtle: transparent, OnSubtle: TextPrimary),
            Variant.Link => new VariantColors(
                Base: transparent, OnBase: LinkColor, Pressed: transparent,
                Subtle: transparent, OnSubtle: LinkColor),
            _ => _colors.Primary,
        };
    }

    // ---- Type scale — the M3 type scale (seed-independent) ---------------------------------------
    public TypeStyle Type(TypeRole role) => role switch
    {
        TypeRole.Display => new TypeStyle(45, 52, FontWeight.Regular, 0f, TypeScaling.Platform),   // display-medium
        TypeRole.Heading => new TypeStyle(28, 36, FontWeight.Regular, 0f, TypeScaling.Platform),  // headline-medium
        TypeRole.Title => new TypeStyle(22, 28, FontWeight.Regular, 0f, TypeScaling.Platform),     // title-large
        TypeRole.BodyL => new TypeStyle(16, 24, FontWeight.Regular, 0.5f, TypeScaling.Platform),   // body-large
        TypeRole.BodyM => new TypeStyle(14, 20, FontWeight.Regular, 0.25f, TypeScaling.Platform),  // body-medium
        TypeRole.Label => new TypeStyle(14, 20, FontWeight.Medium, 0.1f, TypeScaling.Platform),    // label-large
        TypeRole.Caption => new TypeStyle(12, 16, FontWeight.Regular, 0.4f, TypeScaling.Platform), // body-small
        TypeRole.TitleSmall => new TypeStyle(14, 20, FontWeight.Medium, 0.1f, TypeScaling.Platform),  // title-small
        TypeRole.LabelSmall => new TypeStyle(11, 16, FontWeight.Medium, 0.5f, TypeScaling.Platform),  // label-small
        TypeRole.Overline => new TypeStyle(10, 14, FontWeight.Medium, 1.5f, TypeScaling.Platform),    // M2 overline
        _ => new TypeStyle(14, 20, FontWeight.Regular, 0.25f, TypeScaling.Platform),
    };

    // ---- Shape — the M3 shape scale (seed-independent) -------------------------------------------
    public float Shape(ShapeScale scale) => scale switch
    {
        ShapeScale.None => 0,
        ShapeScale.ExtraSmall => 4,
        ShapeScale.Small => 8,
        ShapeScale.Medium => 12,
        ShapeScale.Large => 16,
        ShapeScale.ExtraLarge => 28,
        _ => 999,
    };

    // ---- Spacing — Material 3's layout grid is 4dp as well --------------------------------------
    public SpaceScale Spacing => SpaceScale.Default;

    // ---- Slots (docs/ELEMENT-TREE-PLAN.md §3.10) — M3's component specifications -----------------
    // Material 3 states its sizes per component rather than as one ladder of controls, so the shared
    // `Controls` slot stays the design system's and each family's slot carries its component's: the
    // common button here (m3.material.io, Buttons, Specs), the form controls with their own slots.

    /// <summary>
    /// M3's common button (Buttons, Specs): a fully rounded container, its label in Label large (14, weight 500,
    /// tracking 0.1), 24dp of padding and an 8dp gap at the medium size it specifies, a 58dp floor
    /// (<c>ButtonDefaults.MinWidth</c>) and its five kinds as recipes (<see cref="MaterialButtons"/>, from Compose's token
    /// files): filled for <see cref="Variant.Primary"/>, filled tonal for <see cref="Variant.Secondary"/>, outlined for
    /// <see cref="Variant.Outline"/> and text, with its 12dp padding, for <see cref="Variant.Ghost"/> and
    /// <see cref="Variant.Link"/>; the elevated one is <see cref="MaterialButtons.Elevated"/>, a style a button is handed.
    /// M3's icon is 18dp, which the icon ladder does not hold (§07: 16, 20, 24, 32, the sizes an icon is drawn crisp at),
    /// so it takes the next rung, 20.
    /// </summary>
    public ButtonTheme? Button { get; } = new()
    {
        // What leads the label states what differs from it: the disabled ink (#2602).
        Icon = new VariantStyles { All = MaterialButtons.Icon },
        Controls = new ControlsTheme
        {
            PaddingX = new DensityLadder { Comfortable = new SizeLadder { Medium = 24 } },
            LabelSize = new DensityLadder { Comfortable = new SizeLadder { Medium = 14 } },
            Gap = new SizeLadder { Medium = 8 },
            Icon = new SizeLadder { Medium = IconSize.Dense },
            Radius = new SizeLadder { Small = 999, Medium = 999, Large = 999, XLarge = 999 },
        },
        MinWidth = 58,
        Container = new VariantStyles
        {
            All = new PartStyle
            {
                Role = TypeRole.Label,
                Type = TypeStyle.OfSize(14, FontWeight.Medium, 0.1f, TypeScaling.Platform),
                Transition = MaterialButtons.Morph,
                Pressed = new PartDiff { Shape = MaterialButtons.PressedShape },
            },
            Primary = MaterialButtons.Filled,
            Secondary = MaterialButtons.FilledTonal,
            Outline = MaterialButtons.Outlined,
            Ghost = MaterialButtons.Text,
            Link = MaterialButtons.Text,
            // Material names no destructive, success, warning or info button: the filled recipe in each group's colours is
            // the package's choice, which it states once because it names a role and no colour.
            Destructive = MaterialButtons.Filled,
            Tertiary = MaterialButtons.Filled,
            Success = MaterialButtons.Filled,
            Warning = MaterialButtons.Filled,
            Info = MaterialButtons.Filled,
        },
    };

    /// <summary>
    /// M3's icon button: a fully rounded 40dp container holding a 24dp icon (Icon buttons, Specs), 20dp
    /// at the extra-small 32dp container, and a 1dp outline.
    /// </summary>
    public IconButtonTheme? IconButton { get; } = new()
    {
        IconSize = new SizeLadder { Small = 20, Medium = 24, Large = 24, XLarge = 24 },
        Radius = 999,
        OutlineWidth = 1,
    };

    /// <summary>
    /// M3's text field (Text fields, Specs): a 56dp container with an extra-small (4dp) corner, a 1dp
    /// outline that grows to 2dp while focused, 16dp of padding and of gap to a 24dp icon, and the
    /// supporting text 4dp below. The search field is M3's search bar, 56dp and fully rounded, and a
    /// picker's field is the text field its menu anchors to, whose items are 48dp (Menus, Specs). M3
    /// gives a field one height, so every rung of the ladder is 56, at either density.
    /// </summary>
    public InputTheme? Input { get; } = new()
    {
        Controls = new ControlsTheme
        {
            Height = OneSize(56),
        },
        PaddingX = 16,
        PickerPaddingX = 16,
        Gap = 16,
        PickerGap = 16,
        BorderWidth = 1,
        FocusBorderWidth = 2,
        Radius = 4,
        SearchRadius = 999,
        IconSize = 24,
        CaptionGap = 4,
        PanelRowHeight = 48,
    };

    /// <summary>
    /// M3's selection controls (Checkbox, Radio button, Switch and Slider, Specs): an 18dp checkbox with
    /// a 2dp border and a 2dp corner, a 20dp radio around a 10dp dot, each in a 48dp row; a 52 by 32
    /// switch whose 24dp handle sits 4dp inside the track; and a slider's 4dp track under a 20dp handle
    /// at elevation 1, with no ring. Material 3 does not shrink them for a dense layout, so the compact
    /// side is the same.
    /// </summary>
    public SelectionControlsTheme? SelectionControls { get; } = new()
    {
        Box = new DensityPair { Comfortable = 18, Compact = 18 },
        RadioSize = new DensityPair { Comfortable = 20, Compact = 20 },
        BorderWidth = 2,
        CheckboxRadius = 2,
        RadioDot = new DensityPair { Comfortable = 10, Compact = 10 },
        RadioRowHeight = 48,
        SwitchWidth = new DensityPair { Comfortable = 52, Compact = 52 },
        SwitchHeight = new DensityPair { Comfortable = 32, Compact = 32 },
        SwitchThumb = new DensityPair { Comfortable = 24, Compact = 24 },
        SwitchInset = 4,
        SliderTrackHeight = 4,
        SliderThumbSize = 20,
        SliderThumbBorder = 0,
        SliderThumbElevation = 1,
    };

    /// <summary>
    /// M3's segmented button (Segmented buttons, Specs): 40dp tall, fully rounded, its label in Label
    /// large (14), 12dp of padding, flat, with no lip around the selected segment and a 1dp outline
    /// around the track; its 18dp icons take the §07 whitelist's next step, 20. M3 gives the control one
    /// size, so every rung of the ladder is that size, at either density.
    /// </summary>
    public SegmentedTheme? Segmented { get; } = new()
    {
        Controls = new ControlsTheme
        {
            Height = OneSize(40),
            PaddingX = OneSize(12),
            LabelSize = OneSize(14),
            Radius = new SizeLadder { Small = 999, Medium = 999, Large = 999, XLarge = 999 },
        },
        Inset = 0,
        ThumbElevation = 0,
        TrackBorderWidth = 1,
        IconSize = IconSize.Dense,
    };

    /// <summary>
    /// M3's chip (Chips, Specs): 32dp tall with a small (8dp) corner, 16dp of padding and 8dp between
    /// its icons and its label in Label large; an unselected filter chip has a 1dp outline, and a
    /// selected one is filled rather than outlined.
    /// M3 draws the icons at 18dp, which is not on the §07 whitelist an icon is held to, so they take
    /// its next step, 20. M3 gives a chip one height, at either density.
    /// </summary>
    public ChipTheme? Chip { get; } = new()
    {
        Controls = new ControlsTheme
        {
            Height = OneSize(32),
        },
        PaddingX = 16,
        Gap = 8,
        LabelSize = 14,
        LabelLineHeight = 20,
        LabelWeight = FontWeight.Medium,
        LabelTracking = 0.1f,
        Radius = 8,
        SelectedBorderWidth = 0,
        OutlineWidth = 1,
        IconSize = IconSize.Dense,
        RemoveIconSize = IconSize.Dense,
    };

    // Navigation and collections (E6d). Material 3 specifies tabs, the navigation bar and rail, the
    // top app bar, lists, badges and the date picker, and those slots carry its numbers. It specifies no
    // breadcrumb, pagination, page indicator, accordion, swipe action, data table, avatar, empty state
    // or rendered document, so those members, and the Table and Markdown slots, stay the components'
    // own. A colour is left to the roles the theme already maps.

    /// <summary>
    /// M3's navigation (Tabs, Navigation bar, Navigation rail and Top app bar, Specs): a 48dp tab strip
    /// under a 3dp indicator with 3dp corners, its label in Title small (14 over 20, weight 500); an 80dp
    /// bar of 64 by 32 indicators around 24dp icons, 4dp above a Label medium label (12 over 16, tracking
    /// 0.5); an 80dp rail of 56 by 32 indicators around 24dp icons, with no edge; and a 64dp small top
    /// app bar titled in Title large (22 over 28, weight 400).
    /// </summary>
    public NavigationTheme? Navigation { get; } = new()
    {
        TabHeight = 48,
        TabLabelSize = 14,
        TabLabelLineHeight = 20,
        TabLabelWeight = FontWeight.Medium,
        TabSelectedLabelWeight = FontWeight.Medium,
        TabLabelTracking = 0.1f,
        IndicatorThickness = 3,
        IndicatorRadius = 3,
        PillLabelGap = 4,
        BarHeight = 80,
        BarIconSize = IconSize.Md,
        BarPillWidth = 64,
        BarPillHeight = 32,
        BarLabelSize = 12,
        BarLabelLineHeight = 16,
        BarLabelWeight = FontWeight.Medium,
        BarLabelTracking = 0.5f,
        RailWidth = 80,
        RailIconSize = IconSize.Md,
        RailPillWidth = 56,
        RailPillHeight = 32,
        RailSelectedLabelSize = 12,
        RailSelectedLabelLineHeight = 16,
        RailBorderWidth = 0,
        AppBarHeight = 64,
        TitleSize = 22,
        TitleLineHeight = 28,
        TitleWeight = FontWeight.Regular,
    };

    /// <summary>
    /// M3's list (Lists, Specs): 56, 72 and 88dp items, 16dp between the leading element and the text,
    /// and the headline in Body large (16 over 24, weight 400).
    /// </summary>
    public ListTheme? List { get; } = new()
    {
        ItemHeight = 56,
        TwoLineItemHeight = 72,
        ThreeLineItemHeight = 88,
        ItemGap = 16,
        TitleSize = 16,
        TitleLineHeight = 24,
        TitleWeight = FontWeight.Regular,
    };

    /// <summary>
    /// M3's badge (Badges, Specs): a 6dp small badge, and a large badge 16dp tall, padded 4, its count in
    /// Label small (11 over 16, weight 500).
    /// </summary>
    public BadgeTheme? Badge { get; } = new()
    {
        DotSize = 6,
        CountHeight = 16,
        CountPaddingX = 4,
        CountLabelSize = 11,
        CountLabelLineHeight = 16,
        CountLabelWeight = FontWeight.Medium,
    };

    /// <summary>
    /// M3's docked date picker (Date pickers, Specs): 40dp days, today outlined at 1dp, and the container
    /// at the large corner (16) and elevation 3, with no outline.
    /// </summary>
    public CalendarTheme? Calendar { get; } = new()
    {
        CellSize = 40,
        TodayRingWidth = 1,
        PanelRadius = 16,
        PanelBorderWidth = 0,
        PanelElevation = 3,
    };

    /// <summary>A ladder whose every rung, at either density, is <paramref name="value"/>: Material 3
    /// specifies one size for a field, a segmented button and a chip, and does not shrink it for a
    /// dense layout.</summary>
    private static DensityLadder OneSize(float value)
    {
        var rungs = new SizeLadder { Small = value, Medium = value, Large = value, XLarge = value };
        return new DensityLadder { Comfortable = rungs, Compact = rungs };
    }

    // The slots below hold only what M3 specifies for the component; a member it says nothing about
    // stays null, so the component keeps its own value (a toast's status dot, a skeleton, the cookie
    // consent). A colour M3 names by one of the theme's roles stays null too, as in PhotonTheme: the
    // component reads the role (inverse-on-surface is TextInverse), so a theme that changes the role
    // reaches it. The ones that carry a colour of their own read this theme's scheme, so they are
    // built per instance.

    /// <summary>
    /// M3's dialog (Dialogs, Specs): extra-large corners, elevation level 3, 24dp of padding, 16dp from
    /// the headline to the supporting text, 24dp to the actions and 8dp between them, at most 560dp
    /// wide. Its bottom sheet: extra-large top corners, level 1, a 32 by 4dp drag handle in
    /// on-surface-variant at 40%. Its modal navigation drawer: level 1, 12dp of padding.
    /// </summary>
    public ModalTheme? Modal => field ??= new()
    {
        DialogMaxWidth = 560,
        DialogShape = ShapeScale.ExtraLarge,
        DialogElevation = 3,
        DialogPadding = EdgeInsets.All(24),
        DialogGap = 24,
        DialogTextGap = 16,
        DialogActionGap = 8,
        BottomSheetShape = ShapeScale.ExtraLarge,
        BottomSheetElevation = 1,
        HandleWidth = 32,
        HandleHeight = 4,
        HandleColor = _colors.Roles.OnSurfaceVariant.WithOpacity(0.4f),
        DrawerElevation = 1,
        DrawerPadding = EdgeInsets.All(12),
    };

    /// <summary>
    /// M3's menu (Menus, Specs): extra-small corners, no outline, elevation level 2, at least 112dp wide,
    /// 8dp above and below its items, 12dp at an item's sides and between its icon and its words. Its
    /// plain tooltip: extra-small corners, 8 by 4dp of padding, inverse-on-surface on inverse-surface.
    /// </summary>
    public MenuTheme? Menu => field ??= new()
    {
        PanelShape = ShapeScale.ExtraSmall,
        PanelBorderWidth = 0,
        PanelElevation = 2,
        MenuMinWidth = 112,
        MenuPadding = EdgeInsets.Symmetric(0, 8),
        ItemPadding = EdgeInsets.Symmetric(12, 0),
        ItemGap = 12,
        TooltipShape = ShapeScale.ExtraSmall,
        TooltipPadding = EdgeInsets.Symmetric(8, 4),
        TooltipFill = _colors.Roles.InverseSurface,
    };

    /// <summary>
    /// M3's snackbar (Snackbar, Specs): inverse-on-surface on inverse-surface, extra-small corners,
    /// elevation level 3, 16dp at the sides and 14dp above and below. Its banner's words: title small
    /// over body medium (14 over 20, medium then regular), 16dp after the leading icon.
    /// </summary>
    public NoticeTheme? Notice => field ??= new()
    {
        ToastFill = _colors.Roles.InverseSurface,
        ToastShape = ShapeScale.ExtraSmall,
        ToastElevation = 3,
        ToastPadding = EdgeInsets.Symmetric(16, 14),
        BannerIconGap = 16,
        BannerTextSize = 14,
        BannerLineHeight = 20,
        BannerTitleWeight = FontWeight.Medium,
        BannerBodyWeight = FontWeight.Regular,
    };

    /// <summary>
    /// M3's linear progress indicator (Progress indicators, Specs): a 4dp track, 8dp when it is the
    /// thick one, fully rounded, on secondary-container.
    /// </summary>
    public ProgressTheme? Progress => field ??= new()
    {
        BarHeight = 4,
        ProminentBarHeight = 8,
        BarShape = ShapeScale.Full,
        TrackColor = _colors.Roles.SecondaryContainer,
    };

    /// <summary>
    /// M3's cards (Cards, Specs): medium corners, a 1dp outline-variant border on the outlined one,
    /// elevation level 1 and no border on the elevated one in either mode, surface-container-highest
    /// under the filled one.
    /// </summary>
    public CardTheme? Card => field ??= new()
    {
        Shape = ShapeScale.Medium,
        BorderWidth = 1,
        Elevation = 1,
        FilledColor = _colors.Roles.SurfaceContainerHighest,
        ElevatedBorderColor = new ColorToken(Color.Transparent),
    };

    // ---- Elevation — the M3 levels (seed-independent) --------------------------------------------
    // Material Web's elevation, the values Google publishes for a target with no light of its own
    // (material-web, elevation/internal/_elevation.scss, read 2026-12-24): a KEY shadow at 0.3, its
    // ::before, and an AMBIENT one at 0.15 that also spreads, its ::after, painted after and so on top:
    //
    //   level   key (0.3)        ambient (0.15)
    //     1     0px 1px 2px 0px  0px 1px 3px 1px
    //     2     0px 1px 2px 0px  0px 2px 6px 2px
    //     3     0px 1px 3px 0px  0px 4px 8px 3px
    //     4     0px 2px 3px 0px  0px 6px 10px 4px
    //     5     0px 4px 4px 0px  0px 8px 12px 6px
    //
    // Both in the shadow role (md.sys.color.shadow), which is black in the light scheme and in the dark one.
    private static readonly ColorToken Ambient = Shadow(0.15f);
    private static readonly ColorToken Key = Shadow(0.3f);

    private static readonly IReadOnlyList<ShadowSpec>[] Elevations =
    [
        [],
        [new ShadowSpec(0, 1, 3, 1, Ambient), new ShadowSpec(0, 1, 2, 0, Key)],
        [new ShadowSpec(0, 2, 6, 2, Ambient), new ShadowSpec(0, 1, 2, 0, Key)],
        [new ShadowSpec(0, 4, 8, 3, Ambient), new ShadowSpec(0, 1, 3, 0, Key)],
        [new ShadowSpec(0, 6, 10, 4, Ambient), new ShadowSpec(0, 2, 3, 0, Key)],
        [new ShadowSpec(0, 8, 12, 6, Ambient), new ShadowSpec(0, 4, 4, 0, Key)],
    ];

    public IReadOnlyList<ShadowSpec> Elevation(int level) => Elevations[Math.Clamp(level, 0, Elevations.Length - 1)];

    private static ColorToken Shadow(float alpha)
    {
        var black = Color.FromRgba(0, 0, 0, (byte)MathF.Round(alpha * 255));
        return new ColorToken(black, black);
    }
}
