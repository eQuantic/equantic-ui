namespace eQuantic.UI.Compiler.Services;

/// <summary>The types a component's module builds a held value of (<see cref="HeldTypesFile"/>).</summary>
/// <param name="Assembly">The simple name of the assembly that declares the component.</param>
/// <param name="Component">Its full name as .NET's <c>Type.FullName</c> writes it, a generic one's definition.</param>
/// <param name="Names">Each type as .NET's <c>Type.ToString()</c> writes it, in order.</param>
internal sealed record HeldTypeNames(string Assembly, string Component, IReadOnlyList<string> Names);
