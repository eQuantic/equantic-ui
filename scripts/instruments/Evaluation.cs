namespace Instruments;

/// <summary>What MSBuild answered for a project: its assembly's name, its surface class, where its build writes the
/// assembly, and every file it compiles.</summary>
internal sealed record Evaluation(string AssemblyName, string? Surface, string? TargetPath, IReadOnlyList<string> Compiled);
