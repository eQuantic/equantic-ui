
namespace eQuantic.UI.Primitives;

/// <summary>
/// The default Photon theme — every value transcribed from the design system
/// (docs/design/Photon DS - Foundations.dc.html §01–§06, and docs/design/tokens.json,
/// which HandoffTokenPinTests compares against every value below; WCAG ratios verified by
/// <c>DesignTokenTests</c>). Brand anchors: eQuantic blue #0050A0 (Primary), eQuantic green #80B85C
/// (Success, darkened to clear AA in light mode).
/// <para>
/// A token's fourth and fifth arguments are its legs at <see cref="ContrastLevel.More"/>, from
/// tokens.json's <c>color.more</c>: one APCA level up, never below the WCAG 2 targets, each keeping its
/// OKLCH hue. A token without them paints its Standard pair at More.
/// </para>
/// </summary>
public sealed class PhotonTheme : IAppTheme
{
    public static readonly PhotonTheme Instance = new();

    // ---- Surfaces & structure (§01) -------------------------------------------------------------
    public ColorToken Background { get; } = Token(0xF5F6F8, 0x0C0F13);
    public ColorToken Surface { get; } = Token(0xFFFFFF, 0x14181E);
    public ColorToken SurfaceSubtle { get; } = Token(0xEFF1F4, 0x1C232B);
    public ColorToken SurfaceHighlight { get; } = new(Rgba(0xFFFFFF, 140), Rgba(0xFFFFFF, 18)); // 55% / 7%
    public ColorToken Border { get; } = Token(0xE2E5EA, 0x2A323D, 0x8C8F94, 0x5C6571);
    public ColorToken BorderStrong { get; } = Token(0xC9CED6, 0x4C5664, 0x6D7178, 0x768190);

    // ---- Text tiers (§01) ------------------------------------------------------------------------
    public ColorToken TextPrimary { get; } = Token(0x171B21, 0xF2F4F7);
    public ColorToken TextSecondary { get; } = Token(0x4B5563, 0xC7D1DC, 0x2B3441, 0xDEE9F4);
    public ColorToken TextMuted { get; } = Token(0x5F6B7A, 0xACB7C5, 0x475261, 0xC5D1DF);
    public ColorToken TextInverse { get; } = Token(0xFFFFFF, 0x171B21);

    // ---- Interaction chrome (§01) ----------------------------------------------------------------
    public ColorToken FocusRing { get; } = Token(0x0050A0, 0x81BAF3);
    public ColorToken LinkColor { get; } = Token(0x0050A0, 0x81BAF3);
    public ColorToken Scrim { get; } = new(Rgba(0x0B0E12, 102), Rgba(0x000000, 143)); // 40% / 56%

    public float DisabledOpacity => 0.38f;

    // ---- Variants (§01 interactive table) --------------------------------------------------------
    private static readonly VariantColors PrimaryColors = new(
        Base: Token(0x0050A0, 0x76BAFF, 0x0050A0, 0xAED5FE),
        OnBase: Token(0xFFFFFF, 0x06263F),
        Pressed: Token(0x00427F, 0x9BCDFF, 0x00427F, 0xD0E7FE),
        Subtle: Token(0xE8F1FA, 0x0F2740),
        OnSubtle: Token(0x003E7E, 0xA8CDF2, 0x003E7E, 0xB0D5FA));

    private static readonly VariantColors SecondaryColors = new(
        Base: Token(0xE9EDF2, 0x242C36),
        OnBase: Token(0x3A4350, 0xD7DDE5),
        Pressed: Token(0xDCE2EA, 0x2E3844),
        Subtle: Token(0xE9EDF2, 0x242C36),      // = Base (already subtle)
        OnSubtle: Token(0x3A4350, 0xD7DDE5));   // = OnBase

