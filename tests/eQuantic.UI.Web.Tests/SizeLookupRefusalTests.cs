using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// No lookup by size answers for a value it does not name (#2570). Ten of them ended in a discard arm that answered the
/// LARGEST rung, so a fifth size appended to the enum would have been drawn as the extra large, in silence.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): against the ladder as it was, <c>Sizing.Height((SizeVariant)255)</c> answered 56,
/// <c>PaddingX</c> 24, <c>Gap</c> 10, <c>Avatar</c> 56, <c>Radius</c> 10 and <c>HitTarget</c> 48.
/// </para>
/// </summary>
public class SizeLookupRefusalTests
{
    private const SizeVariant NoSize = (SizeVariant)255;

    /// <summary>Every function of <see cref="Sizing"/> that takes a size, found by reflection, so one added later is held
    /// too.</summary>
    [Fact]
    public void EveryFunctionOfSizingThatTakesASize_RefusesAValueOutsideTheEnum()
    {
        var functions = typeof(Sizing).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.GetParameters().FirstOrDefault()?.ParameterType == typeof(SizeVariant))
            .ToList();
        functions.Select(method => method.Name).Should().Contain(["Height", "Avatar", "AvatarInitials", "PaddingX", "Gap",
            "LabelSize", "Icon", "Radius", "HitTarget"]);

        var answered = new List<string>();
        foreach (var function in functions)
            foreach (var density in Enum.GetValues<Density>())
            {
                object[] arguments = function.GetParameters().Length == 2 ? [NoSize, density] : [NoSize];
                try
                {
                    answered.Add($"{function.Name}({density}) = {function.Invoke(null, arguments)}");
                }
                catch (TargetInvocationException thrown) when (thrown.InnerException is ArgumentOutOfRangeException)
                {
                }
            }

