namespace eQuantic.UI.Compiler.Services;

/// <summary>One file of what a build writes for its modules (<see cref="ModuleFiles"/>), without its extension: TypeScript
/// where the build bundles, JavaScript where it runs the modules as they were written.</summary>
/// <param name="Name">The file's name, which is what an import of it says after <c>./</c>.</param>
/// <param name="Text">What it holds.</param>
/// <param name="SourceMap">The map from its text to the C# it was written from, or null for one that has none, as a file that
/// only hands on what another holds.</param>
public sealed record ModuleFile(string Name, string Text, string? SourceMap);
