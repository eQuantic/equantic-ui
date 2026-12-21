namespace Instruments;

/// <summary>A project of src/ and the assembly its build wrote: where it is, what it is called, and the surface class
/// the build stamped into it (Directory.Build.targets, #899), null when it carries none.</summary>
/// <param name="ProjectFile">The project file.</param>
/// <param name="AssemblyName">The assembly's name, as the project gives it.</param>
/// <param name="AssemblyPath">The assembly the build wrote.</param>
/// <param name="Surface">contract, tool or experimental; null when the assembly carries no class.</param>
/// <param name="DeclaresApi">Whether the project declares its public API in PublicAPI.Shipped.txt.</param>
public sealed record BuiltProject(string ProjectFile, string AssemblyName, string AssemblyPath, string? Surface, bool DeclaresApi);