    private static readonly VariantColors DestructiveColors = new(
        Base: Token(0xB42318, 0xFF958C, 0xAE1C12, 0xFEC0B9),
        OnBase: Token(0xFFFFFF, 0x3B0704),
        Pressed: Token(0x8F1D1D, 0xFEC0BB, 0x891618, 0xFEE7E5),
        Subtle: Token(0xFCEBEA, 0x3A1210),
        OnSubtle: Token(0x8F1D1D, 0xF4A9A4, 0x8F1D1D, 0xFEC0BC));

    private static readonly VariantColors SuccessColors = new(
        Base: Token(0x3B7A22, 0x89C562, 0x276605, 0xA3E17D),
        OnBase: Token(0xFFFFFF, 0x12290A),
        Pressed: Token(0x2C5E17, 0x9FD279, 0x1B4B02, 0xBAEE94),
        Subtle: Token(0xEDF6E6, 0x16290C),
        OnSubtle: Token(0x2C5E17, 0xB5DB97, 0x2B5D16, 0xB6DC98));

    private static readonly VariantColors WarningColors = new(
        Base: Token(0x8A5A00, 0xE8B04B, 0x7B5004, 0xFEC561),
        OnBase: Token(0xFFFFFF, 0x2E1B02),
        Pressed: Token(0x6E4700, 0xF0C06B, 0x5F3E03, 0xFFD794),
        Subtle: Token(0xFBF3DF, 0x2E2008),
        OnSubtle: Token(0x7A5200, 0xEECF8F, 0x714B01, 0xEECF8F));

    private static readonly VariantColors InfoColors = new(
        Base: Token(0x0C6C86, 0x4DC4DF, 0x01617A, 0x6DE1FC),
        OnBase: Token(0xFFFFFF, 0x062B33),
        Pressed: Token(0x0A5468, 0x6FD1E7, 0x024A5C, 0x9BECFF),
        Subtle: Token(0xE4F3F8, 0x0A2A32),
        OnSubtle: Token(0x0A5468, 0x9FDCEB));

    // Tertiary — Photon has no distinct tertiary palette; it reuses Info (the contrasting accent).
    private static readonly VariantColors TertiaryColors = InfoColors;

    public VariantColors Colors(Variant variant)
    {
        var transparent = new ColorToken(Color.Transparent);
        return variant switch
        {
            Variant.Primary => PrimaryColors,
            Variant.Secondary => SecondaryColors,
            Variant.Destructive => DestructiveColors,
            Variant.Success => SuccessColors,
            Variant.Warning => WarningColors,
            Variant.Info => InfoColors,
            Variant.Tertiary => TertiaryColors,
            // Derived (§01): transparent fill + Text tokens; pressed fill = SurfaceSubtle.
            Variant.Outline or Variant.Ghost => new VariantColors(
                Base: transparent,
                OnBase: TextPrimary,
                Pressed: SurfaceSubtle,
                Subtle: transparent,
                OnSubtle: TextPrimary),
            // Link is the audited exception the handoff's own colour rules name: "Base colors are
            // fills for onBase text; never use Base as text on Surface (Link is the audited
            // exception)". So its INK lives in Base and its pressed ink in Pressed — the contrast
            // figures beside them in the token file are measured against the background, as text.
            //
            // Nothing fills a Link (Button.cs excludes it from the fill and from the pressed fill),
            // so the slots carry the ink without painting a blue rectangle. Base used to be
            // transparent with the ink only in OnBase, which read as defensive and cost the pressed
            // ink entirely: #00427F simply did not exist in the theme, and the pressed text swap
            // had nothing to swap TO.
            Variant.Link => new VariantColors(
                Base: LinkColor,
                OnBase: LinkColor,
                Pressed: Token(0x00427F, 0xA8CDF2),
                Subtle: transparent,
                OnSubtle: LinkColor),
            _ => PrimaryColors,
        };
    }

    // ---- Code ------------------------------------------------------------------------------------
    // A function and a parameter in hues of their own. The palette gives a function the tertiary accent, which is Info
    // here and so a type's colour, and what tells the three apart (#1123) would show nothing.
    private static readonly ColorToken FunctionInk = Token(0x6B3FA0, 0xC4A7F5, 0x55288A, 0xD9C4FB);
    private static readonly ColorToken ParameterInk = Token(0x94306B, 0xF0A6CB, 0x7A1F54, 0xF7C3DD);

