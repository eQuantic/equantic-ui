using System.Globalization;
using System.Text.Json;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The served runtime's budget as it is recorded (#1489): a BASE the last release folded, in
/// <c>Budgets/served-runtime.json</c>, and a DELTA per change that grew the runtime, however little (#1922),
/// in <c>Budgets/served-runtime/&lt;change&gt;.json</c>, each saying what its bytes bought.
/// The budget a build is held to is the base plus every delta.
/// <para>
/// One number every change re-recorded made any two such pull requests conflict on its one line, and
/// the second to land had to measure again on the new main. A file per change cannot conflict, and a
/// release folds the deltas into the base (<c>scripts/fold-runtime-budget.sh</c>), as fold-ledger.sh
/// folds <c>docs/ledger/</c>.
/// </para>
/// </summary>
internal sealed class RuntimeBudget
{
    public const string BaseFile = "tests/eQuantic.UI.Server.Tests/Budgets/served-runtime.json";
    public const string DeltaFolder = "tests/eQuantic.UI.Server.Tests/Budgets/served-runtime";
    public const string MeasuredWith = "gzip, CompressionLevel.SmallestSize";

    private RuntimeBudget(long baseBytes, string measuredWith, IReadOnlyList<ChangeDelta> deltas)
    {
        BaseBytes = baseBytes;
        BaseMeasuredWith = measuredWith;
        Deltas = deltas;
    }

    /// <summary>The bytes the last release folded.</summary>
    public long BaseBytes { get; }

    /// <summary>How the base was measured, which a size measured another way is not comparable with.</summary>
    public string BaseMeasuredWith { get; }

    /// <summary>Each change's delta, by the change's name.</summary>
    public IReadOnlyList<ChangeDelta> Deltas { get; }

    /// <summary>What a build is held to: the base and every delta.</summary>
    public long Bytes => BaseBytes + Deltas.Sum(delta => delta.Bytes);

    /// <summary>The budget recorded under <paramref name="root"/>.</summary>
    public static RuntimeBudget Load(string root)
    {
        using var record = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, BaseFile)));
        return new RuntimeBudget(
            record.RootElement.GetProperty("gzipBytes").GetInt64(),
            record.RootElement.GetProperty("measuredWith").GetString() ?? "",
            ChangeDelta.ReadAll(Path.Combine(root, DeltaFolder)));
    }

    /// <summary>
    /// Writes the delta of <paramref name="change"/> under <paramref name="root"/>: the bytes the change itself
    /// <paramref name="grew"/> the runtime by, measured against the commit it is measured from
    /// (<see cref="ChangeGrowth"/>), so a change measured again replaces its own file rather than adding to it.
    /// It recorded what its measurement added to the base and every other delta, which took in every byte
    /// <c>main</c> had grown under the margin, and #1913's 106 bytes came out as 4,013 (#1922).
    /// </summary>
    public static void Record(string root, string change, long grew, string bought) =>
        new ChangeDelta(change, grew, bought, ChangeDelta.NoRoutes).Write(Path.Combine(root, DeltaFolder));

    public static string Text(long bytes) => bytes.ToString("N0", CultureInfo.InvariantCulture);
}
