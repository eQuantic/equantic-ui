using eQuantic.UI.Material.ColorScience;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// The COLOR half of a Material theme: Material's own roles (<see cref="Roles"/>, under Google's names), what
/// the SDK adds to them (a pressed fill per colour group, the success, warning and info groups, the glint and
/// the scrim), and the vocabulary's surface, text and chrome tokens and per-variant groups, each read from the
/// role Material gives it. Produced two ways: the fixed M3 BASELINE, or DERIVED from a seed color via HCT tonal
/// palettes (the M3 dynamic-color algorithm). Type, shape and elevation are seed-independent and live on
/// <see cref="MaterialTheme"/>.
/// </summary>
internal sealed class MaterialColors
{
    /// <summary>Material's colour roles, the record <see cref="MaterialTheme.Values"/> carries.</summary>
    public required MaterialColorRoles Roles { get; init; }

    // The pressed fill of each Material colour group: the SDK's (VariantColors.Pressed), not a role of Material's.
    public required ColorToken PrimaryPressed { get; init; }
    public required ColorToken SecondaryPressed { get; init; }
    public required ColorToken TertiaryPressed { get; init; }
    public required ColorToken ErrorPressed { get; init; }

    // The SDK's additions to Material, toned as Material tones its own colour groups.
    public required VariantColors Success { get; init; }
    public required VariantColors Warning { get; init; }
    public required VariantColors Info { get; init; }

    // ---- The vocabulary, each token read from the Material role it is -------------------------------------------
    public ColorToken Background => Roles.Surface;
    public ColorToken Surface => Roles.SurfaceContainerLow;
    public ColorToken SurfaceSubtle => Roles.SurfaceVariant;
    public ColorToken SurfaceHighlight => Glint;
    public ColorToken Border => Roles.OutlineVariant;
    public ColorToken BorderStrong => Roles.Outline;
    public ColorToken TextPrimary => Roles.OnSurface;
    public ColorToken TextSecondary => Roles.OnSurfaceVariant;
    public ColorToken TextMuted => Roles.Outline;
    public ColorToken TextInverse => Roles.InverseOnSurface;
    public ColorToken FocusRing => Roles.Primary;
    public ColorToken LinkColor => Roles.Primary;
    public ColorToken Scrim => ScrimToken;

    public VariantColors Primary => new(
        Roles.Primary, Roles.OnPrimary, PrimaryPressed, Roles.PrimaryContainer, Roles.OnPrimaryContainer);
    public VariantColors Secondary => new(
        Roles.Secondary, Roles.OnSecondary, SecondaryPressed, Roles.SecondaryContainer, Roles.OnSecondaryContainer);
    public VariantColors Tertiary => new(
        Roles.Tertiary, Roles.OnTertiary, TertiaryPressed, Roles.TertiaryContainer, Roles.OnTertiaryContainer);
    public VariantColors Destructive => new(
        Roles.Error, Roles.OnError, ErrorPressed, Roles.ErrorContainer, Roles.OnErrorContainer);

    // Shared, seed-independent decorative/scrim values.
    private static readonly ColorToken Glint = new(Rgba(0xFFFFFF, 140), Rgba(0xFFFFFF, 20));
    private static readonly ColorToken ScrimToken = new(Rgba(0x000000, 82), Rgba(0x000000, 110));

