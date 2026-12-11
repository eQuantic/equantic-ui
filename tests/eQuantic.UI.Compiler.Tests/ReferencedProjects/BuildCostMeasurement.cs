using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// What a tree costs to build, as the tests that hold a package's cost to a record measure it (#2207): the fastest of a few
/// cold builds, the fastest of as many saves of one page, and the WORK of the last of each, which eqc counts and no
/// machine's load moves.
/// </summary>
internal static class BuildCostMeasurement
{
    /// <summary>How many builds of one tree the time is the fastest of.</summary>
    public const int Samples = 3;

    /// <summary>How far above its record a build's time may go before a test fails: an order of magnitude, the perf
    /// harness's rule for a time read on any machine (<c>SpreadsheetPerfTests</c>). Twice the record, the first bound,
    /// failed main on shared runners (#2237): a save of the formula package's page read 1396 ms against twice 654.</summary>
    public const double Alarm = 10;

    /// <summary>How many times the cost of a save without a package the same save may cost with it, when the page saved reaches
    /// none of the package (#2224). The save compiles the page alone, takes the modules of what the other pages reached as
    /// the build before wrote them, and checks the package's files and reads its registrations: a few times a build that
    /// has no package to check, where it was fifty times and more.</summary>
    public const double UnrelatedSaveMultiple = 3;

    /// <summary>What a save with a package may cost beyond <see cref="UnrelatedSaveMultiple"/> of the one without, in
    /// milliseconds: the saves are tens of milliseconds, where a multiple alone would hold a build that lost two milliseconds
    /// to a loaded machine to a bound a few milliseconds wide.</summary>
    public const double UnrelatedSaveSlack = 30;

    /// <summary>What a tree cost: the fastest cold build and the fastest save of the page, in milliseconds, and the work of
    /// the last of each, read while the solution is still on disk.</summary>
    public sealed record Cost(double Cold, double Warm, int Modules, int ModulesWrittenCold, int ModulesWrittenSaved,
        IReadOnlyList<string> CompiledSaved, int ReferencedTypesCompiledSaved);

    /// <summary>Builds <paramref name="solution"/> cold, then saves <paramref name="file"/> of <paramref name="project"/> with
    /// the text <paramref name="saved"/> gives for each save, and rebuilds as a served eqc does.</summary>
    public static Cost Measure(Solution solution, string project, string file, Func<int, string> saved)
    {
        Built? coldBuilt = null, warmBuilt = null;
        var cold = new List<double>();
        var warm = new List<double>();
        // A first build to take the JIT's cost out of the ones that are measured.
        solution.Build().Failed.Should().BeFalse();
        for (var sample = 0; sample < Samples; sample++)
        {
            solution.RemoveWhatWasWritten();
            coldBuilt = solution.Build();
            coldBuilt.Failed.Should().BeFalse(coldBuilt.Errors);
            cold.Add(coldBuilt.Elapsed.TotalMilliseconds);
        }
        var previous = coldBuilt!;
        for (var sample = 0; sample < Samples; sample++)
        {
            solution.Write(project, file, saved(sample));
            (warmBuilt, var wasWarm) = solution.Rebuild(previous);
            wasWarm.Should().BeTrue("only the text of a file changed");
            warmBuilt.Failed.Should().BeFalse(warmBuilt.Errors);
            warm.Add(warmBuilt.Elapsed.TotalMilliseconds);
            previous = warmBuilt;
        }
        return new Cost(cold.Min(), warm.Min(), coldBuilt!.Modules.Count(), coldBuilt.AppBuild.ModulesWritten,
            warmBuilt!.AppBuild.ModulesWritten, [.. warmBuilt.AppBuild.CompiledFiles], warmBuilt.AppBuild.ReferencedTypesCompiled);
    }
}
