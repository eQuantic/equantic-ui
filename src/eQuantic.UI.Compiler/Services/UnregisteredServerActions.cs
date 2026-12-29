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
    /// interfaces the type takes, whose defaults its twin holds and whose contract it answers, and of an override of a
    /// marked method that is no action of its type. A partial type's other declaration, and a nested type, are asked as their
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
            .Concat(Overrides(type, self, model).Select(told => Refusal(told.Message, told.Name, sourcePath)))
            .Concat(function is null && type is not InterfaceDeclarationSyntax ? OfPackages(self, sourcePath) : []);
    }

    /// <summary>The code the module is written from: the type's own, and what the interfaces it takes declare for it. An
    /// interface's own module holds its statics alone, which no type that takes it does.</summary>
    private static IEnumerable<SyntaxNode> Held(TypeDeclarationSyntax type, INamedTypeSymbol self, SyntaxNode? function)
    {
        if (function is not null) return [function];
        if (type is InterfaceDeclarationSyntax) return type.Members.Where(InterfaceStatics.Holds);
        return TakenMembers.Declared(self).Prepend<SyntaxNode>(type);
    }

    /// <summary>The bodies <paramref name="type"/> answers a compiled package's marked method with, where nothing keeps them on the
    /// server. The mark is in no source to point at, and is not the app's to take off, so the body is what is told, and one that
    /// is an action itself, or is marked <c>[ServerOnly]</c>, is right.</summary>
    private static IEnumerable<CompilationError> OfPackages(INamedTypeSymbol type, string sourcePath) =>
        TakenMembers.OfPackages(type)
            .Where(taken => taken.Contract.AssociatedSymbol is null && ServerActionMark.WrittenOn(taken.Contract) is not null
                && !ServerActionMark.IsOn(taken.Written) && !PlainClassModule.IsServerOnly(taken.Written))
            .Select(taken => Refusal(MessageOfPackage(taken.Contract, taken.Written), taken.Code switch
            {
                MethodDeclarationSyntax method => method.Identifier,
                OperatorDeclarationSyntax sign => sign.OperatorToken,
                ConversionOperatorDeclarationSyntax conversion => conversion.OperatorKeyword,
                var code => code,
            }, sourcePath));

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

    /// <summary>The overrides of a marked method that are no action the browser can call. One that answers another type than its
    /// base's has a slot of its own in .NET, which inherits no mark, so the server registers the base's method for the component
    /// and answers by what that one declares: nothing at all, where it is a <c>Task</c>. One of a <c>file</c> component inherits
    /// the mark, under a name the browser does not know. Where the server registers neither, the mark is what is told.</summary>
    private static IEnumerable<(string Message, SyntaxToken Name)> Overrides(TypeDeclarationSyntax type, INamedTypeSymbol self, SemanticModel model)
    {
        if (!HasActions(self)) yield break;
        foreach (var written in type.Members.OfType<MethodDeclarationSyntax>().Where(member => member.Modifiers.Any(SyntaxKind.OverrideKeyword)))
        {
            if (model.GetDeclaredSymbol(written) is not { OverriddenMethod: { } overridden, ContainingType.IsAbstract: false, DeclaredAccessibility: Accessibility.Public } method
                || !ServerActionMark.IsOn(overridden)) continue;
            // The type parameters of a generic one are its own, and the base's another method's.
            if (!model.Compilation.ClassifyConversion(method.ReturnType,
                    (overridden.IsGenericMethod ? overridden.Construct([.. method.TypeParameters]) : overridden).ReturnType).IsIdentity)
                yield return (MessageOf(method, overridden), written.Identifier);
            else if (IsOfAFile(self) && ServerActionMark.WrittenOn(method) is null)
                yield return (Message(method, $"overrides the [ServerAction] {Named(overridden)}"), written.Identifier);
        }
    }

    /// <summary>Whether the server registers <paramref name="method"/>, or another rule says why it does not: EQ2012 of all an
    /// abstract component marks.</summary>
    private static bool IsAnswered(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation, ContainingType: { } type } && HasActions(type)
        && (type.IsAbstract || method is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public, IsStatic: false }
            && !IsOfAFile(type) && !IsSpecialName(method));

    /// <summary>Whether the app writes <c>[SpecialName]</c> on <paramref name="method"/>, which the server's registry leaves out
    /// with the accessors.</summary>
    private static bool IsSpecialName(IMethodSymbol method) => method.GetAttributes()
        .Any(mark => mark.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.SpecialNameAttribute");

    /// <summary>Whether a method of <paramref name="type"/> can be an action, whose body is written into no module.</summary>
    private static bool HasActions(INamedTypeSymbol type) => IsAComponent(type) || IsWrittenAsOne(type);

    /// <summary>Whether a base no compilation here binds hides that <paramref name="type"/> is a component, and the build
    /// writes it as one by the <c>Build</c> it declares, with a stub for its action. Any other crosses with its bodies.</summary>
    private static bool IsWrittenAsOne(INamedTypeSymbol type) => !type.BasesBind()
        && type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<ClassDeclarationSyntax>().Any(declaration => ComponentRule.Is(declaration, type));

    /// <summary>Whether <paramref name="type"/>, or a type around it, is a file's own, which the server knows by the name C#
    /// writes for it and the browser by the one it was given.</summary>
    private static bool IsOfAFile(INamedTypeSymbol type) => type.IsFileLocal || type.ContainingType is { } owner && IsOfAFile(owner);

    /// <summary>Whether the server looks for actions in <paramref name="type"/>: a <c>UiComponent</c>, which an
    /// <c>HtmlElement</c> is not. It is asked of the class itself, whatever the app calls its own, and by the name alone of a base
    /// that does not bind. One the compiler writes as an element has no stub, whatever is above it.</summary>
    private static bool IsAComponent(INamedTypeSymbol type)
    {
        if (type.ResolveComponentBase() == ComponentBaseKind.HtmlElement) return false;
        for (var at = type; at is not null; at = at.BaseType)
        {
            if (at.TypeKind == TypeKind.Error) return at.Name is "StatelessComponent" or "StatefulComponent" or "UiComponent";
            if (at.Name == "UiComponent" && at.ContainingNamespace.ToDisplayString() == "eQuantic.UI.Primitives") return true;
        }
        return false;
    }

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

    private static string MessageOfPackage(IMethodSymbol contract, IMethodSymbol written) =>
        $"{Named(written)} implements {Named(contract)}, which its package marks [ServerAction], and the server registers none for an interface's method, "
        + "so the browser would run this code itself. " + written switch
        {
            // An action is no static method, whatever the type.
            { IsStatic: true } => "Implement the interface in a [ServerOnly] class, and call that from a Server Action.",
            _ when !IsAComponent(written.ContainingType) => "Mark it [ServerOnly] and call it from a Server Action, or move it to a public method of a component and mark that.",
            { MethodKind: MethodKind.ExplicitInterfaceImplementation } => "Take it off, and implement the interface with a public method marked [ServerAction].",
            _ => "Declare it as a public method and mark it [ServerAction] here.",
        };

    private static string Message(IMethodSymbol method, string says = "is marked [ServerAction]")
    {
        ISymbol member = method;
        while (member.ContainingSymbol is not INamedTypeSymbol) member = member.ContainingSymbol;
        var type = member.ContainingType is { IsExtension: true, ContainingType: { } holder } ? holder : member.ContainingType;
        var name = Named((member as IMethodSymbol)?.AssociatedSymbol ?? (member as IFieldSymbol)?.AssociatedSymbol ?? member);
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
            _ when IsOfAFile(type) => ($"'{type.Name}' is a `file` type, which the server knows by another name than the browser", "Take the `file` off it."),
            { MethodKind: MethodKind.ExplicitInterfaceImplementation } =>
                ("one that implements an interface explicitly is not public", "Declare it as a public method."),
            { IsStatic: true } => ("this one is static", "Make it an instance method."),
            _ when IsSpecialName(method) => ("[SpecialName] leaves this one out", "Take the [SpecialName] off it."),
            _ => ("this one is not public", "Make it public."),
        };
        return $"{marked} {says}, and the server registers none for it: a Server Action is a public instance "
            + $"method of a component, and {why}. {instead}";
    }
}
