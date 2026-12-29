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
    /// Every method that writes an attribute in the code one module of <paramref name="type"/> is written from, once each. What
    /// stays on the server is not read, a <c>[ServerOnly]</c> method and the body of an action, since no module holds it. A partial
    /// type's other declaration, and a nested type, are asked as their own, and so is each method of a static class that crosses
    /// as functions, where <paramref name="function"/> is the one the module holds.
    /// </summary>
    internal static IEnumerable<IMethodSymbol> Of(TypeDeclarationSyntax type, INamedTypeSymbol self, SemanticModel model, SyntaxNode? function)
    {
        SemanticModel? ModelOf(SyntaxNode code) => code.SyntaxTree == model.SyntaxTree ? model : model.Compilation.ModelOf(code.SyntaxTree);
        return Held(type, self, function).SelectMany(code => ModelOf(code) is { } own ? In(code, own) : []);
    }

    /// <summary>The code the module is written from: the type's own, and what the interfaces it takes declare for it. An
    /// interface's own module holds its statics alone, which no type that takes it does.</summary>
    private static IEnumerable<SyntaxNode> Held(TypeDeclarationSyntax type, INamedTypeSymbol self, SyntaxNode? function)
    {
        if (function is not null) return [function];
        if (type is InterfaceDeclarationSyntax) return type.Members.Where(InterfaceStatics.Holds);
        return TakenMembers.Declared(self).Prepend<SyntaxNode>(type);
    }

    private static IEnumerable<IMethodSymbol> In(SyntaxNode code, SemanticModel model)
    {
        var inAComponent = code.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } owner
            && model.GetDeclaredSymbol(owner) is INamedTypeSymbol type && UnregisteredServerActions.HasActions(type);
        bool Stays(SyntaxNode node) => Parser.ComponentParser.StaysOnTheServer(node, inAComponent, model);
        foreach (var node in code.DescendantNodesAndSelf(within => !Stays(within)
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
