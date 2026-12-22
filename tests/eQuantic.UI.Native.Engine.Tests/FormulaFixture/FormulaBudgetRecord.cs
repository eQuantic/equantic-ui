using System.Text.Json;
using System.Text.Json.Nodes;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// <c>tests/Fixtures/formulas.budget.json</c> (#989): what the formula engine's budget is held to, recorded at its first
/// measurement, one section for each target the engine runs on (<c>dotNet</c> and <c>runtime</c>, which is its twin under
/// Bun). The recalculation of a 100 000-cell chain has a budget the spec states, 100 ms in .NET and 400 ms in the runtime,
/// which the tests hold as constants; what is recorded here is what the spec leaves to the first measurement: the
/// chain's binding, which a test holds to twice its record, and the sheet of running totals, which is benched and
/// recorded and never budgeted, since it is quadratic in Excel too.
/// <para>
/// It is written only by <c>EQ_UPDATE_FORMULA_BUDGET=1</c>, by a change that says why, and each target writes its own section
/// and leaves the other's: the test that measures a target is the one that records it.
/// </para>
/// </summary>
internal static class FormulaBudgetRecord
{
    public const string Variable = "EQ_UPDATE_FORMULA_BUDGET";

    /// <summary>The rows of the sheet of running totals the bench records. The sheet is quadratic, as Excel's is (a total
    /// reads every cell above it, so a change of the first cell reads about n²/2 of them): at 100 000 rows it is five
    /// billion reads, minutes in .NET and hours in the runtime, which is no test, and at this size it is seconds and the
    /// growth is read from the record, never budgeted.</summary>
    public const int RunningTotalRows = 5_000;

    /// <summary>Whether this run records what it measures instead of comparing it.</summary>
    public static bool Updating => Environment.GetEnvironmentVariable(Variable) == "1";

    /// <summary>The record's file, found from where the tests run: above the output directory, in <c>tests/Fixtures</c>.</summary>
    public static string Path
    {
        get
        {
            var here = new DirectoryInfo(AppContext.BaseDirectory);
            while (here is not null && !Directory.Exists(System.IO.Path.Combine(here.FullName, "tests", "Fixtures")))
                here = here.Parent;
            if (here is null) throw new DirectoryNotFoundException("tests/Fixtures is not above " + AppContext.BaseDirectory);
            return System.IO.Path.Combine(here.FullName, "tests", "Fixtures", "formulas.budget.json");
        }
    }

    /// <summary>The record, or an empty one where none was written yet.</summary>
    public static JsonObject Read() =>
        File.Exists(Path) ? (JsonObject)JsonNode.Parse(File.ReadAllText(Path))! : new JsonObject();

    /// <summary>The section of <paramref name="target"/>, which must be there: a test that compares reads what was recorded.</summary>
    public static JsonObject Of(string target) =>
        Read()[target] as JsonObject
        ?? throw new InvalidOperationException($"{Path} records nothing for '{target}': run its test with {Variable}=1 to record what it measures.");

    /// <summary>Writes the section of <paramref name="target"/> and leaves every other one as it was.</summary>
    public static void Record(string target, int chain, JsonObject section)
    {
        var record = Read();
        record["chain"] = chain;
        record["measuredWith"] = "the fastest of three loads of the chain and of five changes of its head, the engine alone, no browser pane";
        record[target] = section.DeepClone();
        var ordered = new JsonObject();
        foreach (var key in new[] { "chain", "measuredWith", "dotNet", "runtime" })
            if (record[key] is { } value) ordered[key] = value.DeepClone();
        File.WriteAllText(Path, ordered.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }
}
