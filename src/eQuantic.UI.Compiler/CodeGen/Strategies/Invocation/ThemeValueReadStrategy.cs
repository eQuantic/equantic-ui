using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Invocation;

/// <summary>
/// A read of a theme's own value (#2464), <c>context.Theme.Value&lt;Inks&gt;()</c> and
/// <c>theme.Values.Get&lt;Inks&gt;()</c>, lowered with the record's .NET full name and its twin:
/// <c>AppThemeExtensions.value(context.theme, "Cura.Theme.Inks", Inks)</c>. A type argument does not reach
/// JavaScript, and the browser needs both: the name finds the payload the server wrote under
/// <c>Type.FullName</c>, a nested type's with its <c>+</c>, and the twin revives it by its
/// <c>$hydration</c> and finds a record a subtree's <c>With</c> laid over by its class. It is the reason
/// <see cref="InheritedLookupStrategy"/> hands <c>DependOn&lt;T&gt;()</c> its twin.
/// <para>
/// Bound by the symbols the compilation resolves (<see cref="ThemeValueCalls"/>), never by the name: a
/// list's <c>Get&lt;T&gt;</c> is another method. A read the browser could not answer is refused (EQ2020): a
/// type argument JavaScript erases, a type parameter or a generic record; a record with a member that has
/// no form on the wire, named, by the rule the build's analyzer reads (<see cref="ThemeRecordShape"/>); and a
/// record the browser has no twin of, a package's that carries no sources, named by its assembly
/// (<see cref="TwinlessTypeExtensions.PackageReason"/>).
/// </para>
/// </summary>
internal sealed class ThemeValueReadStrategy : IExpressionIrStrategy, ILowersByTypeArgument
{
    /// <summary>Before the ordinary invocation, which writes the call with its type argument dropped.</summary>
    public int Priority => 10;

    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax invocation && Read(invocation, context) is not null;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var method = Read(invocation, context)!;
        // The extension called as the static it is takes the theme as its argument; any other read is made on its
        // receiver.
        var receiverSyntax = method is { IsExtensionMethod: true, ReducedFrom: null }
            ? invocation.ArgumentList.Arguments[0].Expression
            : (invocation.Expression as MemberAccessExpressionSyntax)?.Expression;
        if (receiverSyntax is null) return JsExpr.Opaque(context.Unhandled(node, "theme value read"));

        var record = method.TypeArguments[0];
        if (Refusal(record) is { } why)
        {
            context.Report(node, ConversionSeverity.Error, "EQ2020",
                $"'{record.ToDisplayString()}' cannot be read from the theme in code that crosses to the browser: {why}.");
            return JsExpr.Opaque(node.ToString());
        }

        var named = (INamedTypeSymbol)record;
        var receiver = context.Converter.ConvertIr(receiverSyntax);
        var name = JsExpr.Literal(JsStringLiteral.Quote(FullName(named)));
        var twin = JsExpr.Identifier(named.IntroduceTwin(context));
        var read = method.Name.ToCamelCase();
        // The extension goes to the runtime's static home with the theme first, as every call to one does; the set's
        // own read stays on the set.
        return method.IsExtensionMethod
            ? JsExpr.Call(JsExpr.Member(JsExpr.Identifier((method.ReducedFrom ?? method).ContainingType.IntroduceTwin(context)), read),
                receiver, name, twin)
            : JsExpr.Call(JsExpr.Member(receiver, read), name, twin);
    }

    /// <summary>A group of a read is the arrow over the read (<see cref="Expressions.MethodGroupStrategy"/>), which
    /// hands on the record's name and twin as this does.</summary>
    public bool LowersByTypeArgument(IMethodSymbol method, ConversionContext context) => Reads(method, context);

    /// <summary>The read this invocation binds to, or null for any other method.</summary>
    private static IMethodSymbol? Read(InvocationExpressionSyntax invocation, ConversionContext context) =>
        context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol method && Reads(method, context) ? method : null;

    /// <summary>
    /// Whether <paramref name="method"/> is one of the two reads. They are resolved from the compilation the model
    /// answered from, so a method of another type that shares a name is never one; only a generic method of one type
    /// argument is asked.
    /// </summary>
    private static bool Reads(IMethodSymbol method, ConversionContext context) =>
        method is { TypeArguments.Length: 1 }
        && context.SemanticModel?.Compilation is { } compilation
        && compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.ThemeValues") is { } values
        && compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.AppThemeExtensions") is { } extensions
        && new ThemeValueCalls(values, extensions).Reads(method);

    /// <summary>Why the browser could not answer a read of <paramref name="record"/>, or null when it can.</summary>
    private static string? Refusal(ITypeSymbol record)
    {
        if (record is not INamedTypeSymbol named)
            return "its type argument is a type parameter, which JavaScript erases, so nothing names the record the "
                + "theme carries. Read it where the record's type is written";
        for (var type = named; type is not null; type = type.ContainingType)
        {
            if (type.IsGenericType)
                return "it is generic, and JavaScript erases its type arguments, so neither its name nor its twin "
                    + "could tell one of its constructions from another. Declare a record that is not generic";
        }
        if (ThemeRecordShape.Refusal(named) is { } refused)
            return refused.Member.Length == 0
                ? refused.Why
                : $"its member '{refused.Member}' is {refused.Why}, so the server cannot write it into the page and "
                  + "the browser cannot revive it";
        if (!PatternConverter.IsAJsClass(named))
            return (named.IsPackages() ? named.PackageReason() : "the browser has no twin to revive it on")
                + ". A record of a theme's values is read where the build has its source: in the app, in a project it "
                + "references, or in a package that carries its sources, whose records the build transpiles";
        return null;
    }

    /// <summary>
    /// The name .NET's <c>Type.FullName</c> gives a type that is not generic, which is what the server writes each
    /// record under: its namespace, then its containing types and itself joined by <c>+</c>.
    /// </summary>
    private static string FullName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var owner = type.ContainingType; owner is not null; owner = owner.ContainingType)
            name = owner.MetadataName + "+" + name;
        for (var space = type.ContainingNamespace; space is { IsGlobalNamespace: false }; space = space.ContainingNamespace)
            name = space.MetadataName + "." + name;
        return name;
    }
}
