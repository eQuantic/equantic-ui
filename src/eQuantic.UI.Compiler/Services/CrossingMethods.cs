using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The methods written in the code a module holds, for a rule that asks a mark of each (#2817, #3277): a type's own and those of
/// the interfaces it takes, in every place C# lets a method's attribute stand, a local function and a lambda with the members. A
/// rule that listed the places one by one passed over the one nobody thought of.
/// </summary>
internal static class CrossingMethods
{
    /// <summary>
    /// Every method that writes an attribute in the code one module of <paramref name="type"/> is written from, once each, and
    /// every member of the interfaces it takes that does, whose mark is on what the type answers it with. What
    /// stays on the server is not read, a <c>[ServerOnly]</c> method and the body of an action, since no module holds it. A partial
    /// type's other declaration, and a nested type, are asked as their own, and so is each method of a static class that crosses
    /// as functions, where <paramref name="function"/> is the one the module holds.
    /// </summary>
    internal static IReadOnlyList<IMethodSymbol> Of(TypeDeclarationSyntax type, SemanticModel? model, SyntaxNode? function)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol self) return [];
        SemanticModel? ModelOf(SyntaxNode code) => code.SyntaxTree == model.SyntaxTree ? model : model.Compilation.ModelOf(code.SyntaxTree);
        return Held(type, self, model, function)
            .SelectMany(held => ModelOf(held.Code) is { } own ? In(held.Code, own, held.IsWritten) : []).ToList();
    }

    /// <summary>The code the module is written from: the type's own, and what the interfaces it takes declare for it. An
    /// interface's own module holds its statics alone, which no type that takes it does. What an interface declares and the
    /// type answers itself is there for the mark on the member, and its body, which <c>IsWritten</c> says, is in no module.</summary>
    private static IEnumerable<(SyntaxNode Code, bool IsWritten)> Held(TypeDeclarationSyntax type, INamedTypeSymbol self, SemanticModel model, SyntaxNode? function)
    {
        if (function is not null) return [(function, true)];
        if (type is InterfaceDeclarationSyntax) return type.AllMembers(model).Where(InterfaceStatics.Holds).Select(member => ((SyntaxNode)member, true));
        var declared = TakenMembers.Declared(self).ToList();
        var taken = declared.Count == 0 ? [] : DefaultInterfaceMembers.Of(self, model.Compilation).Select(member => member.Declaration).OfType<SyntaxNode>().ToHashSet();
        return type.Halves(model).Select(half => ((SyntaxNode)half, true)).Concat(declared.Select(member => ((SyntaxNode)member, taken.Contains(member))));
    }

    private static IEnumerable<IMethodSymbol> In(SyntaxNode code, SemanticModel model, bool isWritten)
    {
        var inAComponent = code.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } owner
            && model.GetDeclaredSymbol(owner) is INamedTypeSymbol type && UnregisteredServerActions.HasActions(type);
        bool Stays(SyntaxNode node) => Parser.ComponentParser.StaysOnTheServer(node, inAComponent, model);
        // No twin has a destructor, which the garbage collector alone calls.
        foreach (var node in code.DescendantNodesAndSelf(within => isWritten && !Stays(within) && within is not DestructorDeclarationSyntax
            && (within == code || within is not BaseTypeDeclarationSyntax or ExtensionBlockDeclarationSyntax)))
        {
            var method = node switch
            {
                // The mark of a partial method may stand on its other half.
                BaseMethodDeclarationSyntax member when (member.AttributeLists.Count > 0 || member.Modifiers.Any(SyntaxKind.PartialKeyword)) && !Stays(member) =>
                    model.GetDeclaredSymbol(member) as IMethodSymbol,
                LocalFunctionStatementSyntax { AttributeLists.Count: > 0 } local => model.GetDeclaredSymbol(local) as IMethodSymbol,
                LambdaExpressionSyntax { AttributeLists.Count: > 0 } lambda => model.GetSymbolInfo(lambda).Symbol as IMethodSymbol,
                _ => null,
            };
            if (method is not null) yield return method;
        }
    }

    /// <summary>A method as a message names it: the member it is, or the one it is written in.</summary>
    internal static string NameOf(IMethodSymbol method)
    {
        ISymbol member = method;
        while (member.ContainingSymbol is not INamedTypeSymbol) member = member.ContainingSymbol;
        var name = Quoted((member as IMethodSymbol)?.AssociatedSymbol ?? (member as IFieldSymbol)?.AssociatedSymbol ?? member);
        return method.MethodKind switch
        {
            MethodKind.LocalFunction => $"The local function '{method.Name}' of {name}",
            MethodKind.AnonymousFunction => $"A lambda of {name}",
            _ => name,
        };
    }

    internal static string Quoted(ISymbol member) => $"'{member.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}'";
}
