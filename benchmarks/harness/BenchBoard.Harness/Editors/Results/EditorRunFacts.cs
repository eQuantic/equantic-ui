namespace BenchBoard.Harness.Editors.Results;

/// <summary>What a run of the editors says besides its figures.</summary>
/// <param name="Setup">The labelled setup, or null for the main one, which has on what the three have.</param>
/// <param name="Editors">Each editor's version, in the order the report lists them.</param>
public sealed record EditorRunFacts(string? Setup, IReadOnlyList<EditorFacts> Editors);
