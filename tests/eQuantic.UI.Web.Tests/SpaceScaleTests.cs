using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="SpaceScale"/>: what a theme says its spacing rungs are, and what a <see cref="Space"/> resolves to on
/// it (#2448). A step is its rung times the factor, a literal is itself on every scale.
/// </summary>
public class SpaceScaleTests
{
    private static readonly SpaceStep[] Rungs = Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None).ToArray();

    [Fact]
    public void EveryStepOnTheDefault_ResolvesToTodaysConstant()
    {
        var today = new Dictionary<SpaceStep, float>
        {
            [SpaceStep.S1] = Space.S1, [SpaceStep.S2] = Space.S2, [SpaceStep.S3] = Space.S3, [SpaceStep.S4] = Space.S4,
            [SpaceStep.S5] = Space.S5, [SpaceStep.S6] = Space.S6, [SpaceStep.S8] = Space.S8, [SpaceStep.S10] = Space.S10,
            [SpaceStep.S12] = Space.S12, [SpaceStep.S16] = Space.S16,
        };

        Rungs.Should().BeEquivalentTo(today.Keys, "a rung added to the enum needs its constant here, and its value in the scale");
        foreach (var step in Rungs)
            SpaceScale.Default.Resolve(new Space(step, 1)).Should().Be(today[step], step.ToString());
    }

    [Fact]
    public void EveryStepOnAGridOfSix_IsItsNumberTimesSix()
    {
        var six = SpaceScale.OnGrid(6);

        foreach (var step in Rungs)
            six.Resolve(new Space(step, 1)).Should().Be((int)step * 6, step.ToString());
        six.Resolve(new Space(SpaceStep.S4, 1)).Should().Be(24);
    }

    [Fact]
    public void AGridOfFour_IsTheDefault_SoTwoScalesCompareByTheirNumbers()
    {
        SpaceScale.OnGrid(4).Should().Be(SpaceScale.Default);
        SpaceScale.OnGrid(6).Should().NotBe(SpaceScale.Default);
    }

    [Fact]
    public void ALiteral_IsItselfOnEveryScale()
    {
        foreach (var scale in new[] { SpaceScale.Default, SpaceScale.OnGrid(6), SpaceScale.OnGrid(8) })
            scale.Resolve(12).Should().Be(12);
    }

    [Fact]
    public void AFactor_MultipliesTheRung_AndANegativeOnePullsItBack()
    {
        var six = SpaceScale.OnGrid(6);

        six.Resolve(2 * new Space(SpaceStep.S2, 1)).Should().Be(24, "two of a 12dp rung");
        six.Resolve(-new Space(SpaceStep.S2, 1)).Should().Be(-12);
    }

    /// <summary>Where a distance is resolved is a parameter every resolver takes (#1039): the two cases that exist ignore it.</summary>
    [Fact]
    public void TheResolvers_TakeWhereTheyResolve_AndIgnoreItForTodaysTwoCases()
    {
        var six = SpaceScale.OnGrid(6);
        var narrow = new LayoutMetrics { WindowWidth = 320 };
        var wide = new LayoutMetrics { WindowWidth = 1600 };

        foreach (var at in new[] { default, narrow, wide })
        {
            six.Resolve(new Space(SpaceStep.S4, 1), at).Should().Be(24);
            six.Resolve(12, at).Should().Be(12);
            six.Of(SpaceStep.S2, at).Should().Be(12);
        }
        new LayoutMetrics().WindowWidth.Should().BeNull("a target that knows no window says so");
    }

    [Fact]
    public void ANoneStep_IsNoRung()
    {
        var ask = () => SpaceScale.Default.Of(SpaceStep.None);

        ask.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void ResolvedInsets_SumsItsSides()
    {
        var insets = new ResolvedInsets(1, 2, 4, 8);

        insets.Horizontal.Should().Be(5);
        insets.Vertical.Should().Be(10);
    }
}