    /// <inheritdoc/>
    public ColorToken Code(CodeTokenKind kind) => kind switch
    {
        CodeTokenKind.Function => FunctionInk,
        CodeTokenKind.Parameter => ParameterInk,
        _ => CodeInk.Of(this, kind),
    };

    // ---- Type scale (§02) ------------------------------------------------------------------------
    public TypeStyle Type(TypeRole role) => role switch
    {
        TypeRole.Display => new TypeStyle(34, 40, FontWeight.ExtraBold, -0.4f, TypeScaling.Linear(0.3f, 1.15f)),
        TypeRole.Heading => new TypeStyle(28, 34, FontWeight.Bold, -0.3f, TypeScaling.Linear(0.5f, 1.4f)),
        TypeRole.Title => new TypeStyle(20, 26, FontWeight.SemiBold, -0.2f, TypeScaling.Linear(0.8f, 1.6f)),
        TypeRole.BodyL => new TypeStyle(17, 24, FontWeight.Regular, 0f, TypeScaling.Linear(1f, 2f)),
        TypeRole.BodyM => new TypeStyle(15, 20, FontWeight.Regular, 0f, TypeScaling.Linear(1f, 2f)),
        TypeRole.Label => new TypeStyle(13, 16, FontWeight.SemiBold, 0.1f, TypeScaling.Linear(1f, 2f)),
        TypeRole.Caption => new TypeStyle(12, 16, FontWeight.Medium, 0.2f, TypeScaling.Linear(1f, 2f)),
        TypeRole.TitleSmall => new TypeStyle(15, 20, FontWeight.Bold, -0.1f, TypeScaling.Linear(0.8f, 1.6f)),
        TypeRole.LabelSmall => new TypeStyle(11, 15, FontWeight.Medium, 0.1f, TypeScaling.Linear(1f, 2f)),
        TypeRole.Overline => new TypeStyle(10, 14, FontWeight.ExtraBold, 1f, TypeScaling.Linear(0.6f, 1.4f)),
        _ => new TypeStyle(15, 20, FontWeight.Regular, 0f, TypeScaling.Linear(1f, 2f)),
    };

    // ---- Elevation (§05) -------------------------------------------------------------------------
    // Light: #0F1720 at the listed alpha; dark: pure black, alphas from the spec's concrete values
    // (shadows must fight darker canvases). This language casts exactly one shadow a level, so each is a list of one.
    private static readonly IReadOnlyList<ShadowSpec>[] Elevations =
    [
        [],
        [new ShadowSpec(0, 1, 3, 0, Shadow(0.10f, 0.45f))],
        [new ShadowSpec(0, 2, 8, 0, Shadow(0.12f, 0.48f))],
        [new ShadowSpec(0, 6, 16, -2, Shadow(0.16f, 0.52f))],
        [new ShadowSpec(0, 12, 28, -4, Shadow(0.20f, 0.56f))],
        [new ShadowSpec(0, 20, 44, -6, Shadow(0.26f, 0.62f))],
    ];

    public IReadOnlyList<ShadowSpec> Elevation(int level) => Elevations[Math.Clamp(level, 0, Elevations.Length - 1)];

    // ---- Shape (§04) — Photon's radius ladder, now theme-sourced -------------------------------
    public float Shape(ShapeScale scale) => scale switch
    {
        ShapeScale.None => 0,
        ShapeScale.ExtraSmall => Radius.Xs,
        ShapeScale.Small => Radius.Sm,
        ShapeScale.Medium => Radius.Md,
        ShapeScale.Large => Radius.Lg,
        ShapeScale.ExtraLarge => Radius.Xl,
        _ => Radius.Full,
    };

    // ---- Spacing (§03) — the 4dp grid, stated by the theme ---------------------------------------
    public SpaceScale Spacing => SpaceScale.Default;

