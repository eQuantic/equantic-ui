using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The default interface members a class relies on (#414). JavaScript has no interfaces, so a
/// member an interface implements for the classes that do not declare it has to be written into
/// the twin of each class that takes it. Nothing wrote it: <c>ICodeLanguage.Rules</c> is a default
/// property, <c>PlainTextLanguage</c> relies on it, and its twin had no <c>rules</c>, so every
/// plain-text <c>CodeBlock</c> threw on <c>indentWidth</c> in the browser.
/// </summary>
internal static class DefaultInterfaceMembers
{
    /// <summary>A default member a class takes: the implementation that applies to it, its
    /// declaration where the compilation has one, and the interface member it answers. An interface
    /// compiled into a referenced assembly has no declaration, and its body cannot be written. One the interface keeps for
    /// itself (<see cref="InterfacesOwnMemberExtensions"/>) and a private helper answer no interface member: no class implements
    /// them, so their contract is null.</summary>
    internal readonly record struct Inherited(ISymbol Implementation, MemberDeclarationSyntax? Declaration, ISymbol? Contract);

    /// <summary>
    /// Every default member <paramref name="type"/> takes from an interface, in the order the
    /// interfaces and their members are declared. The implementation is the one the language picks
    /// for the class, so a derived interface's override of a base interface's member wins over the
    /// base's default. A member whose implementation the base class takes too is left to the base:
    /// its twin carries it, and the prototype chain hands it down. One the base answers with a LESS
    /// specific default (the class lists an interface that overrides it) is the class's own, written
    /// over the base's: skipping every interface the base implements dropped it, and the class
    /// answered with its base's default (found in review, #418).
    /// <para>
    /// A default or a helper marked <c>[ServerOnly]</c>, or one that fulfils a contract the server calls, is none of them: no
    /// twin holds it, so it is left
    /// out here, before the helpers the defaults reach are collected, and every reader of the list (the
    /// emitters, the import scan, the EQ1007 guard) reads the same set. Left out by the emitters alone,
    /// a private helper only such a default calls still crossed with its server code, and a record whose
    /// member was named like the default was refused as two members on one name (Copilot's review of
    /// #1151). An event is left out with both its accessors, which carry the mark C# lets no event carry (#3277).
    /// </para>
    /// <para>
    /// The enumeration interfaces' members the twin holds once by their contract are left out here as they are of a class that
    /// declares them (<see cref="IterableTwin.LeavesOut"/>, #3291).
    /// </para>
    /// <para>
    /// One an interface declares inside a type that stays on the server stays with it (#3190): no module is written for that
    /// type, and its code is no more the browser's in the twin of a class that takes it. The interface carries no mark of its
    /// own, which C# has no place for, so the type around it is asked (<see cref="HostOnlySymbolExtensions.IsKeptOut"/>). Its
    /// helpers go with it: only a default of the same interface can call one.
    /// </para>
    /// </summary>
    public static IReadOnlyList<Inherited> Of(INamedTypeSymbol type, Compilation compilation)
    {
        var inherited = new List<Inherited>();
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var contract in type.AllInterfaces)
        {
            // What the interface keeps for itself, which no type implements (#3292). One body answers for every construction of
            // the interface, and for every type below the one that takes it first.
            if (type.BaseType?.AllInterfaces.Any(face => SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, contract.OriginalDefinition)) != true)
                foreach (var own in contract.GetMembers().Where(member => member.IsAnInterfacesOwn()))
                    if (!StaysWhole(own) && !contract.IsKeptOut() && seen.Add(own.OriginalDefinition) && DeclarationOf(own) is { } declared)
                        inherited.Add(new Inherited(own, declared, Contract: null));

            foreach (var member in contract.GetMembers())
            {
                if (member.IsStatic || member is not (IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary }))
                    continue;
                if (type.FindImplementationForInterfaceMember(member) is not { } implementation
                    || implementation.ContainingType.TypeKind != TypeKind.Interface
                    || implementation.IsAbstract
                    || StaysWhole(implementation)
                    || IterableTwin.LeavesOut(implementation)
                    || implementation.ContainingType.IsKeptOut()
                    || !seen.Add(implementation))
                    continue;
                if (type.BaseType?.FindImplementationForInterfaceMember(member) is { } based
                    && SymbolEqualityComparer.Default.Equals(based, implementation))
                    continue;
                inherited.Add(new Inherited(implementation, DeclarationOf(implementation), member));
            }
        }

        // A default may call a PRIVATE member of its interface, which no class implements and the
        // language hands to none: it travels with the defaults that call it, directly or through
        // another helper, and only with those. Copying every helper put members nothing calls into
        // every twin, and one could collide with a name the class uses (found in review, #418).
        var pending = new Queue<MemberDeclarationSyntax>(inherited.Select(member => member.Declaration).OfType<MemberDeclarationSyntax>());
        while (pending.Count > 0)
        {
            var declaration = pending.Dequeue();
            if (compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
            foreach (var name in RunTimeNames(declaration, model))
            {
                if (model.GetSymbolInfo(name).Symbol is not { IsStatic: false, IsAbstract: false } helper
                    || helper.DeclaredAccessibility != Accessibility.Private
                    || helper.ContainingType?.TypeKind != TypeKind.Interface
                    || helper is not (IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary })
                    || StaysWhole(helper)
                    || !seen.Add(helper))
                    continue;
                var helperDeclaration = DeclarationOf(helper);
                inherited.Add(new Inherited(helper, helperDeclaration, Contract: null));
                if (helperDeclaration is not null) pending.Enqueue(helperDeclaration);
            }
        }
        return inherited;
    }

    /// <summary>Whether nothing of <paramref name="member"/> crosses: a method that stays on the server, or an event both of
    /// whose accessors do.</summary>
    private static bool StaysWhole(ISymbol member) => member is IEventSymbol { AddMethod: { } add, RemoveMethod: { } remove }
        ? Services.PlainClassModule.IsServerOnly(add) && Services.PlainClassModule.IsServerOnly(remove)
        : Services.PlainClassModule.IsServerOnly(member);

    /// <summary>The code of <paramref name="declaration"/> that crosses: without its attributes, which are metadata, and the
    /// accessor of an event that stays on the server where the other crosses.</summary>
    private static IEnumerable<SyntaxNode> Crossing(MemberDeclarationSyntax declaration, SemanticModel model) =>
        declaration.DescendantNodes(node => node is not AttributeListSyntax && !Parser.ComponentParser.StaysOnTheServer(node, inAComponent: false, model));

    /// <summary>
    /// The names a declaration reaches when it RUNS in the browser: every name in it, except one inside
    /// <c>nameof(…)</c>, which the compiler turns into text, and one in an attribute, which is metadata
    /// (found in review, #418). <c>Show() => nameof(Hidden)</c> copied the private <c>Hidden()</c> into
    /// the twin and took its name from a field of the class, and a static named only there read as
    /// one the default calls.
    /// </summary>
    private static IEnumerable<SimpleNameSyntax> RunTimeNames(MemberDeclarationSyntax declaration, SemanticModel model) =>
        Crossing(declaration, model).OfType<SimpleNameSyntax>()
            .Where(name => !name.Ancestors().OfType<InvocationExpressionSyntax>().Any(invocation => invocation.IsNameOf(model)));

    private static MemberDeclarationSyntax? DeclarationOf(ISymbol member) =>
        member.ReadDeclarations().FirstOrDefault()?.GetSyntax() as MemberDeclarationSyntax;

    /// <summary>
    /// Whether the runtime carries <paramref name="contract"/>'s defaults (the runtime's
    /// <c>interface-defaults.ts</c>): a public interface of one of the assemblies the runtime provides,
    /// which an app compiles against as METADATA, so the twin of an app's theme, language or
    /// completion provider delegates to it. <c>VocabularyInterfaceDefaultsTests</c> fails when a
    /// default of theirs has no copy there. The assembly is asked, not only the namespace: another
    /// assembly can declare an interface in the vocabulary's namespace, and its twin delegated to a
    /// copy the runtime does not have (found in review, #418).
    /// </summary>
    public static bool RuntimeCarries(INamedTypeSymbol contract) =>
        contract.DeclaredAccessibility == Accessibility.Public
        && contract.ContainingAssembly?.Name is { } assembly
        && Services.RuntimeProvidedTypeScanner.RuntimeAssemblies.Contains(assembly)
        && contract.IsRuntimeProvided();

    /// <summary>
    /// The member a twin delegates a vocabulary default with: its name, the parameters of a method,
    /// and the call to the runtime's copy, which takes the instance first
    /// (<c>ICodeLanguage.rules(this)</c>, <c>IAppTheme.code(this, kind)</c>).
    /// </summary>
    public static (string Name, IReadOnlyList<string> Parameters, string Call) Delegation(ISymbol implementation)
    {
        var name = implementation.Name.ToCamelCase();
        IReadOnlyList<string> parameters = implementation is IMethodSymbol method
            ? method.Parameters.Select(parameter => parameter.Name.ToJsIdentifier()).ToList()
            : [];
        var call = $"{implementation.ContainingType.Name}.{name}(this{string.Concat(parameters.Select(parameter => ", " + parameter))})";
        return (name, parameters, call);
    }

    /// <summary>
    /// The static member of an interface a default's body reaches that its copy in a class cannot reach, if any
    /// (found in review, #418): one of an interface whose statics the build writes in no module
    /// (<see cref="InterfaceStatics"/>, #2655), a <c>static abstract</c> one, which a type parameter alone reaches
    /// (<see cref="ClosedStatics.RefusedThrough"/>), or a generic interface's own, which C# keeps per closed type, where
    /// the copy has no closed type in hand: a member its body names, or an operator it applies that its twin calls, and
    /// not a compiled type's, a number's through <c>INumber&lt;T&gt;</c> among them, which is refused where it is applied. A constant is one for every closed
    /// type, and is read off the interface's class (<see cref="ClosedStatics"/>), so it needs none.
    /// </summary>
    public static ISymbol? InterfaceStaticIn(MemberDeclarationSyntax declaration, SemanticModel model) =>
        RunTimeNames(declaration, model).Select(name => model.GetSymbolInfo(name).Symbol)
            .Concat(OperatorsCalled(declaration, model))
            .FirstOrDefault(symbol => symbol is { IsStatic: true, ContainingType.TypeKind: TypeKind.Interface }
                and not ITypeSymbol and not IFieldSymbol { IsConst: true }
                && (EachTypesOwn(symbol) || !InterfaceStatics.AreWritten(symbol.ContainingType)
                    || symbol.ContainingType.KeepsPerClosure()
                    && SymbolEqualityComparer.Default.Equals(symbol.ContainingType, symbol.ContainingType.OriginalDefinition)));

    /// <summary>Whether <paramref name="member"/>, an interface's static, is one each type that implements the interface
    /// has of its own.</summary>
    private static bool EachTypesOwn(ISymbol member) => member.IsAbstract || member.IsVirtual;

    /// <summary>The operators a declaration applies that a twin calls as statics, which no name in it says, the one a condition
    /// asks a value's truth of among them, which no syntax of its own says either.</summary>
    private static IEnumerable<ISymbol> OperatorsCalled(MemberDeclarationSyntax declaration, SemanticModel model) =>
        Crossing(declaration, model)
            .Where(node => node is BinaryExpressionSyntax or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax
                or AssignmentExpressionSyntax)
            .Select(node => model.GetSymbolInfo(node).Symbol).OfType<IMethodSymbol>()
            .Concat(Crossing(declaration, model).OfType<ExpressionSyntax>()
                .Select(tested => ValueFlow.TruthOf(model.GetOperation(tested))?.OperatorMethod).OfType<IMethodSymbol>())
            .Where(method => method.MethodKind == MethodKind.UserDefinedOperator && UserDefinedOperators.OperatorCrosses(method));

    /// <summary>The error for a default that reaches a static member of an interface.</summary>
    public static string Homeless(INamedTypeSymbol type, ISymbol implementation, ISymbol reached) =>
        $"{type.Name} relies on the default {implementation.ContainingType.Name}.{implementation.Name}, which uses "
        + $"{reached.ContainingType.Name}.{reached.Name}, a static member of "
        + (EachTypesOwn(reached)
            ? "an interface that each type implements for itself, and the browser carries no type arguments at run time to "
              + "say whose it is"
            : reached.ContainingType.KeepsPerClosure()
            ? "a generic interface, which C# keeps for each closed type, and the browser carries no type arguments at run "
              + "time to say which one's it is"
            : "an interface the build writes no module for")
        + $", so the default cannot be written into {type.Name}'s twin. Declare "
        + $"{implementation.Name} in {type.Name}, or keep {type.Name} out of client code.";

    /// <summary>The error for a vocabulary default event: the runtime carries its interface, and a twin reaches
    /// the runtime's copy of a default method or property by delegating to it, which an event's accessors have
    /// no form for (#1511). None of the vocabulary's interfaces declares one.</summary>
    public static string Undelegated(INamedTypeSymbol type, ISymbol implementation) =>
        $"{type.Name} relies on the default event {implementation.ContainingType.Name}.{implementation.Name}, "
        + $"whose interface the runtime carries, but a twin delegates only a default method or property to the "
        + $"runtime's copy, so the browser's {type.Name} would have no accessors for {implementation.Name}. "
        + $"Declare {implementation.Name} in {type.Name}, or keep {type.Name} out of client code.";

    /// <summary>
    /// The error for a default whose body cannot be written and that the runtime does not carry:
    /// its interface is compiled into a referenced assembly outside the vocabulary, so the
    /// transpiler has its signature and not its code, and the twin would answer the member with
    /// undefined. An error, since the SDK's own defaults reach every app through the runtime and
    /// what is left is an interface the developer can act on: measured, the documentation site, the
    /// dashboard sample and the app template raise it nowhere.
    /// </summary>
    public static string Unreadable(INamedTypeSymbol type, ISymbol implementation) =>
        $"{type.Name} relies on the default {implementation.ContainingType.Name}.{implementation.Name}, "
        + $"whose body is compiled into {implementation.ContainingAssembly?.Name ?? "a referenced assembly"} "
        + $"and cannot be transpiled, so the browser's {type.Name} would have no {implementation.Name}. "
        + $"Declare {implementation.Name} in {type.Name}, or keep {type.Name} out of client code.";
}
