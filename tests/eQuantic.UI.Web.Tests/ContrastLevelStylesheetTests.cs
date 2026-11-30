using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of contrast levels (#340): the theme's colour variables are declared again under
/// <c>@media (prefers-contrast: more)</c> with their More pairs, and nothing else changes. Every atomic
/// class reads a theme colour through its variable, so the page steps up without a class of its own.
/// </summary>
public class ContrastLevelStylesheetTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    /// <summary>The block under the contrast query, as written.</summary>
    private static string MoreBlock(string css)
    {
        var start = css.IndexOf("@media (prefers-contrast: more) {", StringComparison.Ordinal);
        start.Should().BeGreaterThan(-1, "a theme with a More palette declares it under the contrast query");
        var end = css.IndexOf("\n}", start, StringComparison.Ordinal);
        return css[start..end];
    }

    [Fact]
    public void ATokenThatStepsUp_IsDeclaredAgainWithItsMorePair()
    {
        var more = MoreBlock(ThemeStylesheet.Generate(Photon));

        more.Should().Contain($"--eq-color-text-muted: {TokenCss.ValueAt(Photon.TextMuted, ContrastLevel.More)};");
        more.Should().Contain("--eq-color-text-muted: light-dark(#475261, #c5d1df);", "the handoff's More pair for Muted");
        more.Should().Contain("--eq-color-border-strong: light-dark(#6d7178, #768190);");
        more.Should().Contain("--eq-color-primary-base: light-dark(#0050a0, #aed5fe);");
        // The hover is the midpoint of the More fills, so a filled control's hover steps up with it.
        more.Should().Contain($"--eq-color-primary-hover: {TokenCss.ValueAt(Photon.Colors(Variant.Primary).Hover, ContrastLevel.More)};");
    }

    [Fact]
    public void ATokenWithoutAMorePair_IsNotDeclaredAgain()
    {
        var more = MoreBlock(ThemeStylesheet.Generate(Photon));

        more.Should().NotContain("--eq-color-text-primary:", "the handoff leaves Primary text where it is");
        more.Should().NotContain("--eq-color-background:");
        more.Should().NotContain("--eq-color-link:", "Link keeps its pair at More");
    }

    /// <summary>The level is the system's, so it composes with a mode the app declared: the block is
    /// the same whichever mode pins <c>color-scheme</c>, and <c>light-dark()</c> picks the leg.</summary>
    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void ADeclaredMode_KeepsTheContrastBlock(ThemeMode mode) =>
        MoreBlock(ThemeStylesheet.Generate(Photon, mode)).Should().Be(MoreBlock(ThemeStylesheet.Generate(Photon)));

    /// <summary>A theme that never states a More pair still flips the contrast toggles under the query (#1951):
    /// an app's own token can state one where its theme states none, and it steps up through them.</summary>
    [Fact]
    public void AThemeWithoutAMorePalette_FlipsOnlyTheToggles()
    {
        var more = MoreBlock(ThemeStylesheet.Generate(MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4))));

        more.Should().NotContain("--eq-color-", "a theme that never stated a More pair paints its Standard one at More");
        more.Should().Contain("--eq-on-std: initial;").And.Contain("--eq-on-more: ;");
    }

    /// <summary>
    /// An app's own token with a More pair (#1951), tinting a text and a tile, is written with both pairs, each
    /// behind the toggle the contrast query flips, under a theme with no More palette of its own: the text's
    /// colour and the grid's lines read the Standard pair until the query says more, and the More pair then.
    /// </summary>
    [Fact]
    public void AnAppsTokenWithAMorePair_IsWrittenBehindTheContrastToggles()
    {
        var ink = new ColorToken(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5))
            .WithMore(Color.FromRgb(0x2A, 0x30, 0x38), Color.FromRgb(0xE8, 0xEE, 0xF4));
        var page = new Column(gap: Space.S2)
        {
            new Text("Muted", TypeRole.BodyM, ink),
            new Box(new BoxStyle { Width = 64, Height = 64, Patterns = [new GridPattern(16, ink)] }),
        };
        using var tester = new eQuantic.UI.Testing.ComponentTester(MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4)));
        tester.Pump(page);

        const string both = "var(--eq-on-more, light-dark(#5f6b7a, #acb7c5)) var(--eq-on-std, light-dark(#2a3038, #e8eef4))";
        tester.Css.Should().Contain($"color:{both}", "the text's colour carries both pairs");
        tester.Css.Should().Contain($"linear-gradient(to right, {both} 1px, transparent 1px)", "and so do the tile's lines");
    }

    /// <summary>
    /// Every theme role steps up to its OWN More pair. The atomizer reads a colour as it is written, its More
    /// pair included (#1951), and two roles share a variable only when both their pairs agree, the first
    /// registered: so the variable a role's written colour is read through is declared under the contrast
    /// query with the role's More pair, and not declared there when the role has none.
    /// </summary>
    [Fact]
    public void EachRole_StepsUpThroughAVariableDeclaredWithItsOwnMorePair()
    {
        var roles = new List<(string Name, ColorToken Token)>
        {
            ("background", Photon.Background), ("surface", Photon.Surface), ("surface-subtle", Photon.SurfaceSubtle),
            ("surface-highlight", Photon.SurfaceHighlight), ("border", Photon.Border), ("border-strong", Photon.BorderStrong),
            ("text-primary", Photon.TextPrimary), ("text-secondary", Photon.TextSecondary), ("text-muted", Photon.TextMuted),
            ("text-inverse", Photon.TextInverse), ("focus", Photon.FocusRing), ("link", Photon.LinkColor), ("scrim", Photon.Scrim),
        };
        foreach (var variant in new[] { Variant.Primary, Variant.Secondary, Variant.Destructive, Variant.Success,
                     Variant.Warning, Variant.Info, Variant.Tertiary })
        {
            var colors = Photon.Colors(variant);
            var name = variant.ToString().ToLowerInvariant();
            roles.AddRange([($"{name}-base", colors.Base), ($"{name}-on", colors.OnBase), ($"{name}-pressed", colors.Pressed),
                ($"{name}-subtle", colors.Subtle), ($"{name}-on-subtle", colors.OnSubtle), ($"{name}-hover", colors.Hover)]);
        }

        var map = ThemeVarMap.For(Photon);
        var more = MoreBlock(ThemeStylesheet.Generate(Photon));
        var wrong = new List<string>();
        foreach (var (name, token) in roles)
        {
            var written = map.Rewrite(TokenCss.Value(token));
            var variable = System.Text.RegularExpressions.Regex.Match(written, "^var\\((--eq-color-[a-z-]+),").Groups[1].Value;
            var declared = System.Text.RegularExpressions.Regex.Match(more, $"{variable}: ([^;]+);").Groups[1].Value;
            var expected = token.DiffersAtMore ? TokenCss.ValueAt(token, ContrastLevel.More) : "";
            if (variable.Length == 0 || declared != expected) wrong.Add($"{name} reads {written}, declared at More as \"{declared}\"");
        }

        wrong.Should().BeEmpty("a role reads one variable, and that variable steps up to the role's own colour");
    }

    /// <summary>
    /// A role with no More pair that shares the Standard pair of a role with one (an app's theme can hold them, the
    /// shipped palette does not): the second role's colour is written with the first one's pair inside it, and it
    /// still reads its OWN variable, alone and inside a border (#1951). The map matches a written value whole before
    /// it looks inside one, and a colour written with its More pair before a plain one.
    /// </summary>
    [Fact]
    public void ARoleWhosePairAnotherRoleShares_ReadsItsOwnVariable()
    {
        var theme = new SharedPairTheme(Photon);
        var map = ThemeVarMap.For(theme);
        var standard = TokenCss.ValueAt(theme.BorderStrong, ContrastLevel.Standard);
        theme.BorderStrong.DiffersAtMore.Should().BeTrue();
        TokenCss.Value(theme.Border).Should().Be(standard, "the plain role is the stepped one's Standard pair");

        map.Rewrite(TokenCss.Value(theme.BorderStrong)).Should().Be($"var(--eq-color-border-strong, {standard})");
        map.Rewrite(TokenCss.Value(theme.Border)).Should().Be($"var(--eq-color-border, {standard})");
        map.Rewrite($"1px solid {TokenCss.Value(theme.BorderStrong)}").Should().StartWith("1px solid var(--eq-color-border-strong, ");
    }

    /// <summary>PhotonTheme with its Border answered by BorderStrong's Standard pair, and no More pair.</summary>
    private sealed class SharedPairTheme(IAppTheme inner) : IAppTheme
    {
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => new(inner.BorderStrong.Light, inner.BorderStrong.Dark);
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
        public SheetTheme? Sheet => inner.Sheet;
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
        public ColorToken Code(CodeTokenKind kind) => inner.Code(kind);
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public ShadowSpec Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }
}
