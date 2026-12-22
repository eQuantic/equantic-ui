using BenchBoard.Harness.Cli;

namespace BenchBoard.Harness.Tests;

public sealed class RunPlanTests
{
    [Fact]
    public void TheMainMatrixIsFifteenCountedRoundsAfterTheWarmUp()
    {
        var plan = RunPlan.For(new RunOptions());

        Assert.Equal(16, plan.Rounds);
        Assert.Equal(30, plan.Repetitions);
        Assert.Equal([1, 10, 50], plan.Sessions);
        Assert.False(plan.HasDetail(1));
        Assert.True(plan.HasDetail(2));
        Assert.True(plan.HasDetail(4));
        Assert.False(plan.HasDetail(5));
    }

    [Fact]
    public void AQuickRunIsTwoRoundsAndNeverTheMainMatrix()
    {
        var plan = RunPlan.For(new RunOptions { Quick = true });

        Assert.Equal(2, plan.Rounds);
        Assert.True(plan.HasDetail(2));
        Assert.True(plan.Repetitions < 30);
    }

    [Fact]
    public void AnOptionOverridesAPlan()
    {
        var plan = RunPlan.For(RunOptions.Parse(["run", "--quick", "--rounds", "4", "--sessions", "1,2"]));

        Assert.Equal(4, plan.Rounds);
        Assert.Equal([1, 2], plan.Sessions);
    }
}
