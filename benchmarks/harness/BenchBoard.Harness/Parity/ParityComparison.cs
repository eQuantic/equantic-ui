namespace BenchBoard.Harness.Parity;

using BenchBoard.Harness.Results;

/// <summary>Compares every framework's steps with the first framework's, and names the first line where one differs.</summary>
/// <param name="stopped">
/// The frameworks with a step that could not be read. The steps after it were not driven, so what they lack is that
/// failure and not a difference, and the steps both have are still compared.
/// </param>
public sealed class ParityComparison(
    IReadOnlyDictionary<string, IReadOnlyList<ParityStepResult>> steps,
    IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> lines,
    IReadOnlySet<string>? stopped = null)
{
    public List<string> Differences()
    {
        var differences = new List<string>();
        var ids = steps.Keys.ToList();
        var reference = ids[0];
        foreach (var id in ids.Skip(1))
        {
            var isWhole = stopped is null || !stopped.Contains(id) && !stopped.Contains(reference);
            if (isWhole && steps[id].Count != steps[reference].Count)
            {
                differences.Add($"{id} ran {steps[id].Count} steps and {reference} ran {steps[reference].Count}.");
                continue;
            }

            for (var step = 0; step < steps[id].Count; step++)
            {
                var name = steps[id][step].Step;
                var other = isWhole ? step : steps[reference].ToList().FindIndex(candidate => candidate.Step == name);
                if (other < 0 || steps[id][step].Digest == steps[reference][other].Digest) continue;
                differences.Add($"{id} differs from {reference} at '{name}': {FirstDifference(lines[reference][other], lines[id][step], reference, id)}");
            }
        }

        return differences;
    }

    private static string FirstDifference(IReadOnlyList<string> left, IReadOnlyList<string> right, string leftId, string rightId)
    {
        for (var i = 0; i < Math.Max(left.Count, right.Count); i++)
        {
            var a = i < left.Count ? left[i] : "(nothing)";
            var b = i < right.Count ? right[i] : "(nothing)";
            if (a != b) return $"line {i + 1}: {leftId} has '{a}', {rightId} has '{b}'";
        }

        return "the lines are the same";
    }
}
