using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The tones a formula's references are drawn in (#989, 7d; the change's design, decision 4): derived from the theme's
/// data series by <see cref="ReferenceTones.Derive"/>, each hue keeping its OKLCH hue and only its lightness moving until
/// the 8-bit colour reaches 4.5:1 against the surface the entry is drawn on, in every leg of the token. The instrument
/// FAILS on any leg of any tone, of the default theme and of every theme the SDK ships, under 4.5:1 against the same leg
/// of its surface or whose hue moved more than a degree, naming the hue, the leg and the ratio. The contrast and the hue
/// are read with the palette audit's own arithmetic, not the derivation's.
/// </summary>
[Collection(ReferenceTonesTests.Cache)]
public class ReferenceTonesTests
{
    /// <summary>The derivation keeps its answers in a static, which these two classes read and write: they run one after the
    /// other, so a test of what it kept is not evicted from under its own two calls by the other's sweep.</summary>
    public const string Cache = "the reference tones' cache";

    private static Color Rgb(uint hex) => Color.FromRgb((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);

    private static string Hex(Color color) => $"#{color.R:x2}{color.G:x2}{color.B:x2}";

    /// <summary>The themes the SDK ships, by name: Photon's, which is the default, and Material's, baseline and seeded
    /// (the samples seed none; these are the seeds the SDK's own Material tests derive from).</summary>
    public static TheoryData<string> Themes => new() { "Photon", "Material", "Material #6750A4", "Material #0050A0" };

    private static IAppTheme ThemeNamed(string name) => name switch
    {
        "Photon" => PhotonTheme.Instance,
        "Material" => MaterialTheme.Instance,
        "Material #6750A4" => MaterialTheme.FromSeed(Rgb(0x6750A4)),
        "Material #0050A0" => MaterialTheme.FromSeed(Rgb(0x0050A0)),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "not a theme this test knows"),
    };

    private static readonly (string Name, Func<ColorToken, Color> Leg)[] Legs =
    [
        ("light", token => token.Light),
        ("dark", token => token.Dark),
        ("more-light", token => token.MoreLight),
        ("more-dark", token => token.MoreDark),
    ];

    [Theory]
    [MemberData(nameof(Themes))]
    public void EveryLegOfEveryTone_ReadsAgainstItsSurface_AndKeepsItsHue(string name)
    {
        var theme = ThemeNamed(name);
        var surface = theme.Sheet?.CellBackground ?? theme.Surface;
        var hues = theme.Data.Series;
        var tones = SheetTheme.ReferencesOf(theme);

        tones.Should().HaveCount(hues.Count, "a tone for each hue of the series, in its order");
        var failures = new List<string>();
        for (var i = 0; i < hues.Count; i++)
        {
            foreach (var (leg, of) in Legs)
            {
                var hue = of(hues[i]);
                var tone = of(tones[i]);
                var ground = of(surface);
                var ratio = PaletteAudit.Contrast(tone, ground);
                if (ratio < ReferenceTones.MinimumTextContrast)
                    failures.Add($"{name}: hue {i} {Hex(hue)}, {leg} leg, is {Hex(tone)} at {ratio:0.00}:1 on {Hex(ground)}");
                var (_, chroma, angle) = PaletteAudit.Oklch(tone);
                var (_, hueChroma, hueAngle) = PaletteAudit.Oklch(hue);
                // At zero chroma a hue has no meaning: a tone clipped to grey keeps no angle to compare.
                if (chroma < 0.02 || hueChroma < 0.02) continue;
                var moved = Math.Abs(angle - hueAngle);
                if (moved > 180) moved = 360 - moved;
                if (moved > 1)
                    failures.Add($"{name}: hue {i} {Hex(hue)}, {leg} leg, is {Hex(tone)}, its hue moved {moved:0.0}°");
            }
        }

        failures.Should().BeEmpty("every reference's text reads at 4.5:1 or more against the cell, and keeps its series' hue");
    }

    /// <summary>Decision 4's table for Photon's series, measured with this derivation: each light leg on <c>#FFFFFF</c>
    /// and each dark leg on <c>#14181E</c>, a hue that passes kept as it is.</summary>
    [Theory]
    [InlineData(0, "#2876d4", 4.53, "#3987e5", 4.89)]
    [InlineData(1, "#cd4d10", 4.50, "#d95926", 4.59)]
    [InlineData(2, "#00875c", 4.55, "#199e70", 5.23)]
    [InlineData(3, "#a16c00", 4.51, "#c98500", 5.80)]
    [InlineData(4, "#bb537d", 4.52, "#d55181", 4.51)]
    [InlineData(5, "#008300", 4.95, "#23941f", 4.52)]
    [InlineData(6, "#4a3aa7", 8.56, "#9085e9", 5.70)]
    [InlineData(7, "#d73d3e", 4.54, "#e66767", 5.51)]
    public void PhotonsTones_AreTheDesignsTable(int slot, string light, double lightRatio, string dark, double darkRatio)
    {
        IAppTheme theme = PhotonTheme.Instance;
        var tone = SheetTheme.ReferencesOf(theme)[slot];

        Hex(tone.Light).Should().Be(light);
        Hex(tone.Dark).Should().Be(dark);
        PaletteAudit.Contrast(tone.Light, theme.Surface.Light).Should().BeApproximately(lightRatio, 0.005);
        PaletteAudit.Contrast(tone.Dark, theme.Surface.Dark).Should().BeApproximately(darkRatio, 0.005);
    }

