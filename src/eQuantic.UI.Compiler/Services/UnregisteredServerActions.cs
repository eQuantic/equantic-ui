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
/// The question is asked of every mark in the code a module is written from, whatever C# lets it stand on, and answered by
/// the one shape the server registers, so a new place for a mark is refused until the server registers it. An accessor's is
/// EQ2019's (<see cref="ServerMarksOnAccessors"/>), and a method's of an abstract component EQ2012's.
/// </para>
/// </summary>
internal static class UnregisteredServerActions
{
    /// <summary>
    /// The refusals of one module of <paramref name="type"/>: of the marks written in the code it holds, of those in the
    /// interfaces the type takes, whose defaults its twin holds and whose contract it answers, and of an override that
    /// changes what a marked method answers. A partial type's other declaration, and a nested type, are asked as their
    /// own, and so is each method of a static class that crosses as functions, where <paramref name="function"/> is the
    /// one the module holds. None where <paramref name="model"/> does not hold its tree, as for
    /// <see cref="ServerMarksOnAccessors.Check"/>.
    /// </summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model, SyntaxNode? function = null)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol self) return [];
        SemanticModel? ModelOf(SyntaxNode code) => code.SyntaxTree == model.SyntaxTree ? model : model.Compilation.ModelOf(code.SyntaxTree);
        return Held(type, self, function)
            .SelectMany(code => ModelOf(code) is { } own ? Marks(code, own) : [])
            .DistinctBy(mark => mark.Written)
            .Where(mark => !IsAnswered(mark.Method))
            .Select(mark => Refusal(Message(mark.Method), mark.Written, sourcePath))
            .Concat(AnswersOtherwise(type, model).Select(changed => Refusal(MessageOf(changed.Method, changed.Base), changed.Name, sourcePath)));
    }

    /// <summary>The code the module is written from: the type's own, and what the interfaces it takes declare for it. An
    /// interface's own module holds its statics alone, which no type that takes it does.</summary>
    private static IEnumerable<SyntaxNode> Held(TypeDeclarationSyntax type, INamedTypeSymbol self, SyntaxNode? function)
    {
        if (function is not null) return [function];
        if (type is InterfaceDeclarationSyntax) return type.Members.Where(InterfaceStatics.Holds);
        return self.AllInterfaces.SelectMany(face => face.OriginalDefinition.ReadDeclarations())
            .Select(reference => reference.GetSyntax())
            .OfType<TypeDeclarationSyntax>()
            .SelectMany(face => face.Members.Where(member => member is not BaseTypeDeclarationSyntax && !InterfaceStatics.Holds(member)))
            .Prepend<SyntaxNode>(type);
    }

    /// <summary>Every method <paramref name="code"/> marks, with the mark as it is written: a member, an extension block's, a
    /// local function and a lambda. What stays on the server is not read, a <c>[ServerOnly]</c> method and the body of an
    /// action, since no module holds it.</summary>
    private static IEnumerable<(IMethodSymbol Method, AttributeSyntax Written)> Marks(SyntaxNode code, SemanticModel model)
    {
        var inAComponent = code.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } owner
            && model.GetDeclaredSymbol(owner) is INamedTypeSymbol type && HasActions(type);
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
            if (method is not null && ServerActionMark.WrittenOn(method)?.ReadApplication()?.GetSyntax() is AttributeSyntax written)
                yield return (method, written);
        }
    }

    /// <summary>The overrides of a marked method that answer another type than it does. .NET gives such an override a slot of
    /// its own, which inherits no mark, so the server registers the base's method for the component and answers by what that
    /// one declares: nothing at all, where it is a <c>Task</c>.</summary>
    private static IEnumerable<(IMethodSymbol Method, IMethodSymbol Base, SyntaxToken Name)> AnswersOtherwise(TypeDeclarationSyntax type, SemanticModel model)
    {
        foreach (var written in type.Members.OfType<MethodDeclarationSyntax>().Where(member => member.Modifiers.Any(SyntaxKind.OverrideKeyword)))
            if (model.GetDeclaredSymbol(written) is { OverriddenMethod: { } overridden, ContainingType.IsAbstract: false } method && ServerActionMark.IsOn(overridden)
                && !model.Compilation.ClassifyConversion(method.ReturnType, overridden.ReturnType).IsIdentity)
                yield return (method, overridden, written.Identifier);
    }

    /// <summary>Whether the server registers <paramref name="method"/>, or another rule says why it does not: EQ2012 of all an
    /// abstract component marks.</summary>
    private static bool IsAnswered(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation, ContainingType: { } type } && HasActions(type)
        && (type.IsAbstract || method is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public, IsStatic: false });

    /// <summary>Whether a method of <paramref name="type"/> can be an action, whose body is written into no module.</summary>
    private static bool HasActions(INamedTypeSymbol type) => IsAComponent(type) || IsWrittenAsOne(type);

    /// <summary>Whether a base no compilation here binds hides that <paramref name="type"/> is a component, and the build
    /// writes it as one by the <c>Build</c> it declares, with a stub for its action. Any other crosses with its bodies.</summary>
    private static bool IsWrittenAsOne(INamedTypeSymbol type) => !type.BasesBind()
        && type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<ClassDeclarationSyntax>().Any(declaration => ComponentRule.Is(declaration, type));

    /// <summary>Whether the server looks for actions in <paramref name="type"/>: a <c>UiComponent</c>, which an
    /// <c>HtmlElement</c> is not.</summary>
    private static bool IsAComponent(INamedTypeSymbol type) => type.ResolveComponentBase()
        is ComponentBaseKind.StatelessComponent or ComponentBaseKind.StatefulComponent or ComponentBaseKind.UiComponent;

    private static CompilationError Refusal(string message, SyntaxNodeOrToken at, string sourcePath)
    {
        var span = at.GetLocation()!.GetLineSpan();
        return new CompilationError
        {
            Code = "EQ2025",
            Message = message,
            SourcePath = string.IsNullOrEmpty(span.Path) ? sourcePath : span.Path,
            Line = span.StartLinePosition.Line + 1,
            Column = span.StartLinePosition.Character + 1,
            // Every type that takes an interface meets the mark in it, and it is one thing to mend.
            Mistake = $"EQ2025 {span}",
        };
    }

    private static string Named(ISymbol member) => $"'{member.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}'";

    private static string MessageOf(IMethodSymbol method, IMethodSymbol overridden)
    {
        var declared = overridden.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
        return $"{Named(method)} overrides the [ServerAction] {Named(overridden)} and answers "
            + $"'{method.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}', where that one answers '{declared}'. .NET keeps the "
            + $"two apart, so the server would answer the page with what {Named(overridden)} declares. Return '{declared}', or declare the action under another name.";
    }

    private static string Message(IMethodSymbol method)
    {
        ISymbol member = method;
        while (member.ContainingSymbol is not INamedTypeSymbol) member = member.ContainingSymbol;
        var type = member.ContainingType is { IsExtension: true, ContainingType: { } holder } ? holder : member.ContainingType;
        var name = Named((member as IMethodSymbol)?.AssociatedSymbol ?? member);
        var marked = method.MethodKind switch
        {
            MethodKind.LocalFunction => $"The local function '{method.Name}' of {name}",
            MethodKind.AnonymousFunction => $"A lambda of {name}",
            _ => name,
        };
        var (why, instead) = method switch
        {
            // Said before what the type is: [ServerOnly] keeps no local function and no lambda on the server.
            { MethodKind: not (MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation) } =>
                ("this is none of them", "Move the code into one and mark that."),
            { ContainingType.TypeKind: TypeKind.Interface, IsStatic: false } =>
                ("an interface's method is none, whichever component implements it", "Mark the method of the component that implements it, and take the mark off here."),
            _ when !IsAComponent(type) => ($"'{type.Name}' is no component, so the browser would run this code itself",
                "Declare it as a public method of a component, or mark it [ServerOnly] and call it from a Server Action."),
            { MethodKind: MethodKind.ExplicitInterfaceImplementation } =>
                ("one that implements an interface explicitly is not public", "Declare it as a public method."),
            { IsStatic: true } => ("this one is static", "Make it an instance method."),
            _ => ("this one is not public", "Make it public."),
        };
        return $"{marked} is marked [ServerAction], and the server registers none for it: a Server Action is a public instance "
            + $"method of a component, and {why}. {instead}";
    }
}
