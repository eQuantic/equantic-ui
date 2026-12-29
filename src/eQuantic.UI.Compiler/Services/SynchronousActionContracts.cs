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
    /// inherits, by an interface it is the first of its line to take. Each is told at the action, which is the one thing to mend
    /// however many types take the interface, and at <paramref name="type"/> where the action is in no source here. None where <paramref name="model"/> does not hold its
    /// tree, as for <see cref="ServerMarksOnAccessors.Check"/>.</summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol { TypeKind: TypeKind.Class } self) yield break;
        foreach (var (action, contract) in Overridden(self).Concat(Implemented(self)))
        {
            var written = action.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier;
            var place = (written ?? type.Identifier).GetLocation().GetLineSpan();
            var isInherited = !SymbolEqualityComparer.Default.Equals(action.ContainingType, self);
            var answer = SynchronousActions.Answer(action);
            yield return new CompilationError
            {
                Code = "EQ2026",
                Message = $"{CrossingMethods.Quoted(action)} is a [ServerAction] that answers '{answer}' and no Task, and the browser has its answer later: a call through "
                    + $"{CrossingMethods.Quoted(contract)}, which it {(contract.ContainingType.TypeKind == TypeKind.Interface ? "implements" : "overrides")}{(isInherited ? $" for '{self.Name}'" : "")}, would read a promise. "
                    + (contract.Locations.Any(location => location.IsInSource)
                        ? $"Have both answer 'Task<{answer}>', or give the action a name of its own. Where only code of the server calls {CrossingMethods.Quoted(contract)}, mark that one [ServerOnly]."
                        : "Give the action a name of its own."),
                SourcePath = string.IsNullOrEmpty(place.Path) ? sourcePath : place.Path,
                Line = place.StartLinePosition.Line + 1,
                Column = place.StartLinePosition.Character + 1,
                // Each half of a partial type is asked, and each contract the action answers, and the action is one thing to mend.
                Mistake = $"EQ2026 {place} {action.Name}",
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

    /// <summary>The actions <paramref name="type"/> answers an interface's methods with, where the type above answers none of them
    /// with the same one, or with one it overrides, which is told there.</summary>
    private static IEnumerable<(IMethodSymbol Action, IMethodSymbol Contract)> Implemented(INamedTypeSymbol type) =>
        from face in type.AllInterfaces
        from contract in face.GetMembers().OfType<IMethodSymbol>()
        where !contract.IsStatic && Reads(contract)
        let action = type.FindImplementationForInterfaceMember(contract) as IMethodSymbol
        where action is not null && Answers(action)
            && !(type.BaseType?.FindImplementationForInterfaceMember(contract) is IMethodSymbol above && Answers(above) && IsOrOverrides(action, above))
        select (action, contract);

    private static bool IsOrOverrides(IMethodSymbol method, IMethodSymbol above) =>
        SymbolEqualityComparer.Default.Equals(method, above) || method.OverriddenMethod is { } overridden && IsOrOverrides(overridden, above);

    /// <summary>Whether a call of <paramref name="contract"/> reads what it answers with nothing else to say of it: one of an action
    /// is asked where it is written, and one of a <c>[ServerOnly]</c> contract is refused there (EQ2010).</summary>
    private static bool Reads(IMethodSymbol contract) => !SynchronousActions.Is(contract) && !ServerContract.Keeps(contract);

    /// <summary>Whether <paramref name="method"/> is an action that answers something, and is the build's to refuse here: every mark of
    /// an abstract component is refused already (EQ2012).</summary>
    private static bool Answers(IMethodSymbol method) => method is { ReturnsVoid: false, ContainingType.IsAbstract: false } && SynchronousActions.Is(method);
}
