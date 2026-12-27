using System.Text.Json;
using BenchBoard.Harness.Editors.Results;

namespace BenchBoard.Harness.Editors;

/// <summary>The version of each editor a run measures: the rivals' as their page pins them, and eQuantic.UI's in this tree.</summary>
public sealed class EditorVersions(string repository, string equanticUi)
{
    public EditorFacts Of(string editor) => new(editor, editor switch
    {
        "monaco" => Pinned("monaco-editor"),
        // The package a page imports is a list of the others, and the view is the one that draws.
        "codemirror" => $"{Pinned("codemirror")}, with @codemirror/view {Pinned("@codemirror/view")}",
        _ => equanticUi,
    });

    private string Pinned(string package)
    {
        using var pins = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository, "benchmarks", "editors", "apps", "web", "package.json")));
        return pins.RootElement.GetProperty("dependencies").GetProperty(package).GetString()!;
    }
}
