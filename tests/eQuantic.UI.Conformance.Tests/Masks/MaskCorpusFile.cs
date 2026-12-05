using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The pinned corpus, <c>masked-text-provider.corpus.json</c> beside this file, and the one rule that writes it: a
/// measurement differs from it, case by case, and the file is rewritten only when the caller says so
/// (<c>EQ_UPDATE_MASK_CORPUS=1</c>, read by the test, never here).
/// </summary>
public sealed class MaskCorpusFile(string path)
{
    public const string UpdateVariable = "EQ_UPDATE_MASK_CORPUS";

    private static readonly JsonSerializerOptions Written = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string Path { get; } = path;

    public static MaskCorpusFile Pinned([CallerFilePath] string source = "") =>
        new(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(source)!, "masked-text-provider.corpus.json"));

    public JsonObject Read() => JsonNode.Parse(File.ReadAllText(Path))!.AsObject();

    public static string Write(JsonObject corpus) => corpus.ToJsonString(Written) + "\n";

    /// <summary>
    /// The first case of <paramref name="measured"/> that differs from the file, by its name and the two answers, or
    /// null when every case and the source the composites cite are the file's. Rewrites the file only when
    /// <paramref name="update"/> is true, and then answers null.
    /// </summary>
    public string? Difference(JsonObject measured, bool update)
    {
        if (update)
        {
            File.WriteAllText(Path, Write(measured));
            return null;
        }
        if (!File.Exists(Path)) return $"No corpus at {Path}: run once with {UpdateVariable}=1 and commit it.";

        var pinned = Read();
        if (pinned["winformsSource"]?.GetValue<string>() != measured["winformsSource"]?.GetValue<string>())
            return $"the winforms source the composites cite moved: {pinned["winformsSource"]} to {measured["winformsSource"]}";
        var expected = pinned["cases"]!.AsArray();
        var actual = measured["cases"]!.AsArray();
        for (var i = 0; i < Math.Max(expected.Count, actual.Count); i++)
        {
            var want = i < expected.Count ? expected[i] : null;
            var got = i < actual.Count ? actual[i] : null;
            if (JsonNode.DeepEquals(want, got)) continue;
            var name = (got ?? want)!["name"]!.GetValue<string>();
            return $"case {i}, '{name}', differs.\n  pinned:   {want?.ToJsonString(Written)}\n  measured: {got?.ToJsonString(Written)}";
        }
        return null;
    }
}