        answered.Should().BeEmpty("a value nobody named has no rung");
    }

    [Fact]
    public void EveryLadderAndTable_RefusesAValueOutsideTheEnum()
    {
        var ladder = new SizeLadder { Small = 1 };
        var bySize = () => ladder.Of(NoSize);
        var byDensity = () => new DensityLadder { Comfortable = ladder }.Of(NoSize, Density.Comfortable);
        var unstatedSide = () => new DensityLadder { Comfortable = ladder }.Of(NoSize, Density.Compact);
        var table = () => new SizeStyles().Of(NoSize);
        var distance = () => new SpaceLadder { Small = 1 }.Of(NoSize);
        var unstatedDistance = () => new SpaceDensityLadder { Comfortable = new SpaceLadder { Small = 1 } }.Of(NoSize, Density.Compact);

        bySize.Should().Throw<ArgumentOutOfRangeException>().Which.ActualValue.Should().Be(NoSize);
        byDensity.Should().Throw<ArgumentOutOfRangeException>();
        unstatedSide.Should().Throw<ArgumentOutOfRangeException>("a side that states nothing refuses it too");
        table.Should().Throw<ArgumentOutOfRangeException>().Which.ActualValue.Should().Be(NoSize);
        distance.Should().Throw<ArgumentOutOfRangeException>().Which.ActualValue.Should().Be(NoSize);
        unstatedDistance.Should().Throw<ArgumentOutOfRangeException>("a side that states nothing refuses it too");
    }

    [Fact]
    public void EverySizeHasItsOwnRungOfALadder()
    {
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            var ladder = new SizeLadder();
            typeof(SizeLadder).GetProperty(size.ToString())!.SetValue(ladder, 7f);

            ladder.Of(size).Should().Be(7, $"{size} reads its own member");
            foreach (var other in Enum.GetValues<SizeVariant>().Where(other => other != size))
                ladder.Of(other).Should().BeNull($"{size}'s member is not {other}'s");
            SizeLadder.Merge(new SizeLadder(), ladder)!.Of(size).Should().Be(7, $"{size} survives a merge");
            SizeLadder.Merge(ladder, new SizeLadder())!.Of(size).Should().Be(7, $"{size} is kept from beneath");
        }
    }

    [Fact]
    public void EverySizeHasItsOwnRungOfALadderOfDistances()
    {
        var step = new Space(SpaceStep.S3, 1);
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            var ladder = new SpaceLadder();
            typeof(SpaceLadder).GetProperty(size.ToString())!.SetValue(ladder, step);

            ladder.Of(size).Should().Be(step, $"{size} reads its own member");
            Enum.GetValues<SizeVariant>().Where(other => ladder.Of(other) is not null).Should().Equal(size);
            SpaceLadder.Merge(new SpaceLadder(), ladder)!.Of(size).Should().Be(step, $"{size} survives a merge");
            SpaceLadder.Merge(ladder, new SpaceLadder())!.Of(size).Should().Be(step, $"{size} is kept from beneath");
        }
    }

    [Fact]
    public void AnOutlineTakesTheSizesWidth_OnEverySideThatHasOne_InEveryState()
    {
        var look = new PartStyle
        {
            Border = new ThemeBorder(1, ColorRole.Border),
            Hover = new PartDiff { Border = new ThemeBorder(1, ColorRole.BorderStrong) },
            Focus = new PartDiff { Elevation = 1 },
            Disabled = new PartDiff { Border = new ThemeBorder(1, ColorRole.TextMuted) },
            Pressed = new PartDiff
            {
                Border = new ThemeBorder(new ThemeBorderSide(1, ColorRole.Border), default, default, default),
            },
        };

        var wide = look.WithOutlineWidth(3);

        wide.Border!.Value.Start.Width.Should().Be(3);
        wide.Border!.Value.Bottom.Width.Should().Be(3);
        wide.Hover!.Border!.Value.Top.Width.Should().Be(3);
        wide.Hover.Border!.Value.Top.Color.Should().Be((ThemeColor)ColorRole.BorderStrong, "the colour is the state's own");
        wide.Disabled!.Border!.Value.End.Width.Should().Be(3);
        wide.Focus.Should().BeSameAs(look.Focus, "a state with no border is as it was");
        wide.Pressed!.Border!.Value.Start.Width.Should().Be(3);
        wide.Pressed.Border!.Value.Top.IsNone.Should().BeTrue("a side with no width keeps none");

        new PartStyle { Elevation = 2 }.WithOutlineWidth(3).Should().Be(new PartStyle { Elevation = 2 },
            "a look with no border has none at any size");
    }

    /// <summary>A width no border can have is refused by every look, the ones that state no border included.</summary>
    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void AnOutlineWidthNoBorderCanHave_IsRefused(float width)
    {
        var plain = () => new PartStyle().WithOutlineWidth(width);

        plain.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("Width");
    }

    /// <summary>A state added to a look is widened with it: the populated one was not, once both had landed (#3010).</summary>
    [Fact]
    public void AnOutlineWidth_ReachesTheBorderOfEveryState()
    {
        var states = typeof(PartStyle).GetProperties().Where(property => property.PropertyType == typeof(PartDiff)).ToList();
        states.Select(state => state.Name).Should().Contain([nameof(PartStyle.Hover), nameof(PartStyle.Populated)]);
        var look = new PartStyle();
        foreach (var state in states) state.SetValue(look, new PartDiff { Border = new ThemeBorder(1, ColorRole.Border) });

        var wide = look.WithOutlineWidth(3);

        states.Should().OnlyContain(state => ((PartDiff)state.GetValue(wide)!).Border!.Value.Start.Width == 3);
    }

    [Fact]
    public void AWidthNoBorderCanHave_IsRefused()
    {
        var negative = () => new ThemeBorder(1, ColorRole.Border).WithWidth(-1);
        var onNoSide = () => default(ThemeBorder).WithWidth(-1);

        negative.Should().Throw<ArgumentOutOfRangeException>();
        onNoSide.Should().Throw<ArgumentOutOfRangeException>();
    }
}
