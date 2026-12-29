using eQuantic.UI.Compiler.CodeGen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerOnly]</c> contract a type takes and leaves to a base of another project to answer, refused at the type (EQ2019,
/// #3277). That project is read without the ones that reference it, so its module holds the method like any other, and the mark
/// the type was handed kept nothing.
/// </summary>
internal static class ServerContractsAnsweredElsewhere
{
    /// <summary>The refusals of <paramref name="type"/>, at its name, for the contracts it is the first of its line to take. None
    /// where <paramref name="model"/> does not hold its tree, as for <see cref="ServerMarksOnAccessors.Check"/>.</summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) yield break;
        var position = type.Identifier.GetLocation().GetLineSpan().StartLinePosition;
        foreach (var (contract, run) in ServerContract.AnsweredBy(declared))
        {
            if (SymbolEqualityComparer.Default.Equals(run.ContainingAssembly, declared.ContainingAssembly) || !run.Locations.Any(location => location.IsInSource)
                || run.IsAbstract || ServerActionMark.IsOn(run) || ServerContract.Keeps(run)
                || declared.BaseType is { } above && ServerContract.AnsweredBy(above).Any(answered => Same(answered.Contract, contract) && Same(answered.Run, run)))
                continue;
            var (asked, answers) = (CrossingMethods.Quoted(contract), CrossingMethods.Quoted(run));
            yield return new CompilationError
            {
                Code = "EQ2019",
                Message = $"'{declared.Name}' takes {asked}, which is marked [ServerOnly], and {answers} answers it from the project {run.ContainingAssembly.Name}, "
                    + "which knows nothing of that contract and gives the browser the method's code. "
                    + $"Mark {answers} [ServerOnly] there, or answer {asked} in '{declared.Name}' itself.",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            };
        }
    }

    private static bool Same(ISymbol left, ISymbol right) => SymbolEqualityComparer.Default.Equals(left.OriginalDefinition, right.OriginalDefinition);
}
