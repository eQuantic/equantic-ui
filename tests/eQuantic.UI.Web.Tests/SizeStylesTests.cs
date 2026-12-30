using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="SizeStyles"/> (#2570): a part look per size and one laid under them all, held to <see cref="SizeVariant"/> by
/// reflection so a size appended later fails here until it has its member, and merged as <see cref="VariantStyles"/> is,
/// the nearest layer winning whole.
/// </summary>
public class SizeStylesTests
{
    private static ThemeBorder Line(float width) => new(width, ColorRole.Border);

    [Fact]
    public void ThereIsOneMemberPerSize_AndNoOtherButAll()
    {
        var members = typeof(SizeStyles).GetProperties().Where(p => p.PropertyType == typeof(PartStyle))
            .Select(p => p.Name).ToList();

        members.Should().BeEquivalentTo(Enum.GetNames<SizeVariant>().Append(nameof(SizeStyles.All)),
            "a size with no member cannot state its look, and a member with no size is never read");
    }

    [Fact]
    public void EverySize_ReadsItsOwnMember_LaidOverAll()
    {
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            var table = new SizeStyles { All = new PartStyle { Role = TypeRole.Label, IconSize = 16 } };
            typeof(SizeStyles).GetProperty(size.ToString())!.SetValue(table, new PartStyle { IconSize = 32 });

            var look = table.Of(size);

            look.IconSize.Should().Be(32, $"{size}: its own member is laid over All");
            look.Role.Should().Be(TypeRole.Label, $"{size}: what its member leaves is All's");
            foreach (var other in Enum.GetValues<SizeVariant>().Where(other => other != size))
                table.Of(other).IconSize.Should().Be(16, $"{size}'s member is not {other}'s");
        }
    }

    [Fact]
    public void ASizeThatStatesNothing_IsTheEmptyLook_NeverNull()
    {
        new SizeStyles().Of(SizeVariant.XSmall).Should().Be(new PartStyle());
        new SizeStyles { All = new PartStyle { Elevation = 1 } }.Of(SizeVariant.XSmall).Elevation.Should().Be(1);
    }

    private static readonly SizeStyles Beneath = new()
    {
        All = new PartStyle { Background = ColorRole.Border, Border = Line(9) },
        Small = new PartStyle { Background = ColorRole.Base, Pressed = new PartDiff { Elevation = 1 } },
        XSmall = new PartStyle { Padding = EdgeInsets.Symmetric(6, 0) },
    };

    [Fact]
    public void Merge_LaysEachPartLookOverTheOnesBeneath_MemberByMember()
    {
        var over = new SizeStyles
        {
            Small = new PartStyle { Pressed = new PartDiff { Elevation = 2, Opacity = 0.5f } },
            Large = new PartStyle { Elevation = 3 },
        };

        var merged = SizeStyles.Merge(Beneath, over)!;

        merged.All.Should().Be(Beneath.All);
        merged.Small!.Background.Should().Be((ThemeBrush)ColorRole.Base, "what the look laid over leaves is the one under's");
        merged.Small.Pressed.Should().Be(new PartDiff { Elevation = 2, Opacity = 0.5f });
        merged.Large!.Elevation.Should().Be(3);
        merged.XSmall.Should().Be(Beneath.XSmall);
        SizeStyles.Merge(null, null).Should().BeNull();
        SizeStyles.Merge(Beneath, null).Should().BeSameAs(Beneath);
        SizeStyles.Merge(null, over).Should().BeSameAs(over);
    }

    [Fact]
    public void AMemberStatedForEverySize_BeatsWhatTheLayerBeneathStatesForOne()
    {
        var all = new SizeStyles { All = new PartStyle { Background = ColorRole.Surface, Padding = EdgeInsets.Symmetric(12, 0) } };
        var merged = SizeStyles.Merge(Beneath, all)!;

        merged.Of(SizeVariant.Small).Background.Should().Be((ThemeBrush)ColorRole.Surface);
        merged.Of(SizeVariant.XSmall).Padding.Should().Be(EdgeInsets.Symmetric(12, 0));
    }

    [Fact]
    public void LookOf_ReadsOneSizeAsTheMergedTablesDo()
    {
        var over = new SizeStyles { All = new PartStyle { Border = Line(2) }, Small = new PartStyle { Elevation = 4 } };

        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            SizeStyles.LookOf(Beneath, over, size).Should().Be(SizeStyles.Merge(Beneath, over)!.Of(size), $"{size}");
            SizeStyles.LookOf(null, over, size).Should().Be(over.Of(size), $"{size}");
            SizeStyles.LookOf(Beneath, null, size).Should().Be(Beneath.Of(size), $"{size}");
            SizeStyles.LookOf(over, over, size).Should().Be(over.Of(size), $"{size}: a table that is both layers is read once");
        }
        SizeStyles.LookOf(null, null, SizeVariant.Small).Should().Be(new PartStyle());
    }
}