    // ---- Motion (§06) — the design system's own roles --------------------------------------------
    public MotionRoles MotionRoles => MotionRoles.Default;

    private static ColorToken Shadow(float lightAlpha, float darkAlpha) => new(
        Rgba(0x0F1720, (byte)MathF.Round(lightAlpha * 255)),
        Rgba(0x000000, (byte)MathF.Round(darkAlpha * 255)));

    // ---- Slots (docs/ELEMENT-TREE-PLAN.md §3.10) ------------------------------------------------------
    // Today's constants, now the design system's rather than each component's. The ladder is Sizing's
    // own, read rung by rung, so the slot and the fallback cannot disagree under this theme.

    /// <summary>The control ladder (spec §09): <see cref="Sizing"/>, every rung of it, and what every sized control of this
    /// theme looks like at each size: the icon, the corners as steps of this theme's shape scale, and the label as its
    /// <see cref="TypeRole.Label"/> at the rung's size, which a segment and a stepper draw, with the sizes a pointer changes
    /// in the compact table. A button states its own, in <see cref="ButtonTheme.Default"/>.</summary>
    public ControlsTheme? Controls => field ??= new ControlsTheme
    {
        Height = ByDensity(Sizing.Height),
        PaddingX = SpacesByDensity(Sizing.PaddingX),
        Gap = SpacesBySize(Sizing.Gap),
        Container = SizeStyles.Each(size => new PartStyle
        {
            Type = Type(TypeRole.Label).WithSize(Sizing.LabelSize(size, Density.Comfortable)),
            IconSize = Sizing.Icon(size),
            Shape = SizeStyles.CornerStep(size),
        }),
        CompactContainer = SizeStyles.Each(size => new PartStyle
        {
            Type = Type(TypeRole.Label).WithSize(Sizing.LabelSize(size, Density.Compact)),
        }),
    };

    /// <summary>The Button (spec A12): the SDK's own ten kinds, as recipes in roles of this theme (the 64dp floor, the
    /// semi-bold label at 0.1 tracking, the 1dp outline in <see cref="BorderStrong"/>, the link padded by 6, the quiet
    /// kinds hovering on <see cref="SurfaceSubtle"/>). A recipe names a role and no colour, so a theme built from this one
    /// that changes the role recolours the button.</summary>
    public ButtonTheme? Button => ButtonTheme.Default;

    // The form controls' slots (E6b): what each control drew, now the design system's. Their own
    // ladders stay null, so the theme's Controls above reaches them. A colour a control takes from one
    // of the theme's roles stays null too: the control reads the role itself, so a theme that changes
    // the role (a decorator, or a spread of this theme in the browser) recolours the control, which a
    // copy of the role taken here would not. Cached on first read.

    /// <summary>The IconButton (spec A13): the four sizes of <see cref="IconSize"/>, a circle, a 1dp outline, and the tonal
    /// press at 24%.</summary>
    public IconButtonTheme? IconButton => field ??= new IconButtonTheme
    {
        IconSize = new SizeLadder { Small = IconSize.Sm, Medium = IconSize.Dense, Large = IconSize.Md, XLarge = IconSize.Md, XSmall = IconSize.Sm },
        Radius = Radius.Full,
        OutlineWidth = 1,
        TonalPressOpacity = 0.24f,
    };

    /// <summary>The fields (spec B9, B10): 14 and 10 for a text field's padding and gap, 12 and 8 for
    /// a picker's, a 1dp border that grows to 2 while focused, the medium corner, the search pill, and
    /// the label 6 above and the helper 5 below.</summary>
    public InputTheme? Input => field ??= new InputTheme
    {
        PaddingX = 14,
        PickerPaddingX = Space.S3,
        Gap = 10,
        PickerGap = Space.S2,
        BorderWidth = 1,
        FocusBorderWidth = 2,
        Radius = Radius.Md,
        SearchRadius = Radius.Full,
        IconSize = IconSize.Dense,
        LabelGap = 6,
        CaptionGap = 5,
        LabelRole = TypeRole.Label,
        CaptionRole = TypeRole.Caption,
        PanelElevation = 2,
    };

