using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors;

/// <summary>The three code editors, in the order the report lists them. The two that are npm packages share one server.</summary>
public sealed class EditorCatalog
{
    public IReadOnlyList<ServedApp> All { get; } =
    [
        new("equantic-ui", "eQuantic.UI", "editor-equantic-ui.localhost", 5111, "EditorBench.dll") { Artifact = "editor-equantic-ui" },
        new("monaco", "Monaco", "editor-monaco.localhost", 5112, "EditorBench.Web.dll") { Artifact = "editors-web", Arguments = ["--editor", "monaco"] },
        new("codemirror", "CodeMirror 6", "editor-codemirror.localhost", 5113, "EditorBench.Web.dll") { Artifact = "editors-web", Arguments = ["--editor", "codemirror"] },
    ];

    public ServedApp Get(string id) => All.Single(editor => editor.Id == id);
}
