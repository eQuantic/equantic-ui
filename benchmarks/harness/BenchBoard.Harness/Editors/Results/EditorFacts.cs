namespace BenchBoard.Harness.Editors.Results;

/// <summary>What a run says of an editor besides its figures.</summary>
/// <param name="Version">The version measured: a package's, or eQuantic.UI's in this tree.</param>
public sealed record EditorFacts(string Editor, string Version);
