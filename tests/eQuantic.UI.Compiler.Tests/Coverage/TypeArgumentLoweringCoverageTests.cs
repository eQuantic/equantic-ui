using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Coverage;

/// <summary>
/// A strategy that writes a twin from a METHOD's type argument says so, through <c>ILowersByTypeArgument</c> (#2464,
/// <c>design.md</c> decision 5). A type argument does not reach JavaScript, so such a strategy hands the runtime what
/// the type argument named (<c>context.find(Theme)</c>, <c>AppThemeExtensions.value(theme, 'Shop.Inks', Inks)</c>),
/// and a group of the method has to be the arrow over that call, which <c>MethodGroupStrategy</c> writes only for a
/// method a strategy says it lowers so. Unsaid, the group was the method bound to its receiver with the type argument
/// gone, and it built with no diagnostic: <c>context.Find&lt;Theme&gt;</c> answered nothing in the browser. Read off the
/// compiler's own source with its model, so a third such strategy cannot repeat the hole.
/// </summary>
public class TypeArgumentLoweringCoverageTests
{
    [Fact]
    public void AStrategyThatWritesATwinFromAMethodsTypeArgument_SaysItLowersByIt()
    {
        var source = CompilerSource.Compile(RepoRoot());
        var compilation = source.Compilation;
        var strategy = compilation.GetTypeByMetadataName("eQuantic.UI.Compiler.CodeGen.Strategies.IConversionStrategy");
        var says = compilation.GetTypeByMetadataName("eQuantic.UI.Compiler.CodeGen.Strategies.ILowersByTypeArgument");
        var methodSymbol = compilation.GetTypeByMetadataName(typeof(IMethodSymbol).FullName!);
        Assert.NotNull(strategy);
        Assert.NotNull(says);
        Assert.NotNull(methodSymbol);
        var twins = compilation.GetSymbolsWithName("IntroduceTwin", SymbolFilter.Member).OfType<IMethodSymbol>().ToList();
        Assert.NotEmpty(twins);

        var writers = new List<INamedTypeSymbol>();
        var offenders = new List<string>();
        foreach (var tree in source.Analysed)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var declaration in tree.GetCompilationUnitRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
            {
                if (model.GetDeclaredSymbol(declaration) is not INamedTypeSymbol type
                    || !type.AllInterfaces.Contains(strategy, SymbolEqualityComparer.Default))
                    continue;
                var nodes = declaration.DescendantNodes().ToList();
                var readsAMethodsTypeArguments = nodes.OfType<MemberAccessExpressionSyntax>().Any(access =>
                    access.Name.Identifier.ValueText == nameof(IMethodSymbol.TypeArguments)
                    && model.GetTypeInfo(access.Expression).Type is { } receiver
                    && (SymbolEqualityComparer.Default.Equals(receiver, methodSymbol)
                        || receiver.AllInterfaces.Contains(methodSymbol, SymbolEqualityComparer.Default)));
                var writesATwin = nodes.OfType<InvocationExpressionSyntax>().Any(call =>
                    model.GetSymbolInfo(call).Symbol is IMethodSymbol called
                    && twins.Contains((called.ReducedFrom ?? called).OriginalDefinition, SymbolEqualityComparer.Default));
                if (!readsAMethodsTypeArguments || !writesATwin) continue;
                writers.Add(type);
                if (!type.AllInterfaces.Contains(says, SymbolEqualityComparer.Default))
                    offenders.Add($"{type.Name} ({Path.GetRelativePath(RepoRoot(), tree.FilePath).Replace('\\', '/')})");
            }
        }

        // The guard was exercised: the two strategies that lower so today are found by it.
        Assert.Contains(writers, type => type.Name == "ThemeValueReadStrategy");
        Assert.Contains(writers, type => type.Name == "InheritedLookupStrategy");
        Assert.True(offenders.Count == 0,
            "A strategy writes a twin from a method's type argument and does not say so: a group of that method is then "
            + "the method bound to its receiver, and the type argument is gone. Implement ILowersByTypeArgument:\n  "
            + string.Join("\n  ", offenders));
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
