using System.Runtime.CompilerServices;

namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// One concept is written once. A change to it should find ONE place, and a concept written twice
/// leaves a second place the change does not find: the runtime's <c>index.ts</c> and its internal
/// aggregator listed the same exports in two files, two modules of the web realizer carried the same
/// gesture state machine, two C# inputs the same parsing, and each copy drifted from the other the
/// first time one of them was edited (#2198).
/// <para>
/// This measures it. A window is six consecutive lines of code, with blank lines, comments and
/// imports left out and the names of locals compared by where they first appear
/// (<see cref="RepeatedWindows"/> says exactly what is normalized); the hand-written TypeScript of
/// the runtime and the C# the transpiled twins are written from are compared, and a window that
/// appears in two places is a repetition. The twins' own TypeScript is not measured: it repeats
/// what its C# repeats, and the C# is where it is fixed.
/// </para>
/// <para>
/// What the tree already holds is in <c>repeated-code.baseline.txt</c>, by pair of files and count of
/// windows, and it may only SHRINK, as <c>one-type-per-file.baseline.txt</c> does. A pair that is not
/// in it, or shares more windows than it records, fails here naming both places, file and line.
/// The fix is to make the two places one implementation that both use; if they are not the same
/// concept (two things that happen to read alike), the pair is added BY HAND with the reason, which
/// the regenerator (<c>EQ_UPDATE_REPEATED_CODE_BASELINE=1</c>, for a removal) never writes.
/// </para>
/// </summary>
public class NoRepeatedCodeTests
{
    private const string UpdateVariable = "EQ_UPDATE_REPEATED_CODE_BASELINE";

    [Fact]
    public void TheCodeThatIsWrittenTwiceOnlyEverLeavesTheBaseline()
    {
        var baseline = new RepetitionBaseline(BaselinePath());
        var measured = new RepeatedWindows().Find(new RepetitionSources(RepoRoot()).Read());

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            baseline.Regenerate(measured);
            return;
        }

        var verdict = baseline.Judge(measured);
        Assert.True(verdict.Unlisted.Count == 0,
            $"Code is written in two places and the pair is not in the baseline. Make both places one "
            + "implementation that both use. If they are not the same concept, add the pair to the "
            + "baseline BY HAND with the count and the reason:\n  "
            + string.Join("\n  ", verdict.Unlisted));
        Assert.True(verdict.Grown.Count == 0,
            "A pair already in the baseline shares more code than it did. Being listed is an exception "
            + "for the windows that were measured, not a licence for the next one:\n  "
            + string.Join("\n  ", verdict.Grown));
        Assert.True(verdict.Shrunk.Count == 0,
            $"{verdict.Shrunk.Count} pair(s) shrank or are gone, which is the point. Regenerate "
            + $"({UpdateVariable}=1) so the number moves on record:\n  "
            + string.Join("\n  ", verdict.Shrunk));
        Assert.True(verdict.Unexplained.Count == 0,
            "A baseline entry with no reason is an exemption nobody decided. Say why the pair is one "
            + $"thing, or \"{RepetitionBaseline.Unjudged}\" if nobody has decided yet:\n  "
            + string.Join("\n  ", verdict.Unexplained));
    }

    private static string BaselinePath([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "repeated-code.baseline.txt");

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "..", ".."));
}
