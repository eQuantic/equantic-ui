using eQuantic.UI.Material;
using eQuantic.UI.Material.ColorScience;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The roles Material publishes (#2464) hold Google's values, under Google's names. A role is published only with
/// the value Google's baseline scheme gives it, read on the day from Google's own files:
/// <list type="bullet">
///   <item>Material Web, <c>docs/theming/color.md</c>, which names the roles
///   (https://github.com/material-components/material-web/blob/main/docs/theming/color.md, read 2026-12-19);</item>
///   <item>its light and dark baseline schemes, the tokens of "Design system: Google Material 3, Version 34.0.21",
///   each role naming its palette and tone
///   (https://github.com/material-components/material-web/blob/main/tokens/versions/latest/sass/_md-sys-color.scss
///   and <c>_md-sys-color__dark.scss</c>, read 2026-12-19, last changed by commit 763a973 on 2026-04-06);</item>
///   <item>the baseline palette those tones are read from
///   (https://github.com/material-components/material-web/blob/main/tokens/versions/latest/sass/_md-ref-palette.scss,
///   read 2026-12-19);</item>
///   <item>for a seeded theme, the tone Google's scheme reads per role
///   (https://github.com/material-foundation/material-color-utilities/blob/main/typescript/dynamiccolor/color_spec_2021.ts,
///   read 2026-12-19).</item>
/// </list>
/// One value differed and was corrected here: each on-container role in the light scheme is tone 30 in Google's
/// current scheme (on-primary-container #4F378B, on-secondary-container #4A4458, on-tertiary-container #633B48,
/// on-error-container #8C1D18), where the package carried tone 10 (#21005D, #1D192B, #31111D, #410E0B), the value of
/// Material Web's older token set (<c>tokens/versions/v0_192/_md-sys-color.scss</c>).
/// </summary>
public class MaterialColorRolesTests
{
    /// <summary>Each role: Google's baseline value and the tone of its palette it is, light then dark.</summary>
    public static TheoryData<string, uint, int, uint, int> GooglesBaseline => new()
    {
        { nameof(MaterialColorRoles.Surface), 0xFEF7FF, 98, 0x141218, 6 },
        { nameof(MaterialColorRoles.OnSurface), 0x1D1B20, 10, 0xE6E0E9, 90 },
        { nameof(MaterialColorRoles.SurfaceVariant), 0xE7E0EC, 90, 0x49454F, 30 },
        { nameof(MaterialColorRoles.OnSurfaceVariant), 0x49454F, 30, 0xCAC4D0, 80 },
        { nameof(MaterialColorRoles.Outline), 0x79747E, 50, 0x938F99, 60 },
        { nameof(MaterialColorRoles.OutlineVariant), 0xCAC4D0, 80, 0x49454F, 30 },
        { nameof(MaterialColorRoles.InverseSurface), 0x322F35, 20, 0xE6E0E9, 90 },
        { nameof(MaterialColorRoles.InverseOnSurface), 0xF5EFF7, 95, 0x322F35, 20 },
        { nameof(MaterialColorRoles.SurfaceContainerLow), 0xF7F2FA, 96, 0x1D1B20, 10 },
        { nameof(MaterialColorRoles.SurfaceContainer), 0xF3EDF7, 94, 0x211F26, 12 },
        { nameof(MaterialColorRoles.SurfaceContainerHigh), 0xECE6F0, 92, 0x2B2930, 17 },
        { nameof(MaterialColorRoles.SurfaceContainerHighest), 0xE6E0E9, 90, 0x36343B, 22 },
        { nameof(MaterialColorRoles.Primary), 0x6750A4, 40, 0xD0BCFF, 80 },
        { nameof(MaterialColorRoles.OnPrimary), 0xFFFFFF, 100, 0x381E72, 20 },
        { nameof(MaterialColorRoles.PrimaryContainer), 0xEADDFF, 90, 0x4F378B, 30 },
        { nameof(MaterialColorRoles.OnPrimaryContainer), 0x4F378B, 30, 0xEADDFF, 90 },
        { nameof(MaterialColorRoles.Secondary), 0x625B71, 40, 0xCCC2DC, 80 },
        { nameof(MaterialColorRoles.OnSecondary), 0xFFFFFF, 100, 0x332D41, 20 },
        { nameof(MaterialColorRoles.SecondaryContainer), 0xE8DEF8, 90, 0x4A4458, 30 },
        { nameof(MaterialColorRoles.OnSecondaryContainer), 0x4A4458, 30, 0xE8DEF8, 90 },
        { nameof(MaterialColorRoles.Tertiary), 0x7D5260, 40, 0xEFB8C8, 80 },
        { nameof(MaterialColorRoles.OnTertiary), 0xFFFFFF, 100, 0x492532, 20 },
        { nameof(MaterialColorRoles.TertiaryContainer), 0xFFD8E4, 90, 0x633B48, 30 },
        { nameof(MaterialColorRoles.OnTertiaryContainer), 0x633B48, 30, 0xFFD8E4, 90 },
        { nameof(MaterialColorRoles.Error), 0xB3261E, 40, 0xF2B8B5, 80 },
        { nameof(MaterialColorRoles.OnError), 0xFFFFFF, 100, 0x601410, 20 },
        { nameof(MaterialColorRoles.ErrorContainer), 0xF9DEDC, 90, 0x8C1D18, 30 },
        { nameof(MaterialColorRoles.OnErrorContainer), 0x8C1D18, 30, 0xF9DEDC, 90 },
    };

    private static Color Rgb(uint hex) => Color.FromRgb((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);

    private static ColorToken Role(MaterialColorRoles roles, string name) =>
        (ColorToken)typeof(MaterialColorRoles).GetProperty(name)!.GetValue(roles)!;

    /// <summary>The tones of the table above, for a scheme whose palettes are a seed's.</summary>
    public static TheoryData<string, int, int> GooglesTones()
    {
        var tones = new TheoryData<string, int, int>();
        foreach (var row in GooglesBaseline)
            tones.Add((string)row[0], (int)row[2], (int)row[4]);
        return tones;
    }

    /// <summary>The baseline theme publishes each role at Google's baseline value, in each mode, and that value is
    /// the tone of the palette Google's token names (which holds the table to itself: a value copied into the wrong
    /// row lands on another tone).</summary>
    [Theory]
    [MemberData(nameof(GooglesBaseline))]
    public void TheBaselinesRole_IsGooglesBaselineValue(string role, uint light, int lightTone, uint dark, int darkTone)
    {
        var token = Role(MaterialTheme.Instance.Value<MaterialColorRoles>(), role);

        token.Resolve(ThemeMode.Light, ContrastLevel.Standard).Should().Be(Rgb(light), $"{role}, light, is Google's #{light:X6}");
        token.Resolve(ThemeMode.Dark, ContrastLevel.Standard).Should().Be(Rgb(dark), $"{role}, dark, is Google's #{dark:X6}");
        Hct.FromColor(Rgb(light)).Tone.Should().BeApproximately(lightTone, 1.0, $"Google's {role}, light, is tone {lightTone}");
        Hct.FromColor(Rgb(dark)).Tone.Should().BeApproximately(darkTone, 1.0, $"Google's {role}, dark, is tone {darkTone}");
    }

    /// <summary>
    /// A seeded theme's role reads the tone Google's scheme gives that role, in each mode: the tone is the colour's
    /// lightness, which the palette keeps whatever the seed's hue, so it is measured on the colour itself.
    /// </summary>
    [Theory]
    [MemberData(nameof(GooglesTones))]
    public void ASeededRole_IsTheToneGooglesSchemeGivesIt(string role, int lightTone, int darkTone)
    {
        var token = Role(MaterialTheme.FromSeed(Rgb(0x0050A0)).Value<MaterialColorRoles>(), role);

        Hct.FromColor(token.Resolve(ThemeMode.Light, ContrastLevel.Standard)).Tone
            .Should().BeApproximately(lightTone, 1.0, $"{role}, light, is tone {lightTone}");
        Hct.FromColor(token.Resolve(ThemeMode.Dark, ContrastLevel.Standard)).Tone
            .Should().BeApproximately(darkTone, 1.0, $"{role}, dark, is tone {darkTone}");
    }

    /// <summary>The record holds the roles the table above holds and no other: a role is published only with the
    /// value read from Google's scheme.</summary>
    [Fact]
    public void TheRecord_HoldsNoRoleWithoutGooglesValue()
    {
        var published = typeof(MaterialColorRoles).GetProperties().Select(property => property.Name);

        published.Should().BeEquivalentTo(GooglesBaseline.Select(row => (string)row[0]),
            "every role Material publishes is compared with Google's baseline scheme, and none is added without it");
        published.Should().NotContain(["Success", "Warning", "Info"], "they are the SDK's colours, not Material's roles");
    }

    /// <summary>
    /// The vocabulary draws what the record publishes: a container's content colour is on-container, so the
    /// correction of the light on-container tones reaches what every Material component paints, not only the record.
    /// </summary>
    [Fact]
    public void TheVocabulary_ReadsTheRolesTheRecordPublishes()
    {
        foreach (var theme in new[] { MaterialTheme.Instance, MaterialTheme.FromSeed(Rgb(0x0050A0)) })
        {
            var roles = theme.Value<MaterialColorRoles>();

            theme.Colors(Variant.Primary).Should().BeEquivalentTo(new
            {
                Base = roles.Primary, OnBase = roles.OnPrimary, Subtle = roles.PrimaryContainer, OnSubtle = roles.OnPrimaryContainer,
            });
            theme.Colors(Variant.Destructive).OnSubtle.Should().Be(roles.OnErrorContainer);
            theme.Background.Should().Be(roles.Surface);
            theme.Surface.Should().Be(roles.SurfaceContainerLow);
            theme.TextInverse.Should().Be(roles.InverseOnSurface);
            theme.Notice!.ToastFill.Should().Be(roles.InverseSurface, "M3's snackbar is filled with inverse-surface");
            theme.Card!.FilledColor.Should().Be(roles.SurfaceContainerHighest, "M3's filled card is surface-container-highest");
        }
    }

    /// <summary>A seed other than the baseline's answers roles other than the baseline's, and each theme answers its
    /// own record, the same instance on every read.</summary>
    [Fact]
    public void ASeededTheme_PublishesTheRolesOfItsSeed()
    {
        var baseline = MaterialTheme.Instance.Value<MaterialColorRoles>();
        var blue = MaterialTheme.FromSeed(Rgb(0x0050A0));

        blue.Value<MaterialColorRoles>().Primary.Should().NotBe(baseline.Primary);
        blue.Value<MaterialColorRoles>().Should().BeSameAs(blue.Value<MaterialColorRoles>());
        MaterialTheme.Instance.Values.All.Should().Equal([baseline, MaterialTheme.Instance.Value<MaterialTypeScale>()],
            "Material carries two records, its roles and its type scale");
    }
}
