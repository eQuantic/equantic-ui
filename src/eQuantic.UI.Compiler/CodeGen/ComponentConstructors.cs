using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Which of a component's constructors a call runs in the browser (#2897). JavaScript gives a class one constructor, and a
/// component's takes a config object after its arguments, so how many arrive says nothing of which one C# bound, as it does for a
/// plain class (<see cref="TwinConstructor"/>). The call says it: one of them is the twin's own, which a call with no name runs,
/// and a call of any other hands its name first, <c>new Card(Symbol.for('Card(string)'), 'Hi')</c>. A name is the constructor's
/// signature, the same wherever it is written, and a symbol is no value C# holds, so no argument is taken for one.
/// </summary>
internal static class ComponentConstructors
{
    /// <summary>What names the arguments of a twin that has several constructors.</summary>
    private const string Arrived = "$a";

    private static readonly SymbolDisplayFormat Written = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

    /// <summary>
    /// The constructor a call with no name runs: the widest an app may call, a primary one before another as wide, and the first
    /// declared of two. It is the one the browser's router builds a page with and the generated factory mirrors. One only the
    /// component's own code sees comes after every other, whatever it takes. Null for a component that declares none.
    /// </summary>
    public static IMethodSymbol? DefaultOf(INamedTypeSymbol component) => component.OriginalDefinition.InstanceConstructors
        .Where(constructor => !constructor.IsImplicitlyDeclared)
        .OrderByDescending(constructor => constructor.DeclaredAccessibility
            is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal)
        .ThenByDescending(constructor => constructor.Parameters.Length)
        .ThenByDescending(IsPrimary)
        .FirstOrDefault();

    /// <summary>Whether <paramref name="constructor"/> is written in its class's own declaration.</summary>
    public static bool IsPrimary(IMethodSymbol constructor) =>
        constructor.ReadDeclarations().FirstOrDefault()?.GetSyntax() is TypeDeclarationSyntax;

    /// <summary>What a call of <paramref name="called"/> hands before its arguments: the constructor's name, or null where it is
    /// the one the twin runs with none, and for any class that is no component.</summary>
    public static JsExpr? NameOf(IMethodSymbol? called)
    {
        if (called?.OriginalDefinition is not { MethodKind: MethodKind.Constructor, IsImplicitlyDeclared: false } constructor
            || !constructor.ContainingType.IsUiComponent()
            || SymbolEqualityComparer.Default.Equals(DefaultOf(constructor.ContainingType), constructor)) return null;
        var parameters = constructor.Parameters.Select(parameter =>
            (parameter.RefKind == RefKind.None ? "" : parameter.RefKind.ToString().ToLowerInvariant() + " ") + parameter.Type.ToDisplayString(Written));
        return JsExpr.Call(JsExpr.Member(JsExpr.Identifier("Symbol"), "for"),
            JsExpr.Literal($"'{constructor.ContainingType.Name}({string.Join(", ", parameters)})'"));
    }

    /// <summary>What a call of <paramref name="called"/> passes: its name, where it has one, and then
    /// <paramref name="arguments"/>.</summary>
    public static IReadOnlyList<JsExpr> Called(IMethodSymbol? called, IReadOnlyList<JsExpr> arguments) =>
        NameOf(called) is { } name ? [name, .. arguments] : arguments;

    /// <summary>One of a twin's constructors: the name a call hands for it, null for the one it runs with none, what it takes, by
    /// the name its statements read each by and the default one left out takes, and everything it runs.</summary>
    public readonly record struct Way(JsExpr? Name, IReadOnlyList<(string Name, JsExpr? Default)> Takes, IReadOnlyList<JsStatement> Runs);

    /// <summary>The one constructor of a twin that has several: each of <paramref name="ways"/> in a branch of its own, and the one
    /// with no name last.</summary>
    public static JsClassMember Choosing(IReadOnlyList<Way> ways, bool typeAnnotations)
    {
        var annotation = typeAnnotations ? ": any" : "";
        return JsClassMember.Constructor($"...{Arrived}{(typeAnnotations ? ": any[]" : "")}", JsStatement.Block(
        [
            .. ways.Where(way => way.Name is not null).Select(way => JsStatement.If(JsExpr.Binary(Argument(0), "===", way.Name!),
                JsStatement.Block([.. Taken(way), .. way.Runs, JsStatement.Return(null)]), null)),
            .. ways.Where(way => way.Name is null).SelectMany(way => Taken(way).Concat(way.Runs)),
        ]));

        static JsExpr Argument(int place) => JsExpr.Index(JsExpr.Identifier(Arrived), JsExpr.Literal(place.ToString()));

        IEnumerable<JsStatement> Taken(Way way) => way.Takes.Select((taken, place) =>
        {
            var argument = Argument(way.Name is null ? place : place + 1);
            return JsStatement.Let(taken.Name, annotation, taken.Default is { } given
                ? JsExpr.Conditional(JsExpr.Binary(argument, "===", JsExpr.Identifier("undefined")), given, argument)
                : argument);
        });
    }
}
