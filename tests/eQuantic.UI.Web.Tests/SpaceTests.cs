using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="Space"/>: a step of the theme's scale or a literal number (#2448). The answers are the ones the design
/// measured with a probe of the same shape (<c>openspec/changes/spacing-is-a-theme-token/design.md</c>, decision 1), so
/// a change of the type that moves one of them says so here.
/// </summary>
public class SpaceTests
{
    private static Space Step(SpaceStep step, float factor = 1) => new(step, factor);

    [Fact]
    public void ANumber_IsALiteral_AndAnIntegerConvertsThroughFloat()
    {
        Space twelve = 12;
        Space half = 12.5f;

        twelve.Should().Be(new Space(SpaceStep.None, 12));
        half.Should().Be(new Space(SpaceStep.None, 12.5f));
    }

    [Fact]
    public void ADefault_IsTheLiteralZero()
    {
        default(Space).Should().Be(new Space(SpaceStep.None, 0));
        (default(Space) == 0).Should().BeTrue();
    }

    [Fact]
    public void ANullableLeftNull_FallsBackToALiteral_AsASlotsGapDoes()
    {
        Space? slot = null;

        var gap = slot ?? 12;

        gap.Should().Be(new Space(SpaceStep.None, 12));
    }

    [Fact]
    public void AStep_IsNotTheLiteralItResolvesToByDefault()
    {
        (Step(SpaceStep.S4) == 16).Should().BeFalse("a step means what the theme says, and a literal what it says");
        Step(SpaceStep.S4).Should().NotBe(new Space(SpaceStep.None, 16));
    }

    [Fact]
    public void AFactor_KeepsTheStep_AndNegatingKeepsItToo()
    {
        (2 * Step(SpaceStep.S2)).Should().Be(Step(SpaceStep.S2, 2));
        (Step(SpaceStep.S2) * 3).Should().Be(Step(SpaceStep.S2, 3));
        (-Step(SpaceStep.S2)).Should().Be(Step(SpaceStep.S2, -1));
        (2 * (Space)12).Should().Be(new Space(SpaceStep.None, 24), "a literal stays a literal");
    }

    /// <summary>The constants a slice still carries are today's, and are what <see cref="SpaceScale.Default"/> says.</summary>
    [Fact]
    public void EveryConstant_IsTheDefaultScalesValueForItsStep()
    {
        var scale = SpaceScale.Default;

        scale.S1.Should().Be(Space.S1);
        scale.S2.Should().Be(Space.S2);
        scale.S3.Should().Be(Space.S3);
        scale.S4.Should().Be(Space.S4);
        scale.S5.Should().Be(Space.S5);
        scale.S6.Should().Be(Space.S6);
        scale.S8.Should().Be(Space.S8);
        scale.S10.Should().Be(Space.S10);
        scale.S12.Should().Be(Space.S12);
        scale.S16.Should().Be(Space.S16);
        Space.Gutter.Should().Be(Space.S4);
    }

    [Fact]
    public void ARecordStructsEquality_ComparesStepAndFactor()
    {
        Step(SpaceStep.S2).Should().Be(Step(SpaceStep.S2));
        Step(SpaceStep.S2).Should().NotBe(Step(SpaceStep.S3));
        Step(SpaceStep.S2).Should().NotBe(Step(SpaceStep.S2, 2));
    }

    [Fact]
    public void IsLiteral_IsTrueForANumberAndFalseForAStep()
    {
        ((Space)12).IsLiteral.Should().BeTrue();
        default(Space).IsLiteral.Should().BeTrue();
        Step(SpaceStep.S4).IsLiteral.Should().BeFalse();
        (2 * Step(SpaceStep.S2)).IsLiteral.Should().BeFalse("a factor keeps the rung");
    }

    /// <summary>The operators are <c>with</c> expressions, so a member gained later (a distance that follows the window) survives them.</summary>
    [Fact]
    public void TheOperators_ChangeTheValueAndNothingElse()
    {
        var source = System.IO.File.ReadAllText(SourceOf("Space.cs"));

        source.Should().Contain("space with { Value = space.Value * factor }").And.Contain("space with { Value = -space.Value }");
        source.Should().NotContain("new(space.Step");
    }

    private static string SourceOf(string file, [System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "eQuantic.UI.Primitives", "Theme", file));
}
