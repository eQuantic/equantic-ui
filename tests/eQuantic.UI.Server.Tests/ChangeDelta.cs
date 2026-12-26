using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What one change moved a recorded budget by, in a file of its own named for the change (#1489): the served
/// runtime's (<see cref="RuntimeBudget"/>) and the documents' (<see cref="DocumentBudget"/>). A number every change
/// re-recorded made any two of them conflict on its one line, and a file per change cannot conflict. A release folds
/// the files into the base.
/// </summary>
/// <param name="Change">The change, which names the file.</param>
/// <param name="Bytes">What it moved the budget by, below zero where it saved.</param>
/// <param name="Bought">What the bytes bought.</param>
/// <param name="Routes">For the documents' budget, the routes that moved by something other than
/// <paramref name="Bytes"/>, each with what it moved by. Empty for the runtime's, which is one number.</param>
internal sealed partial record ChangeDelta(string Change, long Bytes, string Bought, IReadOnlyDictionary<string, long> Routes)
{
    /// <summary>A delta of one number, with no route of its own.</summary>
    public static readonly IReadOnlyDictionary<string, long> NoRoutes = new Dictionary<string, long>();

    /// <summary>Whether it records nothing, which is a file that should not be there.</summary>
    public bool MovesNothing => Bytes == 0 && Routes.Values.All(bytes => bytes == 0);

    /// <summary>What it moved <paramref name="route"/> by.</summary>
    public long Of(string route) => Routes.TryGetValue(route, out var own) ? own : Bytes;

    /// <summary>Every delta in <paramref name="folder"/>, by the change's name, and none where a release left no folder.</summary>
    public static IReadOnlyList<ChangeDelta> ReadAll(string folder) => !Directory.Exists(folder)
        ? []
        : Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal).Select(Read).ToList();

    /// <summary>Writes the delta in <paramref name="folder"/>, over the one its change wrote before. One that moves
    /// nothing says nothing it bought, so it is removed instead.</summary>
    public void Write(string folder)
    {
        var path = Path.Combine(folder, Change + ".json");
        if (MovesNothing)
        {
            // After a fold the folder may not exist, where File.Delete throws.
            if (File.Exists(path)) File.Delete(path);
            return;
        }

        var json = new JsonObject { ["deltaBytes"] = Bytes };
        if (Routes.Count > 0)
            json["routes"] = new JsonObject(Routes.OrderBy(route => route.Key, StringComparer.Ordinal)
                .Select(route => KeyValuePair.Create(route.Key, (JsonNode?)route.Value)));
        json["bought"] = Bought;
        Directory.CreateDirectory(folder);
        File.WriteAllText(path, json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }

    /// <summary>
    /// The change a delta is recorded for: <c>EQ_BUDGET_CHANGE</c>, or the branch checked out, whole and
    /// with its <c>/</c> as <c>-</c>, so two branches never share a file. Null on main or a detached
    /// HEAD, where no change is named.
    /// </summary>
    public static string? ChangeName(string root)
    {
        var name = Environment.GetEnvironmentVariable("EQ_BUDGET_CHANGE");
        if (string.IsNullOrWhiteSpace(name))
        {
            var (exitCode, output, _) = ChildProcess.Git(["-C", root, "rev-parse", "--abbrev-ref", "HEAD"],
                TimeSpan.FromMinutes(1));
            name = output.Trim();
            if (exitCode != 0 || name is "" or "HEAD" or "main") return null;
        }

        name = name.Replace('/', '-');
        return ChangeShape().IsMatch(name) ? name : null;
    }

    private static ChangeDelta Read(string file)
    {
        using var delta = JsonDocument.Parse(File.ReadAllText(file));
        if (!delta.RootElement.TryGetProperty("deltaBytes", out var bytes) || !bytes.TryGetInt64(out var count))
            throw new InvalidDataException($"{Path.GetFileName(file)} is not a delta: it needs an integer deltaBytes");
        return new ChangeDelta(
            Path.GetFileNameWithoutExtension(file),
            count,
            delta.RootElement.TryGetProperty("bought", out var bought) ? bought.GetString() ?? "" : "",
            delta.RootElement.TryGetProperty("routes", out var routes)
                ? routes.EnumerateObject().ToDictionary(route => route.Name, route => route.Value.GetInt64(), StringComparer.Ordinal)
                : NoRoutes);
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]*$")]
    private static partial Regex ChangeShape();
}