    /// <summary>The selection controls (spec B11-B13, C7): Sizing's selection ladder, a 2dp border, the
    /// extra-small corner, a 44dp radio row, and the slider's 4dp track under a 24dp thumb.</summary>
    public SelectionControlsTheme? SelectionControls => field ??= new SelectionControlsTheme
    {
        Box = ByDensityAlone(Sizing.SelectionBox),
        BorderWidth = 2,
        CheckboxRadius = Radius.Xs,
        RadioDot = ByDensityAlone(Sizing.RadioDot),
        RadioRowHeight = 44,
        LabelGap = Space.S3,
        SwitchWidth = ByDensityAlone(Sizing.SwitchWidth),
        SwitchHeight = ByDensityAlone(Sizing.SwitchHeight),
        SwitchThumb = ByDensityAlone(Sizing.SwitchThumb),
        SwitchInset = Sizing.SwitchInset,
        SwitchThumbElevation = 1,
        SliderTrackHeight = 4,
        SliderThumbSize = 24,
        SliderThumbBorder = 1,
        SliderThumbElevation = 2,
        SliderMinWidth = 120,
    };

    /// <summary>The segmented controls: a 3dp lip, the selected segment raised on the surface, and
    /// the stepper's 1dp border around 20dp glyphs.</summary>
    public SegmentedTheme? Segmented => field ??= new SegmentedTheme
    {
        Inset = 3,
        ThumbElevation = 1,
        BorderWidth = 1,
        IconSize = IconSize.Dense,
    };

    /// <summary>The Chip: a pill padded 12, its label at 13 over 16 semi-bold, and a filter chip's
    /// 1dp border, the selected one's and the outline of the unselected one.</summary>
    public ChipTheme? Chip => field ??= new ChipTheme
    {
        PaddingX = Space.S3,
        Gap = 6,
        LabelSize = 13,
        LabelLineHeight = 16,
        LabelWeight = FontWeight.SemiBold,
        LabelTracking = 0,
        Radius = Radius.Full,
        SelectedBorderWidth = 1,
        OutlineWidth = 1,
        PressOpacity = 0.24f,
        IconSize = IconSize.Sm,
        RemoveIconSize = IconSize.Dense,
    };

    // The surfaces' slots (E6c) follow the same rule: what each surface drew, a colour it takes from
    // one of the theme's roles left null, so a tooltip, a toast, a track, a skeleton or a filled card
    // reads the role and a theme that changes it reaches them.

    /// <summary>The surfaces (spec C2): a dialog of at most 480 at extra-large corners and elevation 5,
    /// a sheet rising at elevation 4 with a 32 by 4 handle, a drawer at elevation 3.</summary>
    public ModalTheme? Modal => field ??= new()
    {
        DialogMaxWidth = 480,
        DialogShape = ShapeScale.ExtraLarge,
        DialogElevation = 5,
        DialogPadding = EdgeInsets.All(Space.S5),
        DialogGap = 20,
        DialogTextGap = 8,
        DialogActionGap = 8,
        DialogGutter = Space.S6,
        BottomSheetShape = ShapeScale.ExtraLarge,
        BottomSheetElevation = 4,
        BottomSheetPadding = new EdgeInsets(Space.S5, Space.S3, Space.S5, Space.S6),
        BottomSheetGap = Space.S3,
        HandleWidth = 32,
        HandleHeight = 4,
        DrawerElevation = 3,
        DrawerPadding = EdgeInsets.All(Space.S4),
    };

    /// <summary>What opens beside an anchor: a bordered panel at medium corners and elevation 2, a menu
    /// at least 180 wide, a tooltip in the inverse colours.</summary>
    public MenuTheme? Menu => field ??= new()
    {
        PanelShape = ShapeScale.Medium,
        PanelBorderWidth = 1,
        PanelElevation = 2,
        PopoverPadding = EdgeInsets.All(Space.S3),
        MenuMinWidth = 180,
        MenuPadding = EdgeInsets.Symmetric(0, Space.S1),
        ItemPadding = EdgeInsets.Symmetric(Space.S3, 0),
        ItemGap = Space.S2,
        TooltipShape = ShapeScale.Small,
        TooltipPadding = EdgeInsets.Symmetric(Space.S2, Space.S1),
    };

