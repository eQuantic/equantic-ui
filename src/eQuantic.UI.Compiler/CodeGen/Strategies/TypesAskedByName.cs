using System.Runtime.CompilerServices;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The classes and structs that another type of their assembly tells a value by in <c>static $equatableBy</c>
/// (<see cref="ElementEquality.ContractTests"/>). Each of their twins declares its .NET name beside the interfaces it
/// implements (<see cref="InterfaceTests.DeclaredBy"/>), and the test reads that name, so the module that asks imports none of
/// them. An <c>instanceof</c> imported each, where C# only named it as a parameter's type, and an import that comes back through a
/// class's <c>extends</c> stops a page that enters by the base (#2915).
/// <para>
/// A type of another assembly is asked by <c>instanceof</c>: references between assemblies go one way, so its module never reaches the one
/// that asks, and its own assembly is compiled knowing nothing of who asks.
/// </para>
/// </summary>
internal static class TypesAskedByName
{
    private static readonly ConditionalWeakTable<IAssemblySymbol, HashSet<ISymbol>> Known = new();

    /// <summary>Whether <paramref name="asker"/> tells a value of <paramref name="over"/> by the name its class declares.</summary>
    public static bool Asks(INamedTypeSymbol asker, ITypeSymbol over) =>
        over is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct }
        && SymbolEqualityComparer.Default.Equals(over.ContainingAssembly, asker.ContainingAssembly)
        && !SymbolEqualityComparer.Default.Equals(over.OriginalDefinition, asker.OriginalDefinition);

    /// <summary>The names the twin of <paramref name="type"/> declares: its own and each of its bases', where one is asked for.</summary>
    public static IEnumerable<string> DeclaredBy(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if ((at.Locations.Any(location => location.IsInSource) || at.IsTranspiledRuntime()) && In(at.ContainingAssembly).Contains(at.OriginalDefinition))
                yield return NameOf(at);
    }

    /// <summary>The name a type is asked by: its definition's, since JavaScript erases its type arguments.</summary>
    public static string NameOf(INamedTypeSymbol type) => ExceptionTypes.NameOf(type.OriginalDefinition);

    private static HashSet<ISymbol> In(IAssemblySymbol assembly) => Known.GetValue(assembly, static of =>
        of.GlobalNamespace.TypesWithin()
            .SelectMany(asker => ElementEquality.ToldApart(asker).SelectMany(face => face).Where(entry => Asks(asker, entry.Over)))
            .Select(entry => (ISymbol)entry.Over.OriginalDefinition)
            .ToHashSet(SymbolEqualityComparer.Default));
}
