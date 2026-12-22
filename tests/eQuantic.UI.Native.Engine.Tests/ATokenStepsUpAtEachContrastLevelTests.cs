using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A colour token states a pair at each contrast level its design language defines (#2480): Medium beside
/// More, in either order, a level it does not state answering the nearest one it does, equality that reads
/// what the token paints, and every derivation keeping all six legs. The scenarios are the ones of the
/// <c>design-system</c> spec ("A token states a pair at each level", "Two tokens are equal when they paint the
/// same", "A token derived from another keeps every level").
/// </summary>
public class ATokenStepsUpAtEachContrastLevelTests
{
    private static readonly Color A = Color.FromRgb(0x10, 0x20, 0x30);
    private static readonly Color B = Color.FromRgb(0xE0, 0xD0, 0xC0);
    private static readonly Color C = Color.FromRgb(0x11, 0x44, 0x77);
    private static readonly Color D = Color.FromRgb(0xAA, 0xBB, 0xCC);
    private static readonly Color E = Color.FromRgb(0x01, 0x02, 0x03);
    private static readonly Color F = Color.FromRgb(0xFE, 0xFD, 0xFC);

    /// <summary>A token whose six legs are six different colours.</summary>
    private static ColorToken SixLegs() => new ColorToken(A, B).WithMedium(C, D).WithMore(E, F);

    [Fact]
    public void ContrastLevel_Medium_IsAppendedAfterMore()
    {
        ((byte)ContrastLevel.Standard).Should().Be(0);
        ((byte)ContrastLevel.More).Should().Be(1);
        ((byte)ContrastLevel.Medium).Should().Be(2, "the numbers are the order the levels arrived in, never an order of contrast");
    }

    [Fact]
    public void WithMedium_AndWithMore_GiveTheSameTokenInEitherOrder()
    {
        var mediumFirst = new ColorToken(A, B).WithMedium(C, D).WithMore(E, F);
        var moreFirst = new ColorToken(A, B).WithMore(E, F).WithMedium(C, D);

        moreFirst.Should().Be(mediumFirst);
        foreach (var token in new[] { mediumFirst, moreFirst })
        {
            token.Resolve(ThemeMode.Light, ContrastLevel.Medium).Should().Be(C);
            token.Resolve(ThemeMode.Light, ContrastLevel.More).Should().Be(E);
        }
    }

    [Fact]
    public void ATokenThatStatesOnlyMore_AnswersItAtMedium()
    {
        var token = new ColorToken(A, B).WithMore(E, F);

        token.Resolve(ThemeMode.Light, ContrastLevel.Medium).Should().Be(E);
        token.Resolve(ThemeMode.Dark, ContrastLevel.Medium).Should().Be(F);
        token.MediumLight.Should().Be(E);
        token.DiffersAtMedium.Should().BeFalse("its middle level has no pair of its own");
    }

    [Fact]
    public void ATokenThatStatesOnlyMedium_NeverDropsBackToStandardAtMore()
    {
        var token = new ColorToken(A, B).WithMedium(C, D);

        token.Resolve(ThemeMode.Light, ContrastLevel.More).Should().Be(C).And.NotBe(A);
        token.Resolve(ThemeMode.Dark, ContrastLevel.More).Should().Be(D);
        token.MoreLight.Should().Be(C);
        token.DiffersAtMore.Should().BeTrue();
    }

    [Fact]
    public void ATokenThatStepsUpAtMoreAlone_KeepsItsMediumPairAtStandard()
    {
        var token = new ColorToken(A, B).WithMedium(A, B).WithMore(E, F);

        token.Resolve(ThemeMode.Light, ContrastLevel.Standard).Should().Be(A);
        token.Resolve(ThemeMode.Light, ContrastLevel.Medium).Should().Be(A);
        token.Resolve(ThemeMode.Light, ContrastLevel.More).Should().Be(E);
        new ColorToken(A, B).WithMore(E, F).WithMedium(A, B).Should().Be(token);
    }

    [Fact]
    public void AMoreLegStatedEqualToItsStandardOne_IsNotReplacedByTheMediumLeg()
    {
        var token = new ColorToken(A, B).WithMore(A, F).WithMedium(C, D);

        token.Resolve(ThemeMode.Light, ContrastLevel.More).Should().Be(A, "the More pair was stated, its light leg included");
        token.Resolve(ThemeMode.Dark, ContrastLevel.More).Should().Be(F);
        token.Resolve(ThemeMode.Light, ContrastLevel.Medium).Should().Be(C);
    }

    [Fact]
    public void ATokenThatStatesNothingAboveStandard_PaintsStandardAtEveryLevel()
    {
        var token = new ColorToken(A, B);

        foreach (var level in Enum.GetValues<ContrastLevel>())
        {
            token.Resolve(ThemeMode.Light, level).Should().Be(A, level.ToString());
            token.Resolve(ThemeMode.Dark, level).Should().Be(B, level.ToString());
        }
        token.DiffersAtMore.Should().BeFalse();
        token.DiffersAtMedium.Should().BeFalse();
    }

    [Fact]
    public void ALegAccessor_AnswersWhatResolveAnswers()
    {
        var token = SixLegs();

        token.MediumLight.Should().Be(token.Resolve(ThemeMode.Light, ContrastLevel.Medium));
        token.MediumDark.Should().Be(token.Resolve(ThemeMode.Dark, ContrastLevel.Medium));
        token.MoreLight.Should().Be(token.Resolve(ThemeMode.Light, ContrastLevel.More));
        token.MoreDark.Should().Be(token.Resolve(ThemeMode.Dark, ContrastLevel.More));
    }

    // ---- equality -----------------------------------------------------------------------------

    private sealed record Holder(ColorToken Token);

    [Fact]
    public void AMediumPairStatedEqualToTheMoreOne_EqualsATokenThatStatesNone()
    {
        var stated = new ColorToken(A, B).WithMore(E, F).WithMedium(E, F);
        var plain = new ColorToken(A, B).WithMore(E, F);

        stated.Should().Be(plain);
        (stated == plain).Should().BeTrue();
        stated.GetHashCode().Should().Be(plain.GetHashCode());
        new Holder(stated).Should().Be(new Holder(plain));
        EqualityComparer<ColorToken>.Default.Equals(stated, plain).Should().BeTrue();
        object.Equals(stated, plain).Should().BeTrue();
        new Dictionary<ColorToken, int> { [stated] = 1 }.Should().ContainKey(plain);
    }

    [Fact]
    public void AMoreLegStatedEqualToStandard_EqualsThePlainToken()
    {
        new ColorToken(A, B).WithMore(A, B).Should().Be(new ColorToken(A, B));
        new ColorToken(A, B).WithMore(A, B).GetHashCode().Should().Be(new ColorToken(A, B).GetHashCode());
    }

    [Fact]
    public void ATokenBuiltAnewFromWhatAnotherAnswers_EqualsIt()
    {
        foreach (var token in new[]
                 {
                     SixLegs(),
                     new ColorToken(A, B).WithMore(E, F),
                     new ColorToken(A, B).WithMedium(C, D),
                     new ColorToken(A, B).WithMedium(A, B).WithMore(E, F),
                     new ColorToken(A, B).WithMedium(C, D).WithMore(A, B),
                 })
        {
            var again = new ColorToken(token.Light, token.Dark)
                .WithMore(token.MoreLight, token.MoreDark)
                .WithMedium(token.MediumLight, token.MediumDark);

            again.Should().Be(token);
            again.GetHashCode().Should().Be(token.GetHashCode());
        }
    }

    [Fact]
    public void TokensThatDifferAtOneLevel_AreNotEqual()
    {
        var one = new ColorToken(A, B).WithMedium(C, D).WithMore(E, F);
        var other = new ColorToken(A, B).WithMedium(C, Color.FromRgb(1, 1, 1)).WithMore(E, F);

        other.Should().NotBe(one);
        (other != one).Should().BeTrue();
    }

    // ---- derivation ---------------------------------------------------------------------------

    private static Color[] Legs(ColorToken token) =>
        [token.Light, token.Dark, token.MoreLight, token.MoreDark, token.MediumLight, token.MediumDark];

    [Fact]
    public void WithOpacity_KeepsEverySixLegsAtHalfItsAlpha()
    {
        var token = SixLegs();
        var half = token.WithOpacity(0.5f);

        Legs(half).Should().Equal(Legs(token).Select(leg => leg.WithOpacity(0.5f)));
        half.DiffersAtMedium.Should().BeTrue();
    }

    [Fact]
    public void MidpointWith_KeepsEverySixLegs()
    {
        var token = SixLegs();
        var other = new ColorToken(Color.FromRgb(0, 0, 0), Color.FromRgb(10, 0, 0))
            .WithMedium(Color.FromRgb(20, 0, 0), Color.FromRgb(30, 0, 0))
            .WithMore(Color.FromRgb(40, 0, 0), Color.FromRgb(50, 0, 0));
        var middle = token.MidpointWith(other);

        Legs(middle).Should().Equal(Legs(token).Zip(Legs(other), (mine, theirs) => mine.MidpointWith(theirs)));
    }

    /// <summary>
    /// Every public member of <see cref="ColorToken"/> that answers a <see cref="ColorToken"/>, found by
    /// reflection and asked of a token whose six legs are six colours: the answer's six legs differ too, so a
    /// member added later that builds a token from fewer legs fails here without anyone naming it.
    /// </summary>
    [Fact]
    public void EveryMemberThatAnswersAToken_KeepsAllSixLegsApart()
    {
        var other = new ColorToken(Color.FromRgb(0, 0, 0), Color.FromRgb(10, 0, 0))
            .WithMedium(Color.FromRgb(20, 0, 0), Color.FromRgb(30, 0, 0))
            .WithMore(Color.FromRgb(40, 0, 0), Color.FromRgb(50, 0, 0));
        var members = typeof(ColorToken)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => method.ReturnType == typeof(ColorToken) && !method.IsSpecialName)
            .ToArray();

        members.Select(member => member.Name).Should().Contain(["WithOpacity", "MidpointWith", "WithMore", "WithMedium"],
            "the reflection has to find the members it is here to ask");
        foreach (var member in members)
        {
            var colors = new[] { Color.FromRgb(200, 1, 1), Color.FromRgb(201, 2, 2) };
            var next = 0;
            var arguments = member.GetParameters().Select(parameter => parameter.ParameterType switch
            {
                var type when type == typeof(float) => (object)0.5f,
                var type when type == typeof(ColorToken) => other,
                var type when type == typeof(Color) => colors[next++ % colors.Length],
                var type => throw new InvalidOperationException($"{member.Name} takes a {type.Name}, which this test does not know how to hand."),
            }).ToArray();

            var answer = (ColorToken)member.Invoke(member.IsStatic ? null : SixLegs(), member.IsStatic ? [SixLegs(), .. arguments] : arguments)!;

            Legs(answer).Distinct().Should().HaveCount(6, $"{member.Name} has to keep every one of the six legs it was asked of");
        }
    }

    // ---- reference tones ----------------------------------------------------------------------

    [Fact]
    public void ReferenceTones_AtMedium_AreDerivedAgainstTheSurfacesMediumLegs()
    {
        var surface = new ColorToken(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x12, 0x12, 0x12))
            .WithMore(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x00, 0x00, 0x00))
            .WithMedium(Color.FromRgb(0xF4, 0xE8, 0xD0), Color.FromRgb(0x40, 0x40, 0x48));
        var hues = new[] { new ColorToken(Color.FromRgb(0x4C, 0xAF, 0x50), Color.FromRgb(0x80, 0xC0, 0x80)) };

        var tones = ReferenceTones.Derive(hues, surface);

        tones.Should().ContainSingle().Which.DiffersAtMedium.Should().BeTrue("the surface's Medium legs are its own, and so are the tone's");
        foreach (var (mode, level) in new[] { (ThemeMode.Light, ContrastLevel.Medium), (ThemeMode.Dark, ContrastLevel.Medium),
                     (ThemeMode.Light, ContrastLevel.More), (ThemeMode.Dark, ContrastLevel.More),
                     (ThemeMode.Light, ContrastLevel.Standard), (ThemeMode.Dark, ContrastLevel.Standard) })
            Contrast(tones[0].Resolve(mode, level), surface.Resolve(mode, level))
                .Should().BeGreaterThanOrEqualTo(ReferenceTones.MinimumTextContrast, $"{mode} at {level}");
    }

    /// <summary>WCAG 2's contrast ratio between two colours as painted, alpha ignored.</summary>
    private static double Contrast(Color a, Color b)
    {
        static double Luminance(Color c)
        {
            static double Channel(byte v)
            {
                var s = v / 255.0;
                return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }
        var (high, low) = Luminance(a) >= Luminance(b) ? (Luminance(a), Luminance(b)) : (Luminance(b), Luminance(a));
        return (high + 0.05) / (low + 0.05);
    }
}
