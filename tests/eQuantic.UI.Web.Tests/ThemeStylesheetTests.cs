using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The NORMATIVE rule under test (docs/SHARED-COMPONENTS-PLAN.md): the web's embedded CSS follows
/// exactly the mobile design system — every artifact GENERATED from the Primitives tokens, parity
/// TESTED. These tests recompute the expected values from the same tokens the native realizer uses,
/// so a drift between web CSS and Photon is a build failure.
/// </summary>
public class ThemeStylesheetTests
{
    private static readonly string Css = ThemeStylesheet.Generate(PhotonTheme.Instance);

    /// <summary>
    /// EVERY role gets a rule. The emitter used a hand-written list of seven, and the scale later
    /// grew its dense end — so `.eq-type-titlesmall`, `.eq-type-labelsmall` and `.eq-type-overline`
    /// were stamped onto elements with nothing behind them and silently inherited the body's
    /// 16px/400: a fifth too large, in exactly the toolbars and status rails those rungs exist for.
    /// Nothing failed. The type was just wrong, and only a ruler would tell you.
    /// </summary>
    [Theory]
    [MemberData(nameof(EveryTypeRole))]
    public void EveryTypeRole_HasAGeneratedRule(TypeRole role)
    {
        var expected = PhotonTheme.Instance.Type(role);

        Css.Should().Contain($".eq-type-{role.ToString().ToLowerInvariant()} {{",
            $"{role} is a role a component can ask for, so it must have a rule");
        // Not merely present — carrying the token's own size, or the class is decoration.
        Css.Should().Contain($"  font-size: {TokenCss.FontSize(expected)};");
    }

    public static TheoryData<TypeRole> EveryTypeRole()
    {
        var data = new TheoryData<TypeRole>();
        foreach (var role in Enum.GetValues<TypeRole>()) data.Add(role);
        return data;
    }

