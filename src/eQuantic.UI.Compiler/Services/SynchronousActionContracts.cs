using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerAction]</c> that answers a contract with a value and no <c>Task</c>, refused where it is declared (EQ2026,
/// #3279). A call of the action itself is waited for or refused where it is written (<see cref="SynchronousActions"/>). One
/// through the interface it implements, or the method it overrides, names a method that is no action, in the app's code or in a
/// library's, and in the browser's own for <c>ToString()</c>, and every one of them read a promise.
/// </summary>
internal static class SynchronousActionContracts
{
    /// <summary>The refusals of <paramref name="type"/>: of the actions it declares, by each contract they answer, and of one it
    /// inherits, by an interface it is the first of its line to take. None where <paramref name="model"/> does not hold its
    /// tree, as for <see cref="ServerMarksOnAccessors.Check"/>.</summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol { TypeKind: TypeKind.Class } self) yield break;
        foreach (var (action, contract) in Overridden(self).Concat(Implemented(self)).DistinctBy(answered => answered.Action, SymbolEqualityComparer.Default))
        {
            var written = SymbolEqualityComparer.Default.Equals(action.ContainingType, self)
                ? action.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier
                : null;
            var place = (written ?? type.Identifier).GetLocation().GetLineSpan();
            var answer = SynchronousActions.Answer(action);
            yield return new CompilationError
            {
                Code = "EQ2026",
                Message = $"{CrossingMethods.Quoted(action)} is a [ServerAction] that answers '{answer}' and no Task, and the browser has its answer later: a call through "
                    + $"{CrossingMethods.Quoted(contract)}, which it {(contract.ContainingType.TypeKind == TypeKind.Interface ? "implements" : "overrides")}, would read a promise. "
                    + (contract.Locations.Any(location => location.IsInSource)
                        ? $"Have both answer 'Task<{answer}>', or give the action a name of its own."
                        : "Give the action a name of its own."),
                SourcePath = string.IsNullOrEmpty(place.Path) ? sourcePath : place.Path,
                Line = place.StartLinePosition.Line + 1,
                Column = place.StartLinePosition.Character + 1,
                // Each half of a partial type is asked, and the action is one thing to mend.
                Mistake = $"EQ2026 {place}",
            };
        }
    }

    /// <summary>The actions of <paramref name="type"/> that override a method which is none.</summary>
    private static IEnumerable<(IMethodSymbol Action, IMethodSymbol Contract)> Overridden(INamedTypeSymbol type) =>
        from action in type.GetMembers().OfType<IMethodSymbol>()
        where Answers(action) && action.OverriddenMethod is { } above && Reads(above)
        select (action, Root(action));

    /// <summary>The method a line of overrides starts from.</summary>
    private static IMethodSymbol Root(IMethodSymbol method) => method.OverriddenMethod is { } above ? Root(above) : method;

    /// <summary>The actions <paramref name="type"/> answers an interface's methods with, where no type above takes the interface.</summary>
    private static IEnumerable<(IMethodSymbol Action, IMethodSymbol Contract)> Implemented(INamedTypeSymbol type) =>
        from face in type.AllInterfaces
        from contract in face.GetMembers().OfType<IMethodSymbol>()
        where !contract.IsStatic && Reads(contract)
        let action = type.FindImplementationForInterfaceMember(contract) as IMethodSymbol
        where action is not null && Answers(action)
            && (SymbolEqualityComparer.Default.Equals(action.ContainingType, type) || type.BaseType?.AllInterfaces.Contains(face, SymbolEqualityComparer.Default) != true)
        select (action, contract);

    /// <summary>Whether a call of <paramref name="contract"/> reads what it answers with nothing else to say of it: one of an action
    /// is asked where it is written, and one of a <c>[ServerOnly]</c> contract is refused there (EQ2010).</summary>
    private static bool Reads(IMethodSymbol contract) => !SynchronousActions.Is(contract) && !ServerContract.Keeps(contract);

    private static bool Answers(IMethodSymbol method) => !method.ReturnsVoid && SynchronousActions.Is(method);
}