    [Fact]
    public void PhotonsYellow_DarkensInLightMode_AndStaysInDarkMode()
    {
        IAppTheme theme = PhotonTheme.Instance;
        var yellow = theme.Data.Series[3];
        Hex(yellow.Light).Should().Be("#eda100", "the series' own yellow, 2.17:1 on white");
        Hex(theme.Surface.Light).Should().Be("#ffffff");
        Hex(theme.Surface.Dark).Should().Be("#14181e");

        var tone = SheetTheme.ReferencesOf(theme)[3];

        Hex(tone.Light).Should().Be("#a16c00");
        Hex(tone.Dark).Should().Be("#c98500", "the dark leg already reads at 5.80:1, and a hue that passes is kept");
    }

    /// <summary>A native frame builds every view of every sheet and each asks for its tones: a theme whose <c>Data</c> is
    /// computed per access hands a new list of the same hues every time, and two sheets under two themes ask for two
    /// answers in turn. Neither may walk the OKLCH lightness again: the answers are kept by the hues' and the surface's
    /// values, a few of them (#989).</summary>
    [Fact]
    public void TheDerivation_IsKeptByValue_ForListsRebuiltPerAccess_AndForSheetsUnderTwoThemes()
    {
        IAppTheme photon = PhotonTheme.Instance;
        var series = photon.Data.Series;
        var light = new ColorToken(Rgb(0xffffff), Rgb(0x14181e));
        var dark = new ColorToken(Rgb(0x202020), Rgb(0xe0e0e0));

        var first = ReferenceTones.Derive([.. series], light);
        var other = ReferenceTones.Derive([.. series], dark);
        var again = ReferenceTones.Derive([.. series], light);

        again.Should().BeSameAs(first, "the hues and the surface are the same values in a list built anew");
        ReferenceTones.Derive([.. series], dark).Should().BeSameAs(other, "and the other theme's answer was kept beside it");
        other.Should().NotEqual(first, "the two surfaces answer different tones, so a cache that ignored the surface fails here");
        ReferenceTones.Derive([.. series.Skip(1)], light).Should().HaveCount(series.Count - 1,
            "a list of other hues is another question");
    }

    [Fact]
    public void AThemesOwnTones_AreTakenAsTheyAre()
    {
        // Two tones that fail on white: a theme that names the slot is taken unchecked, as every slot member is.
        var own = new List<ColorToken> { new(Rgb(0xffff00)), new(Rgb(0x00ffff)) };
        var theme = new WithSheet(PhotonTheme.Instance, new SheetTheme { References = own });

        SheetTheme.ReferencesOf(theme).Should().BeSameAs(own);
    }

    [Fact]
    public void TheSurfaceIsTheSlotsCellBackground_WhenItNamesOne()
    {
        // A dark cell on a light theme: the tones walk toward white, against the cell they are drawn on.
        var cell = new ColorToken(Rgb(0x202020), Rgb(0x202020));
        var theme = new WithSheet(PhotonTheme.Instance, new SheetTheme { CellBackground = cell });

        var tones = SheetTheme.ReferencesOf(theme);

        tones.Should().OnlyContain(tone => PaletteAudit.Contrast(tone.Light, cell.Light) >= ReferenceTones.MinimumTextContrast);
        PaletteAudit.Contrast(tones[6].Light, Rgb(0xffffff)).Should().BeLessThan(8.56,
            "the violet that passed on white was lightened for the dark cell");
    }

    /// <summary>The wrapped theme answering <paramref name="sheet"/> as its spreadsheet slot, every other member
    /// forwarded.</summary>
    private sealed class WithSheet(IAppTheme inner, SheetTheme sheet) : IAppTheme
    {
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public ColorToken? OnSelection => inner.OnSelection;
        public FontFamily? MonoFamily => inner.MonoFamily;
        public FontFamily? TextFamily => inner.TextFamily;
        public SheetTheme? Sheet => sheet;
        public ControlsTheme? Controls => inner.Controls;
        public ButtonTheme? Button => inner.Button;
        public IconButtonTheme? IconButton => inner.IconButton;
        public InputTheme? Input => inner.Input;
        public SelectionControlsTheme? SelectionControls => inner.SelectionControls;
        public SegmentedTheme? Segmented => inner.Segmented;
        public ChipTheme? Chip => inner.Chip;
        public ModalTheme? Modal => inner.Modal;
        public MenuTheme? Menu => inner.Menu;
        public NoticeTheme? Notice => inner.Notice;
        public ProgressTheme? Progress => inner.Progress;
        public CardTheme? Card => inner.Card;
        public NavigationTheme? Navigation => inner.Navigation;
        public ListTheme? List => inner.List;
        public TableTheme? Table => inner.Table;
        public BadgeTheme? Badge => inner.Badge;
        public CalendarTheme? Calendar => inner.Calendar;
        public MarkdownTheme? Markdown => inner.Markdown;
        public SortableTheme? Sortable => inner.Sortable;
        public DataPalette Data => inner.Data;
        public ColorToken Code(CodeTokenKind kind) => inner.Code(kind);
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }
}