    /// <summary>The fixed M3 baseline scheme (seed #6750A4): Google's published baseline values, transcribed under
    /// their roles' names, light then dark (MaterialColorRolesTests compares each with Google's token files). The
    /// anchor test asserts <see cref="FromSeed"/>(#6750A4) reproduces the low-chroma roles within tolerance,
    /// proving the HCT derivation; keeping the baseline literal keeps the pinned goldens/CSS byte-stable.</summary>
    public static readonly MaterialColors Baseline = new()
    {
        Roles = new MaterialColorRoles
        {
            Surface = Token(0xFEF7FF, 0x141218),
            OnSurface = Token(0x1D1B20, 0xE6E0E9),
            SurfaceVariant = Token(0xE7E0EC, 0x49454F),
            OnSurfaceVariant = Token(0x49454F, 0xCAC4D0),
            Outline = Token(0x79747E, 0x938F99),
            OutlineVariant = Token(0xCAC4D0, 0x49454F),
            InverseSurface = Token(0x322F35, 0xE6E0E9),
            InverseOnSurface = Token(0xF5EFF7, 0x322F35),
            SurfaceContainerLow = Token(0xF7F2FA, 0x1D1B20),
            SurfaceContainer = Token(0xF3EDF7, 0x211F26),
            SurfaceContainerHigh = Token(0xECE6F0, 0x2B2930),
            SurfaceContainerHighest = Token(0xE6E0E9, 0x36343B),
            Primary = Token(0x6750A4, 0xD0BCFF),
            OnPrimary = Token(0xFFFFFF, 0x381E72),
            PrimaryContainer = Token(0xEADDFF, 0x4F378B),
            OnPrimaryContainer = Token(0x4F378B, 0xEADDFF),
            Secondary = Token(0x625B71, 0xCCC2DC),
            OnSecondary = Token(0xFFFFFF, 0x332D41),
            SecondaryContainer = Token(0xE8DEF8, 0x4A4458),
            OnSecondaryContainer = Token(0x4A4458, 0xE8DEF8),
            Tertiary = Token(0x7D5260, 0xEFB8C8),
            OnTertiary = Token(0xFFFFFF, 0x492532),
            TertiaryContainer = Token(0xFFD8E4, 0x633B48),
            OnTertiaryContainer = Token(0x633B48, 0xFFD8E4),
            Error = Token(0xB3261E, 0xF2B8B5),
            OnError = Token(0xFFFFFF, 0x601410),
            ErrorContainer = Token(0xF9DEDC, 0x8C1D18),
            OnErrorContainer = Token(0x8C1D18, 0xF9DEDC),
        },
        PrimaryPressed = Token(0x5B4491, 0xDAC8FF),
        SecondaryPressed = Token(0x565064, 0xD6CCE6),
        TertiaryPressed = Token(0x6E4854, 0xF6C6D4),
        ErrorPressed = Token(0x9A211A, 0xF6C7C4),
        // On a container, light, is the palette's tone 30, as Material's own groups are: the container's dark leg.
        Success = new VariantColors(Token(0x4C662B, 0xB1D18A), Token(0xFFFFFF, 0x1F3701),
            Token(0x415824, 0xBDDC96), Token(0xCDEDA3, 0x354E16), Token(0x354E16, 0xCDEDA3)),
        Warning = new VariantColors(Token(0x6D5E0F, 0xDBC66E), Token(0xFFFFFF, 0x3A3000),
            Token(0x5F5108, 0xE6D178), Token(0xF8E287, 0x534619), Token(0x534619, 0xF8E287)),
        Info = new VariantColors(Token(0x386A6F, 0xA0CFD4), Token(0xFFFFFF, 0x00363B),
            Token(0x2E5C61, 0xACDBE0), Token(0xBCEBF0, 0x1F4D52), Token(0x1F4D52, 0xBCEBF0)),
    };

    private static ColorToken Token(uint lightRgb, uint darkRgb) => new(
        Color.FromRgb((byte)(lightRgb >> 16), (byte)(lightRgb >> 8), (byte)lightRgb),
        Color.FromRgb((byte)(darkRgb >> 16), (byte)(darkRgb >> 8), (byte)darkRgb));

