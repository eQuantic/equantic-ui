using BenchBoard.Harness.Reporting;

namespace BenchBoard.Harness.Tests;

public sealed class ReadmeSectionTests
{
    [Fact]
    public void OnlyWhatLiesBetweenTheMarkersIsReplaced()
    {
        var readme = $"before\n{ReadmeSummary.Open}\nold\nlines\n{ReadmeSummary.Close}\nafter\n";

        var written = new ReadmeSection().Apply(readme, "new");

        Assert.Equal($"before\n{ReadmeSummary.Open}\nnew\n{ReadmeSummary.Close}\nafter\n", written);
    }

    [Fact]
    public void AReadmeWithoutTheMarkersIsAnErrorAndNeverSilentlyUnfilled()
    {
        Assert.Throws<InvalidOperationException>(() => new ReadmeSection().Apply("no markers here", "new"));
        Assert.Throws<InvalidOperationException>(() => new ReadmeSection().Apply($"{ReadmeSummary.Close} {ReadmeSummary.Open}", "new"));
    }

    [Fact]
    public void FillingTwiceChangesNothingTheSecondTime()
    {
        var once = new ReadmeSection().Apply($"{ReadmeSummary.Open}\n{ReadmeSummary.Close}", "figures");

        Assert.Equal(once, new ReadmeSection().Apply(once, "figures"));
    }
}