    /// <summary>The notices: a pill of a toast in the inverse colours, a banner in 13 over 18 (spec
    /// B18), a cookie consent at large corners.</summary>
    public NoticeTheme? Notice => field ??= new()
    {
        ToastShape = ShapeScale.Full,
        ToastElevation = 3,
        ToastPadding = EdgeInsets.Symmetric(Space.S4, Space.S3),
        ToastMaxWidth = 480,
        ToastDot = 8,
        ToastGap = Space.S3,
        ToastMargin = EdgeInsets.Symmetric(Space.S4, Space.S6),
        BannerShape = ShapeScale.Large,
        BannerPadding = new EdgeInsets(14, 12, 14, 12),
        BannerIconGap = 10,
        BannerGap = Space.S1,
        BannerTextSize = 13,
        BannerLineHeight = 18,
        BannerTitleWeight = FontWeight.SemiBold,
        BannerBodyWeight = FontWeight.Regular,
        ConsentShape = ShapeScale.Large,
        ConsentElevation = 2,
        ConsentBorderWidth = 1,
        ConsentPadding = EdgeInsets.All(Space.S4),
    };

    /// <summary>What shows something is on its way: a bar 4 high (8 prominent) on a subtle track, a
    /// skeleton line 12 high with a glint.</summary>
    public ProgressTheme? Progress => field ??= new()
    {
        BarHeight = 4,
        ProminentBarHeight = 8,
        BarShape = ShapeScale.Full,
        RefreshSpinner = IconSize.Dense,
        SkeletonLineHeight = 12,
        SkeletonShape = ShapeScale.Medium,
    };

    /// <summary>The Card: large corners, a 1dp border on the outlined and elevated kinds, elevation 1.</summary>
    public CardTheme? Card => field ??= new()
    {
        Shape = ShapeScale.Large,
        BorderWidth = 1,
        Elevation = 1,
    };

    // Navigation and collections (E6d): what each component drew, now the design system's. A colour a
    // component takes from one of the theme's roles stays null, as the form controls' and the surfaces'
    // do: the component reads the role itself, so a theme that changes the role recolours it. Cached on
    // first read.

    /// <summary>The navigation family (spec B3, B4, C16): a 48dp tab strip under a 3dp indicator inset 16,
    /// a 56dp bar of 56 by 26 pills, an 80dp rail of 52 by 30 pills with a 1dp trailing edge, a 56dp app
    /// bar, 30dp page cells and 6dp dots.</summary>
    public NavigationTheme? Navigation => field ??= new NavigationTheme
    {
        TabHeight = 48,
        TabLabelSize = 14,
        TabLabelLineHeight = 18,
        TabLabelWeight = FontWeight.SemiBold,
        TabSelectedLabelWeight = FontWeight.Bold,
        TabLabelTracking = 0.1f,
        IndicatorThickness = 3,
        IndicatorInset = Space.S4,
        IndicatorRadius = 2,
        PillRadius = Radius.Full,
        PillPressOpacity = 0.4f,
        PillLabelGap = 2,
        BarHeight = 56,
        BarIconSize = IconSize.Md,
        BarPillWidth = 56,
        BarPillHeight = 26,
        BarLabelSize = 11,
        BarLabelLineHeight = 14,
        BarLabelWeight = FontWeight.Bold,
        BarLabelTracking = 0.1f,
        RailWidth = 80,
        RailPaddingY = Space.S3,
        RailGap = Space.S2,
        RailItemHeight = 56,
        RailIconSize = IconSize.Dense,
        RailPillWidth = 52,
        RailPillHeight = 30,
        RailSelectedLabelSize = 12,
        RailSelectedLabelLineHeight = 16,
        RailSelectedLabelWeight = FontWeight.Bold,
        RailBorderWidth = 1,
        AppBarHeight = 56,
        AppBarPaddingX = 4,
        TitleSize = 20,
        TitleLineHeight = 26,
        TitleWeight = FontWeight.SemiBold,
        TitleInset = Space.S3,
        TitleGap = Space.S2,
        ScrolledElevation = 2,
        CrumbGap = Space.S1,
        SeparatorSize = IconSize.Sm,
        PageCellSize = 30,
        PageGap = 3,
        PaginationGap = Space.S2,
        PageRadius = Radius.Sm,
        DotSize = 6,
        CurrentDotWidth = 18,
        DotGap = Space.S1,
        DotRadius = Radius.Full,
    };

