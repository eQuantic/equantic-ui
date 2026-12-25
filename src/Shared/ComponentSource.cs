using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// The C# a rule about a component may read. The rules are written once and linked into the source generator and into
/// eqc, and the two read different amounts of one app: the C# compiler hands the generator the other projects as
/// assemblies, whose private members it does not see, and eqc compiles each project the app references from its source.
/// So a rule asks this for a symbol's declarations and for the model of a tree, never the compilation.
/// </summary>
internal abstract class ComponentSource
{
    /// <summary>Where the declarations of <paramref name="symbol"/> that can be read are.</summary>
    public abstract IEnumerable<SyntaxReference> DeclarationsOf(ISymbol symbol);

    /// <summary>The semantic model of <paramref name="tree"/>, or null when no compilation here holds it.</summary>
    public abstract SemanticModel? ModelOf(SyntaxTree tree);

    /// <summary>The app's component that a call of the declarative surface named <paramref name="factory"/> builds, where the
    /// call itself binds to nothing (<see cref="FactorySurface.Resolve"/>).</summary>
    public abstract INamedTypeSymbol? BuiltBy(string factory);

    /// <summary>Whether a declaration of <paramref name="symbol"/> can be read.</summary>
    public bool Holds(ISymbol symbol) => DeclarationsOf(symbol).Any();
}
