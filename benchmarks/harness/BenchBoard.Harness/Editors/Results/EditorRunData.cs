using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors.Results;

/// <summary>Everything a run of the editors wrote, read back: what its report is made of.</summary>
public sealed record EditorRunData(
    RunMetadata Metadata,
    EditorRunFacts Facts,
    EditorParityResult Parity,
    EnvironmentInfo Environment,
    IReadOnlyList<EditorRound> Rounds)
{
    public static EditorRunData Load(RunFolder folder)
    {
        var json = new Json();
        return new EditorRunData(json.Read<RunMetadata>(folder.RunFile), json.Read<EditorRunFacts>(folder.FactsFile),
            json.Read<EditorParityResult>(folder.ParityFile), json.Read<EnvironmentInfo>(folder.EnvironmentFile), folder.ReadRounds<EditorRound>());
    }
}