    /// <summary>The list family (spec A7, B2): 52, 68 and 88dp rows padded 16 by 8 with 12 between their
    /// slots, a 15/20 medium title, a 1dp Border hairline inset 16, an accordion padded 12, and a 96dp swipe
    /// action.</summary>
    public ListTheme? List => field ??= new ListTheme
    {
        ItemHeight = 52,
        TwoLineItemHeight = 68,
        ThreeLineItemHeight = 88,
        ItemPaddingX = Space.S4,
        ItemPaddingY = Space.S2,
        ItemGap = Space.S3,
        TextGap = 2,
        TitleSize = 15,
        TitleLineHeight = 20,
        TitleWeight = FontWeight.Medium,
        DividerThickness = 1,
        DividerInset = Space.S4,
        HeaderHeight = Sizing.Height(SizeVariant.Large),
        SectionPaddingX = Space.S3,
        SectionPaddingBottom = Space.S3,
        HeaderGap = Space.S2,
        ChevronSize = IconSize.Sm,
        SwipeActionWidth = 96,
        SwipeActionGap = 3,
        SwipeIconSize = IconSize.Dense,
    };

    /// <summary>The table family: cells padded 12 by 8, a Table's 44dp rows 12 apart, and a DataTable's
    /// 52dp bordered rows under a filled header in capitals.</summary>
    public TableTheme? Table => field ??= new TableTheme
    {
        CellPaddingX = Space.S3,
        CellPaddingY = Space.S2,
        ColumnGap = Space.S3,
        RowMinHeight = 44,
        DataRowHeight = 52,
        SelectionColumnWidth = 44,
        HeaderUppercase = true,
        HeaderIconGap = Space.S1,
        SortIconSize = IconSize.Sm,
        BorderWidth = 1,
    };

    /// <summary>The badge family (spec B6, B7): an 8dp dot and a 16dp count ringed 2dp in Surface, the
    /// avatar's own ladder, and an empty state's 64dp well over a 20/26 semi-bold title.</summary>
    public BadgeTheme? Badge => field ??= new BadgeTheme
    {
        RingWidth = 2,
        DotSize = 8,
        CountHeight = 16,
        CountPaddingX = Space.S1,
        CountLabelSize = 10,
        CountLabelLineHeight = 12,
        CountLabelWeight = FontWeight.Bold,
        AvatarSize = BySize(Sizing.Avatar),
        AvatarLabelSize = BySize(Sizing.AvatarInitials),
        AvatarLabelWeight = FontWeight.SemiBold,
        AvatarGlyphSize = new SizeLadder { Small = IconSize.Sm, Medium = IconSize.Dense, Large = IconSize.Md, XLarge = IconSize.Lg, XSmall = IconSize.Sm },
        WellSize = 64,
        WellIconSize = IconSize.Lg,
        EmptyPaddingX = Space.S4,
        EmptyPaddingY = Space.S12,
        WellGap = Space.S4,
        BodyGap = 6,
        ActionsGap = Space.S5,
        ActionSpacing = Space.S2,
        EmptyTitleSize = 20,
        EmptyTitleLineHeight = 26,
        EmptyTitleWeight = FontWeight.SemiBold,
    };

