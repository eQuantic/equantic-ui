using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="VariantStyles"/> (#2568): a part look per variant and one laid under them all, held to <see cref="Variant"/> by
/// reflection so a variant appended later fails here until it has its member.
/// </summary>
public class VariantStylesTests
{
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
                All = new PartStyle { Role = TypeRole.Label, BorderWidth = 1 },
            };
            var member = typeof(VariantStyles).GetProperty(variant.ToString())!;
            member.SetValue(table, new PartStyle { BorderWidth = 2 });

            var look = table.Of(variant);

            look.BorderWidth.Should().Be(2, $"{variant}: its own member is laid over All");
            look.Role.Should().Be(TypeRole.Label, $"{variant}: what its member leaves is All's");
            foreach (var other in Enum.GetValues<Variant>().Where(other => other != variant))
                table.Of(other).BorderWidth.Should().NotBe(2, $"{variant}'s member is not {other}'s");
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
            Outline = new PartStyle { BorderWidth = 1, Hover = new PartDiff { Elevation = 1 } },
        };
        var over = new VariantStyles
        {
            Outline = new PartStyle { Hover = new PartDiff { Elevation = 2, Opacity = 0.5f } },
            Ghost = new PartStyle { Elevation = 3 },
        };

        var merged = VariantStyles.Merge(under, over)!;

        merged.All.Should().Be(under.All);
        merged.Outline!.BorderWidth.Should().Be(1, "what the look laid over leaves is the one under's");
        merged.Outline.Hover.Should().Be(new PartDiff { Elevation = 2, Opacity = 0.5f });
        merged.Ghost!.Elevation.Should().Be(3);
        VariantStyles.Merge(null, null).Should().BeNull();
        VariantStyles.Merge(under, null).Should().BeSameAs(under);
        VariantStyles.Merge(null, over).Should().BeSameAs(over);
    }
}
