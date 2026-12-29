using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>One value the server carries to a component, as the hydration manifest names it.</summary>
/// <param name="Key">The twin's name for it.</param>
/// <param name="Member">The field, property or captured parameter that holds it, or null when the compilation has none of the name.</param>
/// <param name="Type">Its C# type.</param>
/// <param name="Projection">What of a server value crosses, or null when it crosses whole.</param>
internal sealed record CarriedValue(string Key, ISymbol? Member, ITypeSymbol? Type, string? Projection);