    /// <summary>
    /// A declared mode has to reach `color-scheme`, because that is the only thing `light-dark()`
    /// reads. When it did not, the page painted what the OS wanted while a toggle reported what the
    /// app had declared — a dark desktop got a dark page offering to "switch to dark".
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.Light, "color-scheme: light;")]
    [InlineData(ThemeMode.Dark, "color-scheme: dark;")]
    public void ADeclaredMode_PinsTheColorScheme(ThemeMode mode, string expected)
    {
        ThemeStylesheet.Generate(PhotonTheme.Instance, mode).Should().Contain(expected);
    }

    /// <summary>
    /// The themed image pair has to follow the SAME decision the palette follows. It read
    /// `prefers-color-scheme` — the OS, and only the OS — while colours resolve through
    /// `light-dark()`, which reads `color-scheme`. So a declared mode gave a dark palette carrying
    /// the light logo, and the app could not fix it: the theme switch deliberately does not
    /// re-render, so picking the artwork in C# would freeze it at the first paint instead.
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.Dark, ":root .eq-themed-light { display: none; } :root .eq-themed-dark { display: block; }")]
    [InlineData(ThemeMode.Light, ":root .eq-themed-light { display: block; }")]
    public void ADeclaredMode_DecidesTheThemedImagePair(ThemeMode mode, string expected)
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance, mode);

        css.Should().Contain(expected);
        css.Should().NotContain("@media (prefers-color-scheme: dark) { :root .eq-themed-light",
            "a declared mode leaves nothing for the OS to disagree with");
    }

    /// <summary>Every rule that shows or hides one of the pair outranks an atomic class, which is one class: the picture
    /// is a block by one, written after this stylesheet, and at the same weight it showed both artworks.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void TheThemedPairsRules_OutrankAnAtomicClass(ThemeMode? mode)
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance, mode);

        var selectors = System.Text.RegularExpressions.Regex.Matches(css, @"([^{}\n]*)\.eq-themed-(light|dark)\s*\{")
            .Select(match => (match.Groups[1].Value + ".eq-themed-" + match.Groups[2].Value).Trim()).ToList();

        selectors.Should().NotBeEmpty().And.OnlyContain(selector => selector.StartsWith(":root", StringComparison.Ordinal));
    }

    /// <summary>A live toggle outranks a build-time default in every case — the browser's
    /// controller stamps data-theme, and those rules must survive a declared mode.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void TheRuntimeToggle_AlwaysOutranksTheDefault(ThemeMode? mode)
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance, mode);

        css.Should().Contain(":root[data-theme=\"dark\"] .eq-themed-dark { display: block; }");
        css.Should().Contain(":root[data-theme=\"light\"] .eq-themed-light { display: block; }");
    }

    /// <summary>
    /// The toggles a tile's variants read (#1937, design.md decision 8): one empty and one
    /// guaranteed-invalid on each axis, flipped under exactly the selectors that choose the themed
    /// image's dark artwork, so a tile and an Image follow one decision.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void TheModeToggles_FlipUnderTheSelectorsThatChooseTheThemedImage(ThemeMode? mode)
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance, mode);

        css.Should().Contain(":root { --eq-on-light: ; --eq-on-dark: initial; }", "light until something says otherwise");
        foreach (var line in css.Split('\n').Where(line => line.Contains(".eq-themed-dark { display: block; }")))
            line.Should().Contain("{ --eq-on-light: initial; --eq-on-dark: ; }", "dark artwork and dark tiles are one decision");
        foreach (var line in css.Split('\n').Where(line => line.Contains(".eq-themed-light { display: block; }")))
            line.Should().Contain("{ --eq-on-light: ; --eq-on-dark: initial; }");

        css.Should().Contain(":root[data-theme=\"dark\"] .eq-themed-dark { display: block; } :root[data-theme=\"dark\"] { --eq-on-light: initial; --eq-on-dark: ; }");
        css.Should().Contain(":root[data-theme=\"light\"] .eq-themed-light { display: block; } :root[data-theme=\"light\"] .eq-themed-dark { display: none; } :root[data-theme=\"light\"] { --eq-on-light: ; --eq-on-dark: initial; }");
        if (mode == ThemeMode.Dark)
            css.Should().Contain(".eq-themed-dark { display: block; } :root { --eq-on-light: initial; --eq-on-dark: ; }");
        if (mode is null)
            css.Should().Contain("@media (prefers-color-scheme: dark) { :root .eq-themed-light { display: none; } :root .eq-themed-dark { display: block; } :root { --eq-on-light: initial; --eq-on-dark: ; } }");
        else
            css.Should().NotContain("prefers-color-scheme", "a declared mode leaves nothing for the OS to disagree with");
    }

    /// <summary>The contrast pair flips under the query the palette's More block is written under, and
    /// only where the palette steps up: a theme with no More pair paints a tile's Standard leg too.</summary>
    [Fact]
    public void TheContrastToggles_FlipInsideThePalettesContrastBlock()
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance);
        var start = css.IndexOf("@media (prefers-contrast: more) {", StringComparison.Ordinal);
        var block = css[start..css.IndexOf("\n}", start, StringComparison.Ordinal)];
        block.Should().Contain("--eq-on-std: initial;");
        block.Should().Contain("--eq-on-more: ;");
    }

    /// <summary>
    /// The CASCADE, not the text: the More block's <c>:root</c> ties with every other <c>:root</c>, so the
    /// standard default must come before it, and nothing after it may set the pair again. Written after
    /// it, the default beat the More block on every page, and a tile under more contrast drew its
    /// standard leg while every check of the text passed (#1937, found in a browser).
    /// </summary>
    [Fact]
    public void TheContrastToggles_StandardDefault_ComesBeforeTheMoreBlock_AndNothingSetsThemAfter()
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance);
        var more = css.IndexOf("@media (prefers-contrast: more) {", StringComparison.Ordinal);
        more.Should().BeGreaterThan(0, "the theme steps tokens up, so the More block is written");
        var end = css.IndexOf("\n}", more, StringComparison.Ordinal);

        css.IndexOf("--eq-on-std: ;", StringComparison.Ordinal).Should().BeInRange(0, more - 1);
        css.IndexOf("--eq-on-more: initial;", StringComparison.Ordinal).Should().BeInRange(0, more - 1);
        css[end..].Should().NotContain("--eq-on-std").And.NotContain("--eq-on-more");
    }

    /// <summary>Unset stays "follow the OS" — the default every app built before this relied on.</summary>
    [Fact]
    public void WithoutADeclaredMode_TheOsDecides()
    {
        var css = ThemeStylesheet.Generate(PhotonTheme.Instance);

        css.Should().Contain("color-scheme: light dark;");
        css.Should().Contain("@media (prefers-color-scheme: dark) { :root .eq-themed-light",
            "with nothing declared, the artwork follows the OS like the palette does");
    }

    [Fact]
    public void Root_UsesColorSchemeAndLightDarkPairs()
    {
        Css.Should().Contain("color-scheme: light dark;");
        // Brand anchor: the Primary base pair straight from the token.
        Css.Should().Contain("--eq-color-primary-base: light-dark(#0050a0, #76baff);");
        Css.Should().Contain("--eq-color-background: light-dark(#f5f6f8, #0c0f13);");
    }

    [Theory]
    [InlineData(Variant.Primary)]
    [InlineData(Variant.Secondary)]
    [InlineData(Variant.Destructive)]
    [InlineData(Variant.Success)]
    [InlineData(Variant.Warning)]
    [InlineData(Variant.Info)]
    public void EveryVariant_EmitsItsFiveSubTokens_WithTokenParity(Variant variant)
    {
        var name = variant.ToString().ToLowerInvariant();
        var colors = PhotonTheme.Instance.Colors(variant);

        Css.Should().Contain($"--eq-color-{name}-base: {TokenCss.ValueAt(colors.Base, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-{name}-on: {TokenCss.ValueAt(colors.OnBase, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-{name}-pressed: {TokenCss.ValueAt(colors.Pressed, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-{name}-subtle: {TokenCss.ValueAt(colors.Subtle, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-{name}-on-subtle: {TokenCss.ValueAt(colors.OnSubtle, ContrastLevel.Standard)};");
    }

    [Fact]
    public void TextTiers_And_Chrome_AreEmitted()
    {
        var theme = PhotonTheme.Instance;
        Css.Should().Contain($"--eq-color-text-primary: {TokenCss.ValueAt(theme.TextPrimary, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-text-muted: {TokenCss.ValueAt(theme.TextMuted, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-focus: {TokenCss.ValueAt(theme.FocusRing, ContrastLevel.Standard)};");
        Css.Should().Contain($"--eq-color-scrim: {TokenCss.ValueAt(theme.Scrim, ContrastLevel.Standard)};");
        // Scrim is translucent — the hex must carry alpha.
        TokenCss.Value(theme.Scrim).Should().Contain("#0b0e1266");
    }

    [Fact]
    public void RadiusAndSpacing_MatchTheScales()
    {
        Css.Should().Contain("--eq-radius-md: 10px;");
        Css.Should().Contain("--eq-radius-lg: 14px;");
        Css.Should().Contain("--eq-space-s4: 16px;");
        Css.Should().Contain("--eq-space-s16: 64px;");
    }

    [Theory]
    [InlineData(TypeRole.Display, "font-size: clamp(28.9px, calc(23.8px + 0.6375 * var(--eq-rem)), 39.1px);", "font-weight: 800;")]
    [InlineData(TypeRole.Title, "font-size: clamp(12px, calc(4px + 1 * var(--eq-rem)), 32px);", "font-weight: 600;")]
    [InlineData(TypeRole.BodyM, "font-size: clamp(7.5px, calc(0.9375 * var(--eq-rem)), 30px);", "font-weight: 400;")]
    [InlineData(TypeRole.Caption, "font-size: clamp(6px, calc(0.75 * var(--eq-rem)), 24px);", "font-weight: 500;")]
    public void TypeRoleClasses_MatchTheScale(TypeRole role, string size, string weight)
    {
        var index = Css.IndexOf($".eq-type-{role.ToString().ToLowerInvariant()} {{", StringComparison.Ordinal);
        index.Should().BeGreaterThan(0);
        var block = Css.Substring(index, Css.IndexOf('}', index) - index);
        block.Should().Contain(size);
        block.Should().Contain(weight);
    }

    /// <summary>A word wider than its text breaks inside it, and a text is no wider than what holds it, whatever its role
    /// (#2912): one rule, which finds every role's class. What it does in a browser is
    /// `tests/e2e/tests/long-word.spec.ts`.</summary>
    [Theory]
    [MemberData(nameof(EveryTypeRole))]
    public void EveryTypeRole_BreaksAWordWiderThanItsBox(TypeRole role)
    {
        Css.Should().Contain("[class*=eq-type-]:where(:not(.eq-box)) { max-width: 100%; overflow-wrap: break-word; }");

        WebRealizer.Lower(new Text("word", role), PhotonTheme.Instance).Render().Attributes["class"]
            .Should().Contain("eq-type-", "the rule finds the text by it");
    }

    /// <summary>A box whose states change the type it hands down carries its role's class too (#3010), and is no text: held to
    /// the width of what holds it, it was cut where it is wider, and a state that widens it did not (#2912).</summary>
    [Fact]
    public void ABoxThatHandsItsTypeDown_IsNotHeldToWhatHoldsIt()
    {
        var box = new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(300),
            Hover = new StyleDiff { Type = PhotonTheme.Instance.Type(TypeRole.TitleSmall) },
        }, new Text("word"));

        WebRealizer.Lower(box, PhotonTheme.Instance).Render().Attributes["class"]!.Split(' ')
            .Should().Contain("eq-box").And.Contain(name => name.StartsWith("eq-type-"), "both classes are on it");
        Regex.Matches(Css, @"^\[class\*=eq-type-\](?<but>\S*) \{[^}]*max-width", RegexOptions.Multiline)
            .Should().ContainSingle("one rule holds a text to its room")
            .Which.Groups["but"].Value.Should().Be(":where(:not(.eq-box))", "and a box is no text");
    }

    [Fact]
    public void Elevation_EmitsShadowClasses_FromTheSpecs()
    {
        Css.Should().Contain(".eq-elevation-0 { box-shadow: none; }");
        var e3 = PhotonTheme.Instance.Elevation(3).Single();
        Css.Should().Contain($".eq-elevation-3 {{ box-shadow: {TokenCss.Shadow(e3)}; }}");
        TokenCss.Shadow(e3).Should().StartWith("0 6px 16px -2px light-dark(");
    }

    [Fact]
    public void Motion_EmitsDurationsAndCurves()
    {
        Css.Should().Contain("--eq-motion-fast: calc(100ms * var(--eq-motion, 1));");
        Css.Should().Contain("--eq-curve-standard: cubic-bezier(0.2, 0, 0, 1);");
        Css.Should().Contain("--eq-curve-accelerate: cubic-bezier(0.3, 0, 1, 1);");
    }

    /// <summary>
    /// The person's setting reaches every transition the SDK writes, its token sheet's included (#2673): each time is
    /// multiplied by a variable the query brings to none. A rule that took transitions away would reach the ones a page
    /// writes itself through HtmlElement too, so the sheet holds none.
    /// </summary>
    [Fact]
    public void ReduceMotion_BringsTheTimeOfEveryTransitionToNone_AndTakesNoTransitionAway()
    {
        var root = Css[Css.IndexOf(":root", StringComparison.Ordinal)..];
        root[..root.IndexOf('}')].Should().Contain("--eq-motion: 1;");
        Css.Should().Contain("@media (prefers-reduced-motion: reduce) { :root { --eq-motion: 0; } }");
        Css.Should().NotContain("transition: none");

        var declared = Regex.Matches(Css, "transition: ([^;}]+)").Select(match => match.Groups[1].Value).ToList();
        declared.Should().NotBeEmpty();
        declared.Select(list => Regex.Replace(list, @"calc\(\d+ms \* var\(--eq-motion, 1\)\)", ""))
            .Should().NotContain(list => Regex.IsMatch(list, @"\d+m?s\b"), "a time written bare is one the setting does not reach");

        // A transition also names its time (var(--eq-motion-base)), so what each name holds is read as well.
        var named = Regex.Matches(Css, @"--eq-motion-\w+: ([^;]+);").Select(match => match.Groups[1].Value).ToList();
        named.Should().HaveCount(3).And.OnlyContain(time => Regex.IsMatch(time, @"^calc\(\d+ms \* var\(--eq-motion, 1\)\)$"));
    }

    [Fact]
    public void Stylesheet_DeclaresItselfGenerated()
    {
        Css.Should().Contain("GENERATED from eQuantic.UI.Primitives design tokens");
    }
}
