using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Editors;

namespace BenchBoard.Harness.Tests.Editors;

public sealed class EditorOptionsTests
{
    [Fact]
    public void TheMainMatrixIsFifteenCountedRoundsAfterTheWarmUpAndAQuickOneIsLess()
    {
        Assert.Equal(new EditorPlan(16, 3), EditorPlan.For(RunOptions.Parse(["run", "--editors"])));
        Assert.Equal(new EditorPlan(2, 1), EditorPlan.For(RunOptions.Parse(["run", "--editors", "--quick"])));
        Assert.Equal(new EditorPlan(4, 3), EditorPlan.For(RunOptions.Parse(["run", "--editors", "--rounds", "4"])));
    }

    [Fact]
    public void ALabelledSetupIsNeverPublished()
    {
        Assert.Equal("defaults", RunOptions.Parse(["run", "--editors", "--setup", "defaults"]).Setup);
        Assert.Throws<ArgumentException>(() => RunOptions.Parse(["run", "--editors", "--setup", "defaults", "--publish"]));
        Assert.Throws<ArgumentException>(() => RunOptions.Parse(["run", "--editors", "--setup", "mine"]));
    }
}
