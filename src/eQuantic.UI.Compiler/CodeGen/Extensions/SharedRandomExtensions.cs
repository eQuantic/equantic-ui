using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// .NET's shared random source, <c>Random.Shared</c>: a source with no state and no sequence it promises, which the
/// browser answers with its own (<c>Math.random()</c>). Asked of the property's symbol, so an alias and
/// <c>using static</c> are the same source.
/// </summary>
internal static class SharedRandomExtensions
{
    /// <summary>Whether <paramref name="symbol"/> is <c>System.Random.Shared</c>.</summary>
    internal static bool IsSharedRandom(this ISymbol? symbol) =>
        symbol is IPropertySymbol
        {
            Name: "Shared",
            ContainingType: { Name: "Random", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
        };
}
