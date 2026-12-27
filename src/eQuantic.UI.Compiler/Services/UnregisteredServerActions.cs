using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerAction]</c> the server registers no action for, refused where the mark is written (EQ2025, #2817). C#
/// takes the attribute on any method, and the server registers one on a public instance method of a component and
/// nowhere else (<c>ServerActionRegistry.ScanAssembly</c>). On another type's method nothing kept the body on the
/// server, so it was written into the browser's module and ran there. On a component's private or static one the twin
/// held a stub that calls an action nobody serves.
/// <para>
/// The question is asked of every mark the type's own code carries, whatever C# lets it stand on, and answered by the
/// one shape the server registers, so a new place for a mark is refused until the server registers it. An accessor's is
/// EQ2019's (<see cref="ServerMarksOnAccessors"/>), and a method's of an abstract component EQ2012's.
/// </para>
/// </summary>
internal static class UnregisteredServerActions
{
    /// <summary>
    /// The refusals of <paramref name="type"/>'s twin: of the marks written in its own declaration, and of those in the
    /// interfaces it takes, whose defaults its twin holds and whose contract it answers, and which have no module of
    /// their own to be asked in. A partial type's other declaration, and a nested type, are asked as their own. None
    /// where <paramref name="model"/> does not hold its tree, as for <see cref="ServerMarksOnAccessors.Check"/>.
    /// </summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol self) return [];
        return self.AllInterfaces
            .SelectMany(face => face.OriginalDefinition.ReadDeclarations())
            .Select(reference => reference.GetSyntax())
            .OfType<TypeDeclarationSyntax>()
            .Prepend(type)
            .Distinct()
            .SelectMany(declaration => Marks(declaration, declaration.SyntaxTree == model.SyntaxTree ? model : model.Compilation.ModelOf(declaration.SyntaxTree)))
            .Where(mark => !IsAnswered(mark.Method))
            .Select(mark => Refusal(mark.Method, mark.Written, sourcePath));
    }

    /// <summary>Every method the code of <paramref name="declaration"/> marks, with the mark as it is written there: a
    /// member, an extension block's, a local function and a lambda. A partial method's two halves share one mark, which
    /// stands on one of them.</summary>
    private static IEnumerable<(IMethodSymbol Method, AttributeSyntax Written)> Marks(TypeDeclarationSyntax declaration, SemanticModel? model)
    {
        if (model is null) yield break;
        foreach (var node in declaration.DescendantNodes(within => within == declaration || within is not BaseTypeDeclarationSyntax or ExtensionBlockDeclarationSyntax))
        {
            var method = node switch
            {
                BaseMethodDeclarationSyntax { AttributeLists.Count: > 0 } member => model.GetDeclaredSymbol(member) as IMethodSymbol,
                LocalFunctionStatementSyntax { AttributeLists.Count: > 0 } local => model.GetDeclaredSymbol(local) as IMethodSymbol,
                LambdaExpressionSyntax { AttributeLists.Count: > 0 } lambda => model.GetSymbolInfo(lambda).Symbol as IMethodSymbol,
                _ => null,
            };
            if (method is not null && ServerActionMark.WrittenOn(method)?.ReadApplication()?.GetSyntax() is AttributeSyntax written && node.Contains(written))
                yield return (method, written);
        }
    }

    /// <summary>Whether the server registers <paramref name="method"/>, or another rule says why it does not.</summary>
    private static bool IsAnswered(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Ordinary, ContainingType: { } type } && (IsAComponent(type) || IsWrittenAsOne(type))
        && (type.IsAbstract || method is { DeclaredAccessibility: Accessibility.Public, IsStatic: false });

    /// <summary>Whether a base no compilation here binds hides that <paramref name="type"/> is a component, and the build
    /// writes it as one by the <c>Build</c> it declares, with a stub for its action. Any other crosses with its bodies.</summary>
    private static bool IsWrittenAsOne(INamedTypeSymbol type) => !type.BasesBind()
        && type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<ClassDeclarationSyntax>().Any(declaration => ComponentRule.Is(declaration, type));

    /// <summary>Whether the server looks for actions in <paramref name="type"/>: a <c>UiComponent</c>, which an
    /// <c>HtmlElement</c> is not.</summary>
    private static bool IsAComponent(INamedTypeSymbol type) => type.ResolveComponentBase()
        is ComponentBaseKind.StatelessComponent or ComponentBaseKind.StatefulComponent or ComponentBaseKind.UiComponent;

    private static CompilationError Refusal(IMethodSymbol method, AttributeSyntax written, string sourcePath)
    {
        var span = written.GetLocation().GetLineSpan();
        return new CompilationError
        {
            Code = "EQ2025",
            Message = Message(method),
            SourcePath = string.IsNullOrEmpty(span.Path) ? sourcePath : span.Path,
            Line = span.StartLinePosition.Line + 1,
            Column = span.StartLinePosition.Character + 1,
            // Every type that takes an interface meets the mark in it, and it is one thing to mend.
            Mistake = $"EQ2025 {span}",
        };
    }

    private static string Message(IMethodSymbol method)
    {
        ISymbol member = method;
        while (member.ContainingSymbol is not INamedTypeSymbol) member = member.ContainingSymbol;
        var type = member.ContainingType is { IsExtension: true, ContainingType: { } holder } ? holder : member.ContainingType;
        var name = $"'{((member as IMethodSymbol)?.AssociatedSymbol ?? member).ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}'";
        var marked = method.MethodKind switch
        {
            MethodKind.LocalFunction => $"The local function '{method.Name}' of {name}",
            MethodKind.AnonymousFunction => $"A lambda of {name}",
            _ => name,
        };
        var (why, instead) = method switch
        {
            _ when !IsAComponent(type) => type.TypeKind == TypeKind.Interface
                ? ("an interface's method is none, whichever component implements it",
                    "Mark the method of the component that implements it, and take the mark off here.")
                : ($"'{type.Name}' is no component, so the browser would run this code itself",
                    "Declare it as a public method of a component, or mark it [ServerOnly] and call it from a Server Action."),
            { MethodKind: not (MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation) } =>
                ("this is none of them", "Move the code into one and mark that."),
            { MethodKind: MethodKind.ExplicitInterfaceImplementation } =>
                ("one that implements an interface explicitly is not public", "Declare it as a public method."),
            { IsStatic: true } => ("this one is static", "Make it an instance method."),
            _ => ("this one is not public", "Make it public."),
        };
        return $"{marked} is marked [ServerAction], and the server registers none for it: a Server Action is a public instance "
            + $"method of a component, and {why}. {instead}";
    }
}
