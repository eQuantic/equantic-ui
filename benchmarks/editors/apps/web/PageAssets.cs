namespace EditorBench.Web;

/// <summary>What <c>build.mjs</c> wrote of one page: its scripts, its stylesheet, its worker and the version of its editor.</summary>
public sealed record PageAssets(string Script, IReadOnlyList<string> Imports, string? Style, string? Worker, string Version);
