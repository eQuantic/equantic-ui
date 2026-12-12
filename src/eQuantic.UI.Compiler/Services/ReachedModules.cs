namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What a module of the app's bundle reaches by static import (#2196): the bundle's own modules, itself first, by their
/// path under the output folder, and the entries of the runtime's set it imports, by their file in the set.
/// </summary>
/// <param name="Own">The bundle's modules, the one asked about first.</param>
/// <param name="RuntimeEntries">The files of the runtime's set the modules import by name, before their own closure.</param>
internal sealed record ReachedModules(IReadOnlyList<string> Own, IReadOnlyList<string> RuntimeEntries);
