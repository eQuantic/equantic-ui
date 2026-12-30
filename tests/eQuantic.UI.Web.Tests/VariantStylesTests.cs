using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="VariantStyles"/> (#2568): a part look per variant and one laid under them all, held to <see cref="Variant"/> by
/// reflection so a variant appended later fails here until it has its member.
/// </summary>
public class VariantStylesTests
{
    private static ThemeBorder Line(float width) => new(width, ColorRole.Border);

    [Fact]
    public void ThereIsOneMemberPerVariant_AndNoOtherButAll()
    {
        var members = typeof(VariantStyles).GetProperties().Where(p => p.PropertyType == typeof(PartStyle))
            .Select(p => p.Name).ToList();

        members.Should().BeEquivalentTo(Enum.GetNames<Variant>().Append(nameof(VariantStyles.All)),
            "a variant with no member cannot state its recipe, and a member with no variant is never read");
    }

    [Fact]
    public void EveryVariant_ReadsItsOwnMember_LaidOverAll()
    {
        foreach (var variant in Enum.GetValues<Variant>())
        {
            var table = new VariantStyles
            {
                All = new PartStyle { Role = TypeRole.Label, Border = Line(1) },
            };
            var member = typeof(VariantStyles).GetProperty(variant.ToString())!;
            member.SetValue(table, new PartStyle { Border = Line(2) });

            var look = table.Of(variant);

            look.Border!.Value.Start.Width.Should().Be(2, $"{variant}: its own member is laid over All");
            look.Role.Should().Be(TypeRole.Label, $"{variant}: what its member leaves is All's");
            foreach (var other in Enum.GetValues<Variant>().Where(other => other != variant))
                (table.Of(other).Border?.Start.Width).Should().NotBe(2, $"{variant}'s member is not {other}'s");
        }
    }

    [Fact]
    public void AVariantThatStatesNothing_IsTheEmptyLook_NeverNull()
    {
        new VariantStyles().Of(Variant.Ghost).Should().Be(new PartStyle());
        new VariantStyles { All = new PartStyle { Elevation = 1 } }.Of(Variant.Ghost).Elevation.Should().Be(1);
    }

    [Fact]
    public void Every_PutsTheLookInEveryVariant_AndLeavesAllToWhoseverLaidItOver()
    {
        var look = new PartStyle { Elevation = 4 };
        var table = VariantStyles.Every(look);

        foreach (var variant in Enum.GetValues<Variant>()) table.Of(variant).Should().BeSameAs(look);
        table.All.Should().BeNull();
    }

    [Fact]
    public void Merge_LaysEachPartLookOverTheOnesBeneath_MemberByMember()
    {
        var under = new VariantStyles
        {
            All = new PartStyle { Role = TypeRole.Label },
            Outline = new PartStyle { Border = Line(1), Hover = new PartDiff { Elevation = 1 } },
        };
        var over = new VariantStyles
        {
            Outline = new PartStyle { Hover = new PartDiff { Elevation = 2, Opacity = 0.5f } },
            Ghost = new PartStyle { Elevation = 3 },
        };

        var merged = VariantStyles.Merge(under, over)!;

        merged.All.Should().Be(under.All);
        merged.Outline!.Border!.Value.Start.Width.Should().Be(1, "what the look laid over leaves is the one under's");
        merged.Outline.Hover.Should().Be(new PartDiff { Elevation = 2, Opacity = 0.5f });
        merged.Ghost!.Elevation.Should().Be(3);
        VariantStyles.Merge(null, null).Should().BeNull();
        VariantStyles.Merge(under, null).Should().BeSameAs(under);
        VariantStyles.Merge(null, over).Should().BeSameAs(over);
    }

    // ---- the nearest layer wins whole (#2568's review) -----------------------------------------------------------------

    private static readonly VariantStyles Beneath = new()
    {
        All = new PartStyle { Background = ColorRole.Border, Border = Line(9) },
        Primary = new PartStyle { Background = ColorRole.Base },
        Link = new PartStyle { Padding = EdgeInsets.Symmetric(6, 0) },
        Outline = new PartStyle { Border = Line(1) },
    };

    [Theory]
    [InlineData(Variant.Primary, "background")]
    [InlineData(Variant.Link, "padding")]
    [InlineData(Variant.Outline, "borderWidth")]
    public void AMemberStatedForEveryVariant_BeatsWhatTheLayerBeneathStatesForOne(Variant variant, string member)
    {
        var all = new VariantStyles
        {
            All = new PartStyle { Background = ColorRole.Surface, Padding = EdgeInsets.Symmetric(12, 0), Border = Line(3) },
        };

        var look = VariantStyles.Merge(Beneath, all)!.Of(variant);

        switch (member)
        {
            case "background": look.Background.Should().Be((ThemeBrush)ColorRole.Surface, "the theme's 'every kind' is nearer than the SDK's primary"); break;
            case "padding": look.Padding.Should().Be(EdgeInsets.Symmetric(12, 0), "the theme's padding for every kind is nearer than the SDK's for the link"); break;
            default: look.Border!.Value.Start.Width.Should().Be(3, "the theme's outline width for every kind is nearer than the SDK's for the outline"); break;
        }
    }

    [Fact]
    public void ALayersOwnVariant_BeatsItsAll_AndTheLayerBeneathsOwnBeatsItsAll()
    {
        var over = new VariantStyles
        {
            All = new PartStyle { Background = ColorRole.Surface },
            Primary = new PartStyle { Background = ColorRole.TextMuted },
        };
        var merged = VariantStyles.Merge(Beneath, over)!;

        merged.Of(Variant.Primary).Background.Should().Be((ThemeBrush)ColorRole.TextMuted, "over's own member is the nearest");
        merged.Of(Variant.Ghost).Background.Should().Be((ThemeBrush)ColorRole.Surface, "over's All beats beneath's All");
        VariantStyles.Merge(Beneath, null)!.Of(Variant.Primary).Background.Should().Be((ThemeBrush)ColorRole.Base,
            "beneath's own member beats beneath's All, as it did");
    }

    [Fact]
    public void ThreeLayers_AreTheLayersLaidOneOverTheOtherForEveryVariant()
    {
        var middle = new VariantStyles { All = new PartStyle { Background = ColorRole.Surface, Elevation = 2 }, Link = new PartStyle { Elevation = 4 } };
        var near = new VariantStyles { Primary = new PartStyle { Padding = EdgeInsets.All(5) }, All = new PartStyle { Border = Line(2) } };

        var merged = VariantStyles.Merge(VariantStyles.Merge(Beneath, middle), near)!;
        var other = VariantStyles.Merge(Beneath, VariantStyles.Merge(middle, near))!;

        foreach (var variant in Enum.GetValues<Variant>())
        {
            var reference = PartStyle.Merge(PartStyle.Merge(Beneath.Of(variant), middle.Of(variant)), near.Of(variant));
            merged.Of(variant).Should().Be(reference, $"{variant}: the layers read one over the other");
            other.Of(variant).Should().Be(reference, $"{variant}: and grouping them differently reads the same");
        }
        merged.Of(Variant.Link).Elevation.Should().Be(4);
        merged.Of(Variant.Primary).Background.Should().Be((ThemeBrush)ColorRole.Surface, "the middle layer's All beats the beneath's Primary");
        merged.Of(Variant.Primary).Padding.Should().Be(EdgeInsets.All(5));
    }

    /// <summary>A component reads the one variant it draws (#2568): the same look as the two tables merged, for every variant
    /// and whichever of the two is missing or is the other.</summary>
    [Fact]
    public void LookOf_ReadsOneVariant_AsTheTwoTablesMergedReadIt()
    {
        var near = new VariantStyles
        {
            All = new PartStyle { Background = ColorRole.Surface, Hover = new PartDiff { Elevation = 2 } },
            Primary = new PartStyle { Border = Line(3) },
            Link = new PartStyle { Role = TypeRole.Caption },
        };
        VariantStyles?[] tables = [null, Beneath, near, new VariantStyles()];

        foreach (var under in tables)
            foreach (var over in tables)
                foreach (var variant in Enum.GetValues<Variant>())
                    VariantStyles.LookOf(under, over, variant).Should().Be(
                        VariantStyles.Merge(under, over)?.Of(variant) ?? new PartStyle(),
                        $"{variant}, table {Array.IndexOf(tables, over)} over table {Array.IndexOf(tables, under)}");
    }
}