    /// <summary>
    /// The M3 dynamic-color scheme (TonalSpot) derived from a seed: primary/secondary/tertiary/neutral/
    /// neutral-variant palettes come from the seed's hue, error and the eQuantic Success/Warning/Info
    /// extensions from fixed hues. Each role reads the tone Google's scheme gives it per mode
    /// (material-color-utilities, <c>dynamiccolor/color_spec_2021.ts</c>).
    /// </summary>
    public static MaterialColors FromSeed(Color seed)
    {
        var hct = Hct.FromColor(seed);
        var primary = TonalPalette.FromHueAndChroma(hct.Hue, 36.0);
        var secondary = TonalPalette.FromHueAndChroma(hct.Hue, 16.0);
        var tertiary = TonalPalette.FromHueAndChroma(ColorMath.SanitizeDegrees(hct.Hue + 60.0), 24.0);
        var neutral = TonalPalette.FromHueAndChroma(hct.Hue, 6.0);
        var neutralVariant = TonalPalette.FromHueAndChroma(hct.Hue, 8.0);
        var error = TonalPalette.FromHueAndChroma(25.0, 84.0);
        // eQuantic extensions — fixed hues toned within the M3 language.
        var success = TonalPalette.FromHueAndChroma(142.0, 40.0);
        var warning = TonalPalette.FromHueAndChroma(85.0, 55.0);
        var info = TonalPalette.FromHueAndChroma(230.0, 32.0);

        return new MaterialColors
        {
            Roles = new MaterialColorRoles
            {
                Surface = Pair(neutral, 98, 6),
                OnSurface = Pair(neutral, 10, 90),
                SurfaceVariant = Pair(neutralVariant, 90, 30),
                OnSurfaceVariant = Pair(neutralVariant, 30, 80),
                Outline = Pair(neutralVariant, 50, 60),
                OutlineVariant = Pair(neutralVariant, 80, 30),
                InverseSurface = Pair(neutral, 20, 90),
                InverseOnSurface = Pair(neutral, 95, 20),
                SurfaceContainerLow = Pair(neutral, 96, 10),
                SurfaceContainer = Pair(neutral, 94, 12),
                SurfaceContainerHigh = Pair(neutral, 92, 17),
                SurfaceContainerHighest = Pair(neutral, 90, 22),
                Primary = Base(primary),
                OnPrimary = OnBase(primary),
                PrimaryContainer = Container(primary),
                OnPrimaryContainer = OnContainer(primary),
                Secondary = Base(secondary),
                OnSecondary = OnBase(secondary),
                SecondaryContainer = Container(secondary),
                OnSecondaryContainer = OnContainer(secondary),
                Tertiary = Base(tertiary),
                OnTertiary = OnBase(tertiary),
                TertiaryContainer = Container(tertiary),
                OnTertiaryContainer = OnContainer(tertiary),
                Error = Base(error),
                OnError = OnBase(error),
                ErrorContainer = Container(error),
                OnErrorContainer = OnContainer(error),
            },
            PrimaryPressed = Pressed(primary),
            SecondaryPressed = Pressed(secondary),
            TertiaryPressed = Pressed(tertiary),
            ErrorPressed = Pressed(error),
            Success = Variant(success),
            Warning = Variant(warning),
            Info = Variant(info),
        };
    }

    /// <summary>A light/dark ColorToken from two tones of one palette.</summary>
    private static ColorToken Pair(TonalPalette p, double lightTone, double darkTone) =>
        new(p.Tone(lightTone), p.Tone(darkTone));

    // The tones Google's scheme gives a colour group's four roles, light then dark, and the SDK's pressed fill.
    private static ColorToken Base(TonalPalette p) => Pair(p, 40, 80);
    private static ColorToken OnBase(TonalPalette p) => Pair(p, 100, 20);
    private static ColorToken Container(TonalPalette p) => Pair(p, 90, 30);
    private static ColorToken OnContainer(TonalPalette p) => Pair(p, 30, 90);
    private static ColorToken Pressed(TonalPalette p) => Pair(p, 30, 90);

    /// <summary>The five-sub-token variant group of one of the SDK's own colours, toned as Material tones its
    /// groups.</summary>
    private static VariantColors Variant(TonalPalette p) =>
        new(Base: Base(p), OnBase: OnBase(p), Pressed: Pressed(p), Subtle: Container(p), OnSubtle: OnContainer(p));

    private static Color Rgba(uint rgb, byte alpha) =>
        Color.FromRgba((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
}