    /// <summary>The calendar family (spec C15): 44dp day cells under a 28dp row of weekday names, a 1.5dp
    /// ring for today, and the DatePicker's panel at the medium corner, elevation 2, padded 12.</summary>
    public CalendarTheme? Calendar => field ??= new CalendarTheme
    {
        CellSize = 44,
        WeekdayHeight = 28,
        HeaderGap = Space.S1,
        Gap = Space.S2,
        TitleRole = TypeRole.TitleSmall,
        WeekdayRole = TypeRole.Caption,
        DayRole = TypeRole.BodyM,
        TodayRingWidth = 1.5f,
        PanelRadius = Radius.Md,
        PanelBorderWidth = 1,
        PanelElevation = 2,
        PanelPadding = Space.S3,
        OpenerIconSize = IconSize.Dense,
    };

    /// <summary>The rendered document: headings on the type scale's heading roles, prose in BodyM 14
    /// apart, quotes behind a 3dp rule, lists 8 apart, and tables at a 12dp corner.</summary>
    public MarkdownTheme? Markdown => field ??= new MarkdownTheme
    {
        Heading1 = TypeRole.Heading,
        Heading2 = TypeRole.Title,
        Heading3 = TypeRole.TitleSmall,
        Heading4 = TypeRole.Label,
        Body = TypeRole.BodyM,
        BlockGap = 14,
        CodeLineNumbers = false,
        CodeInverse = false,
        HeadingSpace = 10,
        SubheadingSpace = 6,
        InlineCodeMaxSize = 13.5f,
        QuoteIndent = Space.S4,
        QuotePaddingY = 2,
        QuoteRuleWidth = 3,
        ListGap = Space.S2,
        MarkerGap = 10,
        ListIndent = Space.S5,
        TableRadius = 12,
        TableBorderWidth = 1,
        TableCellPaddingX = 14,
        TableHeaderPaddingY = 10,
        TableCellPaddingY = 11,
    };

    private static DensityPair ByDensityAlone(Func<Density, float> side) => new()
    {
        Comfortable = side(Density.Comfortable),
        Compact = side(Density.Compact),
    };

    private static SizeLadder BySize(Func<SizeVariant, float> rung) => new()
    {
        Small = rung(SizeVariant.Small),
        Medium = rung(SizeVariant.Medium),
        Large = rung(SizeVariant.Large),
        XLarge = rung(SizeVariant.XLarge),
        XSmall = rung(SizeVariant.XSmall),
    };

    private static DensityLadder ByDensity(Func<SizeVariant, Density, float> rung) => new()
    {
        Comfortable = BySize(size => rung(size, Density.Comfortable)),
        Compact = BySize(size => rung(size, Density.Compact)),
    };

    private static SpaceLadder SpacesBySize(Func<SizeVariant, Space> rung) => new()
    {
        Small = rung(SizeVariant.Small),
        Medium = rung(SizeVariant.Medium),
        Large = rung(SizeVariant.Large),
        XLarge = rung(SizeVariant.XLarge),
        XSmall = rung(SizeVariant.XSmall),
    };

    private static SpaceDensityLadder SpacesByDensity(Func<SizeVariant, Density, Space> rung) => new()
    {
        Comfortable = SpacesBySize(size => rung(size, Density.Comfortable)),
        Compact = SpacesBySize(size => rung(size, Density.Compact)),
    };

    // ---- helpers ----------------------------------------------------------------------------------
    private static ColorToken Token(uint lightRgb, uint darkRgb) => new(Rgb(lightRgb), Rgb(darkRgb));

    private static ColorToken Token(uint lightRgb, uint darkRgb, uint moreLightRgb, uint moreDarkRgb) =>
        new ColorToken(Rgb(lightRgb), Rgb(darkRgb)).WithMore(Rgb(moreLightRgb), Rgb(moreDarkRgb));

    private static Color Rgb(uint rgb) =>
        Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    private static Color Rgba(uint rgb, byte alpha) =>
        Color.FromRgba((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
}
