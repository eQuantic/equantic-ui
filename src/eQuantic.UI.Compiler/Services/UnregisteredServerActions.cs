using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Parser;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerAction]</c> the server registers no action for, or cannot answer, refused where the mark is written (EQ2025,
/// #2817). C# takes the attribute on any method, and the server registers one on a public instance method of a component and
/// nowhere else (<c>ServerActionRegistry.ScanAssembly</c>). On another type's method nothing kept the body on the
/// server, so it was written into the browser's module and ran there. On a component's private or static one the twin
/// held a stub that calls an action nobody serves.
/// <para>
/// A call names a component and an action, and no type argument, so .NET has no method to run for a generic one, and no
/// component to make for one of a generic component, which stands only for the heirs that override it: one that does not is
/// refused at its name, and the generic one where the code makes it. And one name is one
/// action: two of a component stop the server as it starts, which is one that hides its base's with <c>new</c> as much as two
/// that state one <c>Name</c> (#3279).
/// </para>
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
    /// interfaces the type takes, whose defaults its twin holds and whose contract it answers, of an override of a
    /// marked method that is no action of its type, and of a second action under one name. The first two are among the
    /// <paramref name="methods"/> the module is written from (<see cref="CrossingMethods.Of"/>). A partial type's other declaration, and a nested type, are asked as their
    /// own, and so is each method of a static class that crosses as functions, where <paramref name="function"/> is the
    /// one the module holds. None where <paramref name="model"/> does not hold its tree, as for
    /// <see cref="ServerMarksOnAccessors.Check"/>.
    /// </summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, IReadOnlyList<IMethodSymbol> methods, string sourcePath, SemanticModel? model, SyntaxNode? function)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol self) return [];
        var marks = from method in methods
                    let written = ServerActionMark.WrittenOn(method)?.ReadApplication()?.GetSyntax() as AttributeSyntax
                    where written is not null
                    select (Method: method, Written: written);
        return marks.DistinctBy(mark => mark.Written)
            .Where(mark => !IsAnswered(mark.Method))
            .Select(mark => Refusal(Message(mark.Method), mark.Written, sourcePath))
            .Concat(Overrides(type, self, model).Concat(SecondsOfAName(self, model).Select(second => (second.Message, second.Name))).Select(told => Refusal(told.Message, told.Name, sourcePath)))
            .Concat(IsTheFirstToClose(self, type)
                ? LeftToAGeneric(self).ExceptBy(LineOf(self).SelectMany(at => SecondsOfAName(at, model)).Select(second => second.Hides?.OriginalDefinition), action => action.OriginalDefinition, SymbolEqualityComparer.Default)
                    .Select(action => Refusal(MessageOfAGeneric(action, Sentence(ToOverride(action, self))), type.Identifier, sourcePath, action))
                : [])
            .Concat(function is null && type is not InterfaceDeclarationSyntax ? OfPackages(self, sourcePath) : []);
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

    /// <summary>The overrides of a marked method that are no action the browser can call. One that answers another type than its
    /// base's has a slot of its own in .NET, which inherits no mark, so the server registers the base's method for the component
    /// and answers by what that one declares: nothing at all, where it is a <c>Task</c>. One of a <c>file</c> component inherits
    /// the mark, under a name the browser does not know, and one no heir can override of a generic component an action the server
    /// has no component to run on. Where the server registers neither, the mark is what is told, and so it is of a generic
    /// method, unless a compiled package holds it.</summary>
    private static IEnumerable<(string Message, SyntaxToken Name)> Overrides(TypeDeclarationSyntax type, INamedTypeSymbol self, SemanticModel model)
    {
        if (!HasActions(self)) yield break;
        foreach (var written in type.Members.OfType<MethodDeclarationSyntax>().Where(member => member.Modifiers.Any(SyntaxKind.OverrideKeyword)))
        {
            if (model.GetDeclaredSymbol(written) is not { OverriddenMethod: { } overridden, ContainingType.IsAbstract: false, DeclaredAccessibility: Accessibility.Public } method
                || ServerActionMark.Of(overridden) is not { } mark || method.IsGenericMethod && mark.ReadApplication() is not null) continue;
            if (!method.IsGenericMethod && !model.Compilation.ClassifyConversion(method.ReturnType, overridden.ReturnType).IsIdentity)
                yield return (MessageOf(method, overridden), written.Identifier);
            else if ((method.IsGenericMethod || IsOfAGeneric(method) || IsOfAFile(self)) && ServerActionMark.WrittenOn(method) is null)
                yield return (Message(method, $"overrides the [ServerAction] {CrossingMethods.Quoted(overridden)}"), written.Identifier);
        }
    }

    /// <summary>The actions <paramref name="type"/> declares under a name an action before it holds, its own or one it inherits:
    /// the server lists what .NET shows of a component, a method hidden by <c>new</c> included, and keeps one method a name.
    /// Two that are one member of the twin are EQ1007's to tell, as two of one C# name and other parameters are. One that hides
    /// the first is told what mends both, so the first is not told of again, and neither is one that overrides a second a base of
    /// this type was told of.</summary>
    private static IEnumerable<(string Message, SyntaxToken Name, IMethodSymbol Second, ISymbol? Hides)> SecondsOfAName(INamedTypeSymbol type, SemanticModel model)
    {
        if (type.IsAbstract || !HasActions(type)) yield break;
        foreach (var named in ActionsOf(type).GroupBy(NameOf))
        {
            var first = named.First();
            foreach (var second in named.Skip(1).Where(method => SymbolEqualityComparer.Default.Equals(method.ContainingType, type) && TwinMethodName.Of(method) != TwinMethodName.Of(first) && !IsToldAbove(method)))
                if (second.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<MethodDeclarationSyntax>().FirstOrDefault() is { } written)
                    yield return (MessageOfASecond(named.Key, second, first), written.Identifier, second, Hides(second, first) ? first : null);
        }

        string NameOf(IMethodSymbol action) => ComponentParser.Stated(ServerActionMark.Of(action)!, "Name", model) as string ?? action.Name;

        bool IsToldAbove(IMethodSymbol second)
        {
            for (var above = second.OverriddenMethod; above is not null; above = above.OverriddenMethod)
                if (SecondsOfAName(above.ContainingType, model).Any(told => SymbolEqualityComparer.Default.Equals(told.Second, above))) return true;
            return false;
        }
    }

    /// <summary>The actions the server lists for <paramref name="type"/>, the base's first: its own and those it inherits, each as the
    /// last of its line overrides it.</summary>
    private static List<IMethodSymbol> ActionsOf(INamedTypeSymbol type)
    {
        var actions = LineOf(type).Reverse().SelectMany(at => at.GetMembers().OfType<IMethodSymbol>()).Where(method => IsRegistered(method) && ServerActionMark.IsOn(method)).ToList();
        var overridden = new HashSet<ISymbol>(actions.Select(method => method.OverriddenMethod?.OriginalDefinition).OfType<ISymbol>(), SymbolEqualityComparer.Default);
        return actions.FindAll(method => !overridden.Contains(method.OriginalDefinition));
    }

    /// <summary><paramref name="type"/> and what is above it.</summary>
    private static IEnumerable<INamedTypeSymbol> LineOf(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType) yield return at;
    }

    /// <summary>The actions of <paramref name="type"/> a generic component declares and nobody overrides on the way to it. The code is that
    /// component's, and so is the name the browser calls it by, which the server has nothing under. One no heir can override is refused at
    /// its mark, and so is one of an abstract component (EQ2012).</summary>
    private static IEnumerable<IMethodSymbol> LeftToAGeneric(INamedTypeSymbol type) =>
        ActionsOf(type).Where(IsLeftToItsHeirs);

    /// <summary>Whether <paramref name="action"/> is one of a generic component, whose heirs are what can answer it.</summary>
    private static bool IsLeftToItsHeirs(IMethodSymbol action) =>
        !action.IsGenericMethod && !action.ContainingType.IsAbstract && IsGeneric(action.ContainingType) && !IsOfAGeneric(action);

    /// <summary>Whether <paramref name="declaration"/> is where <paramref name="type"/> is told of what it inherits: it is a component the
    /// server makes, and no other is between it and the generic one, which was told first.</summary>
    private static bool IsTheFirstToClose(INamedTypeSymbol type, TypeDeclarationSyntax declaration) =>
        !type.IsAbstract && !IsGeneric(type) && HasActions(type) && type.BaseType is { } above && (above.IsAbstract || IsGeneric(above))
        && type.ReadDeclarations().FirstOrDefault()?.GetSyntax() == declaration;

    /// <summary>Refuses to make a generic component whose own actions answer nobody (<see cref="LeftToAGeneric"/>).</summary>
    internal static void ReportIfNobodyAnswers(BaseObjectCreationExpressionSyntax creation, ConversionContext context)
    {
        if (context.SemanticHelper.GetType(creation) is not INamedTypeSymbol { TypeKind: TypeKind.Class } made || !IsGeneric(made) || !HasActions(made)) return;
        foreach (var action in LeftToAGeneric(made))
            context.Report(creation, ConversionSeverity.Error, "EQ2025", MessageOfAGeneric(action, "Make a component that is not generic, derives from this one and overrides it."));
    }

    /// <summary>Refuses the code an heir overrides, named by its <c>base</c>, where that is a generic component's action.</summary>
    internal static void ReportIfNobodyAnswers(MemberAccessExpressionSyntax access, ConversionContext context)
    {
        if (IsAnsweredByNobody(access, context))
            context.Report(access, ConversionSeverity.Error, "EQ2025", MessageOfAGeneric((IMethodSymbol)context.SemanticHelper.GetSymbol(access)!, "Call it from an action of this component, which the server runs."));
    }

    /// <summary>Whether <paramref name="called"/> is a generic component's action named by an heir's <c>base</c>: the one call that
    /// still goes by that component's name.</summary>
    internal static bool IsAnsweredByNobody(ExpressionSyntax? called, ConversionContext context) =>
        called is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } && context.SemanticHelper.GetSymbol(called) is IMethodSymbol action
        && ServerActionMark.IsOn(action) && IsRegistered(action) && IsLeftToItsHeirs(action);

    /// <summary>Whether the server registers <paramref name="method"/> and can run it, or another rule says why it does not: EQ2012
    /// of all an abstract component marks.</summary>
    private static bool IsAnswered(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation, ContainingType: { IsAbstract: true } type } && HasActions(type)
        || IsRegistered(method) && !method.IsGenericMethod && !IsOfAGeneric(method) && !IsOfAFile(method.ContainingType);

    /// <summary>Whether the server lists <paramref name="method"/> among a component's actions, where it is marked.</summary>
    internal static bool IsRegistered(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public, IsStatic: false } && HasActions(method.ContainingType) && !IsSpecialName(method);

    /// <summary>Whether <paramref name="method"/> is an action of a generic component alone: one no heir can override, and give a
    /// component the server can make.</summary>
    private static bool IsOfAGeneric(IMethodSymbol method) => IsGeneric(method.ContainingType)
        && (method.ContainingType.IsSealed || method is { IsVirtual: false, IsOverride: false } or { IsSealed: true });

    /// <summary>Whether <paramref name="type"/>, or a type around it, has a type parameter.</summary>
    private static bool IsGeneric(INamedTypeSymbol type) => type.TypeParameters.Length > 0 || type.ContainingType is { } owner && IsGeneric(owner);

    /// <summary>Whether the app writes <c>[SpecialName]</c> on <paramref name="method"/>, which the server's registry leaves out
    /// with the accessors.</summary>
    private static bool IsSpecialName(IMethodSymbol method) => method.GetAttributes()
        .Any(mark => mark.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.SpecialNameAttribute");

    /// <summary>Whether a method of <paramref name="type"/> can be an action, whose body is written into no module.</summary>
    internal static bool HasActions(INamedTypeSymbol type) => IsAComponent(type) || IsWrittenAsOne(type);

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

    /// <param name="message">What it says.</param>
    /// <param name="at">Where it stands.</param>
    /// <param name="sourcePath">The file, where the tree does not say it.</param>
    /// <param name="action">The action it is about, where one place is told of several.</param>
    private static CompilationError Refusal(string message, SyntaxNodeOrToken at, string sourcePath, IMethodSymbol? action = null)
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
            Mistake = $"EQ2025 {span} {action?.Name}",
        };
    }

    private static string MessageOf(IMethodSymbol method, IMethodSymbol overridden)
    {
        var declared = overridden.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
        return $"{CrossingMethods.Quoted(method)} overrides the [ServerAction] {CrossingMethods.Quoted(overridden)} and answers "
            + $"'{method.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}', where that one answers '{declared}'. .NET keeps the "
            + $"two apart, so the server would answer the page with what {CrossingMethods.Quoted(overridden)} declares. Return '{declared}', or declare the action under another name.";
    }

    private static string MessageOfASecond(string name, IMethodSymbol second, IMethodSymbol first) =>
        $"{CrossingMethods.Quoted(second)} is a second [ServerAction] under the name '{name}', which {CrossingMethods.Quoted(first)} has in '{second.ContainingType.Name}' too: the server keeps one "
        + "action a name, and stops as it starts. " + (Hides(second, first), IsGeneric(first.ContainingType)) switch
        {
            (false, _) => "State another Name for one of them.",
            // The generic component's is answered by nobody until an heir overrides it, whatever this one is called.
            (_, true) => Sentence(ToOverride(first, second.ContainingType)),
            _ when AnswersAs(second, first) => $"State a Name for this one, or {ToOverride(first, second.ContainingType)}.",
            _ => "State a Name for this one.",
        };

    /// <summary>How <paramref name="heir"/> comes to override <paramref name="action"/>, a base's: C# takes no <c>override</c> of a method
    /// that is not virtual, beside the member that hides it, or that answers another type.</summary>
    private static string ToOverride(IMethodSymbol action, INamedTypeSymbol heir)
    {
        var hides = HiddenBy(action, heir);
        string There(string what) => $"override {what} in '{(hides?.ContainingType ?? heir).Name}'" + hides switch
        {
            null => "",
            _ when AnswersAs(hides, action) => " in place of hiding it",
            _ => $", and call the '{hides.Name}' that hides it there by another name",
        };
        var named = CrossingMethods.Quoted(action);
        return action switch
        {
            { IsSealed: true } => $"take the `sealed` off {named}, and {There("it")}",
            _ when !IsOverridable(action) => $"make {named} virtual, and {There("it")}",
            _ => There(named),
        };
    }

    private static string Sentence(string clause) => $"{char.ToUpperInvariant(clause[0])}{clause[1..]}.";

    /// <summary>What takes the place of <paramref name="action"/> on the way down to <paramref name="heir"/>, by its name.</summary>
    private static ISymbol? HiddenBy(IMethodSymbol action, INamedTypeSymbol heir) => LineOf(heir)
        .TakeWhile(at => !SymbolEqualityComparer.Default.Equals(at, action.ContainingType))
        .SelectMany(at => at.GetMembers(action.Name))
        .FirstOrDefault(member => !member.IsOverride && (member is not IMethodSymbol method || TwinMethodName.SameSignature(method, action)));

    private static bool AnswersAs(ISymbol member, IMethodSymbol action) =>
        member is IMethodSymbol { IsStatic: false } method && SymbolEqualityComparer.Default.Equals(method.ReturnType, action.ReturnType);

    /// <summary>Whether <paramref name="second"/> takes the place of <paramref name="first"/>, its base's, by <c>new</c>.</summary>
    private static bool Hides(IMethodSymbol second, IMethodSymbol first) => first.Name == second.Name && TwinMethodName.SameSignature(second, first);

    private static bool IsOverridable(IMethodSymbol method) => method is { IsVirtual: true } or { IsAbstract: true } or { IsOverride: true, IsSealed: false };

    private static string MessageOfAGeneric(IMethodSymbol action, string instead) =>
        $"{CrossingMethods.Quoted(action)} is a [ServerAction] of a generic component, and the server answers no call of it: a call from the browser names no type argument. {instead}";

    private static string MessageOfPackage(IMethodSymbol contract, IMethodSymbol written) =>
        $"{CrossingMethods.Quoted(written)} implements {CrossingMethods.Quoted(contract)}, which its package marks [ServerAction], and the server registers none for an interface's method, "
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
            { IsGenericMethod: true } => ("this one is generic, where a call from the browser names no type argument", "Write one for each type the page asks for."),
            _ when IsOfAGeneric(method) => ($"'{type.Name}' is generic, where a call from the browser names no type argument",
                "Move it to a component that is not generic, or make it virtual and override it in each one the page makes."),
            _ when IsSpecialName(method) => ("[SpecialName] leaves this one out", "Take the [SpecialName] off it."),
            _ => ("this one is not public", "Make it public."),
        };
        return $"{CrossingMethods.NameOf(method)} {says}, and the server answers no call of it: a Server Action is a public instance "
            + $"method of a component, and {why}. {instead}";
    }
}
