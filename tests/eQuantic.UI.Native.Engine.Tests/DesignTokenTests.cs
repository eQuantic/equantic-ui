using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Spec-fidelity tests for the Photon design tokens (docs/design/Photon DS - Foundations.dc.html).
/// Values are transcriptions — these tests pin them against the document AND recompute the WCAG
/// claims ("ratios verified computationally", §01) so a palette edit that breaks accessibility
/// fails the build, not a review.
/// </summary>
public class DesignTokenTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    // ---- WCAG 2.x contrast math (relative luminance over sRGB) ----------------------------------
    private static double Luminance(Color c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static double Contrast(Color a, Color b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        var (hi, lo) = la >= lb ? (la, lb) : (lb, la);
        return (hi + 0.05) / (lo + 0.05);
    }

    /// <summary>
    /// Every mode at every contrast level: the claims below run once per level (Foundations §01,
    /// "Contrast levels"). At More every pair is held to the WCAG 2 targets that level promises,
    /// measured on the strictest ground: 7:1 for every OnBase or OnSubtle pair, 12, 9 and 7 for
    /// Primary, Secondary and Muted text, 3:1 and 4.5:1 for Border and BorderStrong.
    /// </summary>
    public static IEnumerable<object[]> Appearances() =>
        from mode in new[] { ThemeMode.Light, ThemeMode.Dark }
        from level in Enum.GetValues<ContrastLevel>()
        select new object[] { mode, level };

    public static IEnumerable<object[]> FilledVariants() =>
        from variant in new[] { Variant.Primary, Variant.Secondary, Variant.Destructive, Variant.Success, Variant.Warning, Variant.Info }
        from appearance in Appearances()
        select new object[] { variant, appearance[0], appearance[1] };

    /// <summary>What a label on a fill or a Subtle has to clear at each level. Medium has the floors of More:
    /// the handoff defines two levels, so Photon's palette answers at Medium what it answers at More.</summary>
    private static double PairTarget(ContrastLevel level) => level switch
    {
        ContrastLevel.Standard => 4.5,
        ContrastLevel.Medium or ContrastLevel.More => 7.0,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "a level this test names no floor for"),
    };

    [Theory]
    [MemberData(nameof(FilledVariants))]
    public void OnBase_AgainstBase_MeetsItsLevel(Variant variant, ThemeMode mode, ContrastLevel level)
    {
        var colors = Theme.Colors(variant);
        Contrast(colors.OnBase.Resolve(mode, level), colors.Base.Resolve(mode, level)).Should().BeGreaterThanOrEqualTo(
            PairTarget(level), $"§01 claims every OnBase/Base pair clears its level ({variant}, {mode}, {level})");
        // Pressed keeps the same OnBase content — it must stay readable on the pressed fill too.
        Contrast(colors.OnBase.Resolve(mode, level), colors.Pressed.Resolve(mode, level))
            .Should().BeGreaterThanOrEqualTo(PairTarget(level));
    }

    [Theory]
    [MemberData(nameof(FilledVariants))]
    public void OnSubtle_AgainstSubtle_MeetsItsLevel(Variant variant, ThemeMode mode, ContrastLevel level)
    {
        var colors = Theme.Colors(variant);
        Contrast(colors.OnSubtle.Resolve(mode, level), colors.Subtle.Resolve(mode, level))
            .Should().BeGreaterThanOrEqualTo(PairTarget(level));
    }

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void TextTiers_AgainstSurface_MeetTheirClaims(ThemeMode mode)
    {
        var surface = Theme.Surface.Resolve(mode, ContrastLevel.Standard);
        Contrast(Theme.TextPrimary.Resolve(mode, ContrastLevel.Standard), surface).Should().BeGreaterThanOrEqualTo(7.0, "§01 claims AAA");
        Contrast(Theme.TextSecondary.Resolve(mode, ContrastLevel.Standard), surface).Should().BeGreaterThanOrEqualTo(7.0, "§01 claims AAA");
        Contrast(Theme.TextMuted.Resolve(mode, ContrastLevel.Standard), surface).Should().BeGreaterThanOrEqualTo(4.5, "§01 claims AA");
    }

    /// <summary>
    /// At More, and at Medium, which answers what More answers: each text tier on the strictest of
    /// Background, Surface and SurfaceSubtle, and each border on the strictest of the two grounds a
    /// border sits on, Background and Surface.
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.Light, ContrastLevel.More)]
    [InlineData(ThemeMode.Dark, ContrastLevel.More)]
    [InlineData(ThemeMode.Light, ContrastLevel.Medium)]
    [InlineData(ThemeMode.Dark, ContrastLevel.Medium)]
    public void AtMoreAndMedium_TextAndBorders_MeetTheTargetsOnTheStrictestGround(ThemeMode mode, ContrastLevel more)
    {
        var page = new[] { Theme.Background, Theme.Surface, Theme.SurfaceSubtle }.Select(t => t.Resolve(mode, more)).ToArray();
        var chrome = new[] { Theme.Background, Theme.Surface }.Select(t => t.Resolve(mode, more)).ToArray();
        double Lowest(ColorToken token, Color[] grounds) => grounds.Min(ground => Contrast(token.Resolve(mode, more), ground));

        Lowest(Theme.TextPrimary, page).Should().BeGreaterThanOrEqualTo(12.0, "More claims 12:1 for Primary");
        Lowest(Theme.TextSecondary, page).Should().BeGreaterThanOrEqualTo(9.0, "More claims 9:1 for Secondary");
        Lowest(Theme.TextMuted, page).Should().BeGreaterThanOrEqualTo(7.0, "More claims 7:1 for Muted");
        Lowest(Theme.Border, chrome).Should().BeGreaterThanOrEqualTo(3.0, "More claims 3:1 for Border");
        Lowest(Theme.BorderStrong, chrome).Should().BeGreaterThanOrEqualTo(4.5, "More claims 4.5:1 for BorderStrong");
    }

    [Theory]
    [MemberData(nameof(Appearances))]
    public void Link_AgainstBackground_MeetsAA(ThemeMode mode, ContrastLevel level)
    {
        Contrast(Theme.LinkColor.Resolve(mode, level), Theme.Background.Resolve(mode, level))
            .Should().BeGreaterThanOrEqualTo(4.5, "§01 audits Link as text on Background");
    }

    /// <summary>
    /// A token without a More pair paints its Standard one at More, and one with a pair paints it:
    /// the resolution the realizers read, held where its two answers can be told apart.
    /// </summary>
    [Fact]
    public void ATokenWithoutAMorePair_ResolvesToStandard_AtMore()
    {
        Theme.TextPrimary.DiffersAtMore.Should().BeFalse("the handoff leaves Primary text where it is");
        Theme.TextPrimary.Resolve(ThemeMode.Dark, ContrastLevel.More).Should().Be(Theme.TextPrimary.Dark);

        Theme.TextMuted.Resolve(ThemeMode.Light, ContrastLevel.More).Should().Be(Color.FromRgb(0x47, 0x52, 0x61));
        Theme.TextMuted.Resolve(ThemeMode.Dark, ContrastLevel.More).Should().Be(Color.FromRgb(0xC5, 0xD1, 0xDF));
        Theme.TextMuted.Resolve(ThemeMode.Light, ContrastLevel.Standard).Should().Be(Color.FromRgb(0x5F, 0x6B, 0x7A));

        var stated = new ColorToken(Color.White, Color.Black).WithMore(Color.White, Color.Black);
        stated.Should().Be(new ColorToken(Color.White, Color.Black),
            "a More pair equal to the Standard one is the Standard one, so equality reads the token");
    }

    // ---- Value pins (transcription guards) --------------------------------------------------------
    [Fact]
    public void BrandAnchors_ArePinned()
    {
        // eQuantic blue drives Primary; light Primary IS the brand hex. The dark legs are the values
        // the APCA gate re-solved on 2026-09-23 (DesignTokenApcaTests, Foundations §01).
        Theme.Colors(Variant.Primary).Base.Light.Should().Be(Color.FromRgb(0x00, 0x50, 0xA0));
        Theme.Colors(Variant.Primary).Base.Dark.Should().Be(Color.FromRgb(0x76, 0xBA, 0xFF));
        // Success anchors eQuantic green, darkened in light mode to clear AA (§01).
        Theme.Colors(Variant.Success).Base.Light.Should().Be(Color.FromRgb(0x3B, 0x7A, 0x22));
        Theme.Colors(Variant.Success).Base.Dark.Should().Be(Color.FromRgb(0x89, 0xC5, 0x62));
    }

    [Fact]
    public void Secondary_SubtleAndOnSubtle_EqualBasePair()
    {
        var colors = Theme.Colors(Variant.Secondary);
        colors.Subtle.Should().Be(colors.Base, "§01: Secondary is already subtle");
        colors.OnSubtle.Should().Be(colors.OnBase);
    }

    [Fact]
    public void DerivedVariants_AreTransparentWithSurfaceSubtlePressed()
    {
        foreach (var variant in new[] { Variant.Outline, Variant.Ghost })
        {
            var colors = Theme.Colors(variant);
            colors.Base.Light.A.Should().Be(0);
            colors.OnBase.Should().Be(Theme.TextPrimary);
            colors.Pressed.Should().Be(Theme.SurfaceSubtle, "§01: derived pressed = SurfaceSubtle");
        }
        // Link is NOT one of them, and asserting that it was is what hid a missing token. The
        // handoff's colour rules call it "the audited exception": its Base is INK, used as text on
        // Surface, and its Pressed is the darker ink the text swaps to. Reading "Link never fills"
        // as "Link's slots are empty" left #00427F out of the theme entirely, so the pressed text
        // swap had nothing to swap to — and nothing failed, because this test said so.
        var link = Theme.Colors(Variant.Link);
        link.Base.Should().Be(Theme.LinkColor, "the ink lives in Base — the audited exception");
        link.OnBase.Should().Be(Theme.LinkColor);
        link.Pressed.Should().NotBe(link.Base, "the pressed ink is a DARKER ink, not an absence");
        link.Subtle.Light.A.Should().Be(0, "what Link never has is a FILL, which is the Subtle slot");
    }

    [Fact]
    public void SpacingScale_IsThe4dpLadder()
    {
        new[] { Space.S1, Space.S2, Space.S3, Space.S4, Space.S5, Space.S6, Space.S8, Space.S10, Space.S12, Space.S16 }
            .Should().Equal(4, 8, 12, 16, 20, 24, 32, 40, 48, 64);
    }

    [Fact]
    public void RadiusScale_MatchesSpec()
    {
        new[] { Radius.Xs, Radius.Sm, Radius.Md, Radius.Lg, Radius.Xl }.Should().Equal(4, 6, 10, 14, 20);
        Radius.Full.Should().BeGreaterThan(100, "Full relies on the engine's min(w,h)/2 clamp");
    }

    [Theory]
    [InlineData(TypeRole.Display, 34, 40, FontWeight.ExtraBold, 0.3f, 1.15f)]
    [InlineData(TypeRole.Heading, 28, 34, FontWeight.Bold, 0.5f, 1.4f)]
    [InlineData(TypeRole.Title, 20, 26, FontWeight.SemiBold, 0.8f, 1.6f)]
    [InlineData(TypeRole.BodyL, 17, 24, FontWeight.Regular, 1f, 2f)]
    [InlineData(TypeRole.BodyM, 15, 20, FontWeight.Regular, 1f, 2f)]
    [InlineData(TypeRole.Label, 13, 16, FontWeight.SemiBold, 1f, 2f)]
    [InlineData(TypeRole.Caption, 12, 16, FontWeight.Medium, 1f, 2f)]
    public void TypeScale_MatchesSpec(TypeRole role, float size, float line, FontWeight weight, float growth, float clamp)
    {
        var style = Theme.Type(role);
        style.Size.Should().Be(size);
        style.LineHeight.Should().Be(line);
        style.Weight.Should().Be(weight);
        style.Scaling.Kind.Should().Be(TypeScalingKind.Linear);
        style.Scaling.Growth.Should().Be(growth);
        style.Scaling.Ceiling.Should().Be(clamp);
    }

    [Fact]
    public void DynamicType_GrowsByTheRolesOwnGrowthAndStopsAtItsCeiling_WithNoStep()
    {
        // BodyL grows fully to ×2 (the handoff's column stops at 34 = 17 × 2), and is not rounded to a half dp.
        Theme.Type(TypeRole.BodyL).ScaledSize(TypeScale.Proportional(1.3f)).Should().BeApproximately(22.1f, 1e-5f);
        Theme.Type(TypeRole.BodyL).ScaledSize(TypeScale.Proportional(2f)).Should().Be(34f);
        Theme.Type(TypeRole.BodyL).ScaledSize(TypeScale.Proportional(3f)).Should().Be(34f, "past the ceiling it holds");
        // Display grows by 0.3: 34 × (1 + 0.3 × 0.3) = 37.06, up to its ceiling of 34 × 1.15 = 39.1.
        Theme.Type(TypeRole.Display).ScaledSize(TypeScale.Proportional(1.3f)).Should().BeApproximately(37.06f, 1e-4f);
        Theme.Type(TypeRole.Display).ScaledSize(TypeScale.Proportional(2f)).Should().BeApproximately(39.1f, 1e-4f);
        Theme.Type(TypeRole.Title).ScaledSize(TypeScale.Proportional(3f)).Should().Be(32f);
    }

    [Theory]
    [InlineData(1, 1, 3, 0, 26, 115)]    // E1: 10% light, 45% dark
    [InlineData(2, 2, 8, 0, 31, 122)]    // E2: 12% / 48%
    [InlineData(3, 6, 16, -2, 41, 133)]  // E3: 16% / 52%
    [InlineData(4, 12, 28, -4, 51, 143)] // E4: 20% / 56%
    [InlineData(5, 20, 44, -6, 66, 158)] // E5: 26% / 62%
    public void Elevation_MatchesSpec(int level, float offsetY, float blur, float spread, byte lightAlpha, byte darkAlpha)
    {
        var shadow = Theme.Elevation(level).Should().ContainSingle().Subject;
        shadow.OffsetX.Should().Be(0);
        shadow.Inner.Should().BeFalse();
        shadow.OffsetY.Should().Be(offsetY);
        shadow.Blur.Should().Be(blur);
        shadow.Spread.Should().Be(spread);
        shadow.Color.Light.A.Should().Be(lightAlpha);
        shadow.Color.Dark.A.Should().Be(darkAlpha);
        shadow.Color.Dark.R.Should().Be(0, "dark shadows are pure black");
    }

    [Fact]
    public void ElevationZero_IsNone()
    {
        Theme.Elevation(0).Should().BeEmpty("E0 is 'none + border'");
    }

    [Fact]
    public void Motion_DurationsAndExitRule()
    {
        Motion.FastMs.Should().Be(100);
        Motion.BaseMs.Should().Be(200);
        Motion.SlowMs.Should().Be(300);
        Motion.ExitFor(Motion.SlowMs).Should().Be(200, "exit = ⅔ of enter");
        Curve.Standard.Should().Be(new Curve(0.2f, 0, 0, 1));
        SpringSpec.Default.Should().Be(new SpringSpec(380, 34, 1));
    }

    [Fact]
    public void HoverDerivation_IsTheChannelMidpoint_PerLeg()
    {
        // §10: hover fill = midpoint of Base → Pressed, derived — never a sixth slot. The math is
        // per-channel with .5 rounding UP, alpha included: what color-mix(in srgb, A 50%, B)
        // lands on, so the interim handwritten CSS and the SDK paint the identical color.
        Color.FromRgba(0, 0, 0, 0).MidpointWith(Color.FromRgba(1, 1, 1, 255))
            .Should().Be(Color.FromRgba(1, 1, 1, 128));

        var primary = Theme.Colors(Variant.Primary);
        primary.Hover.Light.Should().Be(Color.FromRgb(0x00, 0x49, 0x90),
            "midpoint of #0050A0 → #00427F");
        primary.Hover.Dark.Should().Be(Color.FromRgb(0x89, 0xC4, 0xFF),
            "midpoint of #76BAFF → #9BCDFF");
    }
}
