using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// One route's record in the documents' budget (<see cref="DocumentBudget"/>), a file of its own.
/// </summary>
/// <param name="Route">The route, as the sample declares it.</param>
/// <param name="Bytes">What its document weighed when it was recorded.</param>
/// <param name="Holds">The changes whose deltas those bytes already hold, for a page added since the last release: it was
/// measured with them, so none of them counts again, whether its file is still there or a release has folded it. The change
/// that adds the page is one of them. Empty for every other record.</param>
internal sealed record DocumentRecord(string Route, long Bytes, IReadOnlyList<string> Holds)
{
    /// <summary>The file a route's record is kept in: its path with each slash a dash, and <c>root</c> for <c>/</c>.</summary>
    public static string FileOf(string route) =>
        (route == "/" ? "root" : route.Trim('/').Replace('/', '-')) + ".json";

    public static DocumentRecord Read(string path)
    {
        using var record = JsonDocument.Parse(File.ReadAllText(path));
        return new DocumentRecord(
            record.RootElement.GetProperty("route").GetString()!,
            record.RootElement.GetProperty("bytes").GetInt64(),
            record.RootElement.TryGetProperty("holds", out var holds) ? holds.EnumerateArray().Select(change => change.GetString()!).ToList() : []);
    }

    /// <summary>Writes the record in <paramref name="folder"/>. It says its route, so reading it back cannot misplace one.</summary>
    public void Write(string folder)
    {
        var json = new JsonObject { ["route"] = Route, ["bytes"] = Bytes };
        if (Holds.Count > 0) json["holds"] = new JsonArray(Holds.Select(change => (JsonNode)change).ToArray());
        File.WriteAllText(Path.Combine(folder, FileOf(Route)),
            json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n", new UTF8Encoding(false));
    }
}
