using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The classes of an app's source that derive from another of them, however far below it, or implement an interface of
/// it, those of the projects it references included: what a value held as the base may be instead (#2922).
/// </summary>
internal static class DerivedClasses
{
    private static readonly ConditionalWeakTable<Compilation, ILookup<ISymbol, INamedTypeSymbol>> Known = new();

    /// <summary>The concrete classes that derive from <paramref name="type"/>, or implement it.</summary>
    public static IEnumerable<INamedTypeSymbol> Of(INamedTypeSymbol type, Compilation compilation) =>
        Known.GetValue(compilation, Read)[type.OriginalDefinition];

    /// <summary>
    /// Those that a value of <paramref name="type"/>, as it is closed, may be, each closed as it closes them: a <c>Circle&lt;Tone&gt;</c> for a
    /// <c>Shape&lt;Tone&gt;</c>, and no <c>IntShape</c> that derives from <c>Shape&lt;int&gt;</c>. A type parameter it says nothing of stays one.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> ClosedAs(INamedTypeSymbol type, Compilation compilation) =>
        Of(type, compilation).Select(derived => ClosedAs(derived, type)).OfType<INamedTypeSymbol>();

    private static readonly SourceAnswers<string, ILookup<string, SyntaxNode>> Generic = new();

    /// <summary>What the source closes <paramref name="derived"/> over where it names it, for a class a base says nothing of the type parameters
    /// of: each <c>Changed&lt;Tone&gt;</c> that a <c>Message</c> may be. One that generic code closes over a type parameter of its own is none of
    /// them.</summary>
    public static IEnumerable<INamedTypeSymbol> NamedAs(INamedTypeSymbol derived, Compilation compilation) =>
        Generic.Of("", compilation, (_, build) => build.ReferencedCompilations().Prepend(build).SelectMany(each => each.SyntaxTrees).SelectMany(tree =>
            {
                // One more in any of them is another answer.
                SourceReads.Note(tree);
                return tree.GetRoot().DescendantNodes().OfType<GenericNameSyntax>();
            }).ToLookup(name => name.Identifier.ValueText, name => (SyntaxNode)name))[derived.Name]
            .Select(name => compilation.ModelOf(name.SyntaxTree)?.GetSymbolInfo(name).Symbol).OfType<INamedTypeSymbol>()
            .Where(closed => SymbolEqualityComparer.Default.Equals(closed.OriginalDefinition, derived.OriginalDefinition) && !closed.IsUnboundGenericType && !closed.MentionsTypeParameter())
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);

    private static INamedTypeSymbol? ClosedAs(INamedTypeSymbol derived, INamedTypeSymbol type)
    {
        var above = new List<INamedTypeSymbol>(derived.AllInterfaces);
        for (var at = derived.BaseType; at is not null; at = at.BaseType) above.Add(at);
        foreach (var below in above.Where(each => SymbolEqualityComparer.Default.Equals(each.OriginalDefinition, type.OriginalDefinition)))
        {
            var closed = new Dictionary<ISymbol, ITypeSymbol>(SymbolEqualityComparer.Default);
            if (Closes(below, type, closed))
                return derived.TypeParameters.IsEmpty ? derived
                    : derived.Construct([.. derived.TypeParameters.Select(parameter => closed.GetValueOrDefault(parameter, parameter))]);
        }

        return null;
    }

    /// <summary>Whether <paramref name="declared"/> may be <paramref name="type"/> once each of its type parameters is what it is there,
    /// which <paramref name="closed"/> is told. A type parameter of the code that asks may be any type.</summary>
    private static bool Closes(ITypeSymbol declared, ITypeSymbol type, Dictionary<ISymbol, ITypeSymbol> closed)
    {
        if (declared is ITypeParameterSymbol parameter)
            return closed.TryGetValue(parameter, out var known) ? SymbolEqualityComparer.Default.Equals(known, type) : closed.TryAdd(parameter, type);
        if (type is ITypeParameterSymbol) return true;
        return (declared, type) switch
        {
            (IArrayTypeSymbol one, IArrayTypeSymbol other) => one.Rank == other.Rank && Closes(one.ElementType, other.ElementType, closed),
            (INamedTypeSymbol { TypeArguments.IsEmpty: false } one, INamedTypeSymbol other) =>
                SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, other.OriginalDefinition)
                && one.TypeArguments.Zip(other.TypeArguments).All(each => Closes(each.First, each.Second, closed)),
            _ => SymbolEqualityComparer.Default.Equals(declared, type),
        };
    }

    private static ILookup<ISymbol, INamedTypeSymbol> Read(Compilation compilation) =>
        compilation.ReferencedCompilations().Prepend(compilation)
            .SelectMany(each => each.Assembly.GlobalNamespace.TypesWithin())
            .Where(type => type is { TypeKind: TypeKind.Class, IsAbstract: false })
            .SelectMany(type => BasesOf(type).Select(below => (Base: below, Derived: type)))
            .ToLookup(pair => pair.Base, pair => pair.Derived, SymbolEqualityComparer.Default);

    private static IEnumerable<ISymbol> BasesOf(INamedTypeSymbol type)
    {
        for (var at = type.BaseType; at is not null && at.Locations.Any(location => location.IsInSource); at = at.BaseType)
            yield return at.OriginalDefinition;
        foreach (var face in type.AllInterfaces)
            if (face.Locations.Any(location => location.IsInSource)) yield return face.OriginalDefinition;
    }
}
