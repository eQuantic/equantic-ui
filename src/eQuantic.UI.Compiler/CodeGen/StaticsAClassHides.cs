using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The base class's statics a derived class's twin has to hand on itself (#2885). Every JavaScript class has a <c>name</c>
/// and a <c>length</c> of its own, which nothing can write, so over <c>Bag</c>'s <c>static string Name</c> the C#
/// <c>Kid.Name</c> read the text "Kid", a write of it threw, and <c>Kid.Length(…)</c> called a number. The class that
/// declares one defines it over JavaScript's; a class that derives from it hands it on from its base, which may hand it on
/// in turn. No other name is taken: <c>prototype</c> is refused (EQ1007).
/// <para>
/// A write goes to the base where the base keeps the one static. A generic base's closed types share a twin, and a write
/// through one is left as it is (#2813): refused by JavaScript, never kept in the others' place.
/// </para>
/// </summary>
internal static class StaticsAClassHides
{
    private static readonly string[] Taken = ["name", "length"];

    /// <summary>The members <paramref name="type"/>'s twin hands on, none for a type that derives from no class that
    /// declares one.</summary>
    /// <param name="type">The declaration whose twin is being written.</param>
    /// <param name="model">The model of its tree; nothing is handed on without one.</param>
    /// <param name="annotate">Whether the module is TypeScript.</param>
    public static IEnumerable<JsClassMember> HandedOn(TypeDeclarationSyntax type, SemanticModel? model, bool annotate) =>
        model?.GetDeclaredSymbol(type) is INamedTypeSymbol { TypeKind: TypeKind.Class } declared
            ? Taken.Where(name => Declared(declared, name) is null).SelectMany(name => HandedOn(declared, name, annotate))
            : [];

    private static IEnumerable<JsClassMember> HandedOn(INamedTypeSymbol type, string name, bool annotate)
    {
        ISymbol? inherited = null;
        for (var at = type.BaseType; at is not null && inherited is null; at = at.BaseType) inherited = Declared(at, name);
        if (inherited is null) yield break;

        var held = JsExpr.Member(JsExpr.Identifier("super"), name);
        if (inherited is IMethodSymbol)
        {
            yield return JsClassMember.Method("static ", name, "", annotate ? "...args: any[]" : "...args", annotate ? ": any" : "",
                JsStatement.Return(JsExpr.Call(held, JsExpr.Spread(JsExpr.Identifier("args")))));
            yield break;
        }

        yield return JsClassMember.Getter("static ", name, annotate ? ": any" : "", JsStatement.Return(held));
        if (!inherited.ContainingType.IsGenericType
            && inherited is IFieldSymbol { IsReadOnly: false } or IPropertySymbol { SetMethod: not null } or IEventSymbol)
            yield return JsClassMember.Setter("static ", name, annotate ? "value: any" : "value",
                JsStatement.Expression(JsExpr.Binary(held, "=", JsExpr.Identifier("value"))));
    }

    /// <summary>The static <paramref name="type"/> declares that its twin writes as <paramref name="name"/>. A constant is one,
    /// though each read of it is its value, so the type that declares it defines the name.</summary>
    private static ISymbol? Declared(INamedTypeSymbol type, string name) => type.GetMembers().FirstOrDefault(member =>
        member is { IsStatic: true, IsImplicitlyDeclared: false }
            and (IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary })
        && member.MemberTwinName() == name);
}
