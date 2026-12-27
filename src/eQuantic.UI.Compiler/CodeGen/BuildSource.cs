using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The source eqc reads a rule about a component over: every file of the build, the component's own project's and those of
/// the projects and source packages it references, each noted as read (<see cref="SymbolSources"/>, #1281).
/// </summary>
internal sealed class BuildSource(Compilation compilation) : ComponentSource
{
    public override IEnumerable<SyntaxReference> DeclarationsOf(ISymbol symbol) => symbol.ReadDeclarations();

    public override SemanticModel? ModelOf(SyntaxTree tree) => CompilationExtensions.ModelOf(compilation, tree);

    public override INamedTypeSymbol? BuiltBy(string factory) => FactorySurface.Resolve(compilation, factory);
}
