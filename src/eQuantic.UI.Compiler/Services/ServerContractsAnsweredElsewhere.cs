using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerOnly]</c> contract a type takes and leaves to a base of another project to answer, refused at the type (EQ2019,
/// #3277). That project is read without the ones that reference it, so its module holds the method like any other, and the mark
/// the type was handed kept nothing.
/// </summary>
internal static class ServerContractsAnsweredElsewhere
{
    /// <summary>The refusals of <paramref name="type"/>, where it takes the contract, for the ones it is the first of its line to
    /// take: once for an event, whose two accessors are one member. A property's accessor is refused where its mark is
    /// (<see cref="ServerMarksOnAccessors"/>). None where <paramref name="model"/> does not hold its tree, as for
    /// <see cref="ServerMarksOnAccessors.Check"/>.</summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) yield break;
        foreach (var answered in ServerContract.AnsweredBy(declared).Where(answered => IsAnsweredElsewhere(answered.Contract, answered.Run, declared))
                     .Select(answered => (Contract: answered.Contract.AssociatedSymbol ?? answered.Contract, Run: answered.Run.AssociatedSymbol ?? answered.Run, IsOpen: answered.Run is { IsVirtual: true } or { IsOverride: true, IsSealed: false }))
                     .DistinctBy(answered => (answered.Contract, answered.Run)))
        {
            var (asked, answers) = (CrossingMethods.Quoted(answered.Contract), CrossingMethods.Quoted(answered.Run));
            var at = WhereItIsTaken(declared, answered.Contract.ContainingType, model.Compilation) ?? type;
            var place = at.Identifier.GetLocation().GetLineSpan();
            yield return new CompilationError
            {
                Code = "EQ2019",
                Message = $"'{declared.Name}' takes {asked}, which is marked [ServerOnly], and {answers} answers it from the project {answered.Run.ContainingAssembly.Name}, "
                    + (answered.Run is IMethodSymbol run && ComponentRule.IsTheEntryPoint(run)
                        ? $"which is what the browser draws the component with. Take the mark off {asked}, or answer it in '{declared.Name}' with an explicit implementation."
                        : "which knows nothing of that contract and gives the browser the code. "
                            + $"Mark {answers} [ServerOnly] there, or answer {asked} in '{declared.Name}' itself"
                            + (declared.IsAbstract && answered.IsOpen ? ", with an abstract override where its heirs hold the code." : ".")),
                SourcePath = string.IsNullOrEmpty(place.Path) ? sourcePath : place.Path,
                Line = place.StartLinePosition.Line + 1,
                Column = place.StartLinePosition.Character + 1,
                // Each half of a partial type is asked, and the contract is taken once.
                Mistake = $"EQ2019 {place}: {asked} {answers}",
            };
        }
    }

    /// <summary>Whether <paramref name="run"/>, which answers <paramref name="contract"/> for <paramref name="declared"/>, is another
    /// project's code that crosses, and no type above takes the contract with the same answer.</summary>
    private static bool IsAnsweredElsewhere(IMethodSymbol contract, IMethodSymbol run, INamedTypeSymbol declared) =>
        contract.AssociatedSymbol is not IPropertySymbol
        && !SymbolEqualityComparer.Default.Equals(run.ContainingAssembly, declared.ContainingAssembly) && run.Locations.Any(location => location.IsInSource)
        && !run.IsAbstract && !ServerActionMark.IsOn(run) && !ServerContract.Keeps(run)
        && (declared.BaseType is not { } above || !ServerContract.AnsweredBy(above).Any(answered => Same(answered.Contract, contract) && Same(answered.Run, run)));

    /// <summary>The declaration of <paramref name="type"/> whose base list brings <paramref name="contract"/>, of the ones a partial
    /// type has.</summary>
    private static TypeDeclarationSyntax? WhereItIsTaken(INamedTypeSymbol type, INamedTypeSymbol contract, Compilation compilation) =>
        type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>()
            .FirstOrDefault(declaration => declaration.BaseList?.Types.Any(named => compilation.ModelOf(declaration.SyntaxTree)?.GetTypeInfo(named.Type).Type is INamedTypeSymbol taken
                && taken.AllInterfaces.Prepend(taken).Any(face => SymbolEqualityComparer.Default.Equals(face, contract))) == true);

    private static bool Same(ISymbol left, ISymbol right) => SymbolEqualityComparer.Default.Equals(left.OriginalDefinition, right.OriginalDefinition);
}
