using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where a derived type's fields and properties have to hold their first values while a base's constructor runs (#2772).
/// <para>
/// C# runs a derived type's initializers before its base's constructor, so a constructor that reads a property the derived
/// type overrides, or calls a method it overrides, meets the derived type's values: <c>Shell() { Slug =
/// Title.ToLowerInvariant(); }</c> under <c>override string Title { get; } = "Home"</c> answers <c>home</c>. JavaScript gives
/// a derived constructor no <c>this</c> until <c>super()</c> returns, so the twin wrote those values after the base's body
/// had read them as undefined.
/// </para>
/// <para>
/// So the derived constructor HANDS its starts over: it evaluates them where C# does, gives the runtime a function that
/// writes them (<c>$eq.starts.hand</c>), and calls its base inside a <c>try</c> that takes the function back whatever
/// happens. The topmost type of the chain whose constructor can reach a member another type supplies TAKES them, once its
/// own members are started and before its body runs (<c>$eq.starts.take</c>): every write, the derived types' first, then
/// lands before any code that could read it, and what the body then writes stands, as in C#.
/// </para>
/// <para>
/// Whether a constructor can reach such a member is read from its body and from every body of the chain it calls, so a type
/// whose constructor touches only what is its own costs nothing, and neither does one derived from it.
/// </para>
/// </summary>
internal static class HandedStarts
{
    /// <summary>Whether <paramref name="type"/>'s constructor takes the starts its derived types hand over: it can reach a
    /// member they supply, and no base's constructor could before it.</summary>
    public static bool AreTakenBy(INamedTypeSymbol? type) =>
        type is { IsSealed: false, IsValueType: false } && ReachesADerivedMember(type) && !AreHandedBy(type);

    /// <summary>Whether <paramref name="type"/>'s constructor hands its starts over: a base's constructor can reach a member
    /// a derived type supplies.</summary>
    public static bool AreHandedBy(INamedTypeSymbol? type)
    {
        for (var above = type?.BaseType; above is not null; above = above.BaseType)
            if (ReachesADerivedMember(above)) return true;
        return false;
    }

    /// <summary>
    /// The base's call with the <paramref name="starts"/> handed over around it, for the constructor of the twin named
    /// <paramref name="twin"/>.
    /// </summary>
    public static IReadOnlyList<JsStatement> Handing(string twin, IReadOnlyList<JsStatement> starts, IReadOnlyList<JsStatement> baseCall,
        bool annotations, JsLayout layout)
    {
        if (starts.Count == 0) return baseCall;
        var write = JsExpr.FunctionBlock(annotations ? "this: any" : "", JsStatement.Block(starts), layout, depth: 2);
        return
        [
            JsStatement.Const(Handed, JsExpr.Call(JsExpr.Identifier(Eq.StartsHand), JsExpr.Identifier(twin), write)),
            JsStatement.Try(JsStatement.Block(baseCall), null, JsStatement.Block([
                JsStatement.Expression(JsExpr.Call(JsExpr.Identifier(Eq.StartsBack), JsExpr.Identifier(Handed))),
            ])),
        ];
    }

    /// <summary>What the constructor of the twin named <paramref name="twin"/> runs, once its own members are started, to
    /// have its derived types' written.</summary>
    public static JsStatement Taking(string twin) =>
        JsStatement.Expression(JsExpr.Call(JsExpr.Identifier(Eq.StartsTake), JsExpr.This, JsExpr.Identifier("new.target"),
            JsExpr.Identifier(twin)));

    /// <summary>The constructor's local that says what it handed over: a name no C# name and no other of the twin's own
    /// takes.</summary>
    private const string Handed = "$handed";

    /// <summary>
    /// Whether a constructor <paramref name="type"/> declares can reach a member a derived type supplies. Read from the
    /// syntax, a source type's alone: a property, a method, an event or an indexer another type can override, named with no
    /// receiver or on <c>this</c>, in the body or in a body of the chain it reaches, and <c>this</c> handed to anything
    /// else, which may read whatever it likes. An <c>HtmlElement</c>'s twin starts its members its own way (#1541).
    /// </summary>
    private static bool ReachesADerivedMember(INamedTypeSymbol type)
    {
        if (type.IsSealed || type.ResolveComponentBase() == ComponentBaseKind.HtmlElement) return false;
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        return type.OriginalDefinition.InstanceConstructors
            .SelectMany(constructor => constructor.ReadDeclarations())
            .Select(reference => reference.GetSyntax())
            .OfType<ConstructorDeclarationSyntax>()
            .Any(constructor => Reaches((SyntaxNode?)constructor.Body ?? constructor.ExpressionBody, type.OriginalDefinition, seen));
    }

    private static bool Reaches(SyntaxNode? body, INamedTypeSymbol type, HashSet<ISymbol> seen) =>
        body is not null && body.DescendantNodes(node => node is not BaseTypeDeclarationSyntax).Any(node => node switch
        {
            // `this` as a value: an argument, an assignment's right side, a returned one.
            ThisExpressionSyntax { Parent: not (MemberAccessExpressionSyntax or ElementAccessExpressionSyntax) } => true,
            ElementAccessExpressionSyntax { Expression: ThisExpressionSyntax } =>
                Members(type, member => member is IPropertySymbol { IsIndexer: true }).Any(indexer => SuppliedOrReached(indexer, type, seen)),
            // An extension called on `this` takes it as its first argument.
            SimpleNameSyntax { Parent: MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } } name when IsAnExtension(name, type) => true,
            SimpleNameSyntax name when IsAMembers(name) =>
                Members(type, member => member.Name == name.Identifier.ValueText).Any(member => SuppliedOrReached(member, type, seen)),
            _ => false,
        });

    /// <summary>Whether <paramref name="name"/>, on <c>this</c>, is a member no type of the chain declares, which an extension
    /// is: asked of the model, and by the names of the chain where there is none.</summary>
    private static bool IsAnExtension(SimpleNameSyntax name, INamedTypeSymbol type)
    {
        if ((type.ContainingAssembly as ISourceAssemblySymbol)?.Compilation.ModelOf(name.SyntaxTree)?.GetSymbolInfo(name).Symbol
            is not { ContainingType: { } declaring }) return Members(type, member => member.Name == name.Identifier.ValueText).Count == 0;
        for (var holder = type; holder is not null; holder = holder.BaseType)
            if (SymbolEqualityComparer.Default.Equals(holder.OriginalDefinition, declaring.OriginalDefinition)) return false;
        return true;
    }

    /// <summary>Whether <paramref name="name"/> stands where a member of the instance can be read: with no receiver, or on
    /// <c>this</c>. On <c>base</c> it is taken as on <c>this</c>, which only ever answers yes once too often.</summary>
    private static bool IsAMembers(SimpleNameSyntax name) => name.Parent switch
    {
        MemberAccessExpressionSyntax access when access.Name == name => access.Expression is ThisExpressionSyntax or BaseExpressionSyntax,
        MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax or QualifiedNameSyntax or AliasQualifiedNameSyntax => false,
        _ => true,
    };

    /// <summary>Whether a derived type can supply <paramref name="member"/>, or its own body reaches one it can.</summary>
    private static bool SuppliedOrReached(ISymbol member, INamedTypeSymbol type, HashSet<ISymbol> seen)
    {
        if (member.IsStatic || !seen.Add(member)) return false;
        if (member.IsAbstract || member.IsVirtual || member is { IsOverride: true, IsSealed: false }) return true;
        return member is IMethodSymbol or IPropertySymbol or IEventSymbol
            && member.ReadDeclarations().Select(reference => reference.GetSyntax()).Any(declaration => Reaches(declaration switch
            {
                MethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody,
                PropertyDeclarationSyntax { ExpressionBody: { } value } => value,
                IndexerDeclarationSyntax { ExpressionBody: { } value } => value,
                BasePropertyDeclarationSyntax { AccessorList: { } accessors } => accessors,
                _ => null,
            }, type, seen));
    }

    /// <summary>The members of <paramref name="type"/> and of its bases a predicate takes, each override in the place of the
    /// member it overrides.</summary>
    private static List<ISymbol> Members(INamedTypeSymbol type, Func<ISymbol, bool> isAsked)
    {
        var members = new List<ISymbol>();
        var overridden = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        for (var holder = type; holder is not null; holder = holder.BaseType)
        {
            foreach (var member in holder.GetMembers())
            {
                if (!isAsked(member)) continue;
                if (!overridden.Contains(member.OriginalDefinition)) members.Add(member);
                if ((member as IPropertySymbol)?.OverriddenProperty is { } property) overridden.Add(property.OriginalDefinition);
                else if ((member as IMethodSymbol)?.OverriddenMethod is { } method) overridden.Add(method.OriginalDefinition);
                else if ((member as IEventSymbol)?.OverriddenEvent is { } raised) overridden.Add(raised.OriginalDefinition);
            }
        }
        return members;
    }
}
