using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// The dispose a <c>using</c> promises, in the one shape both forms share: the statement form
/// (<c>using (var r = …) { }</c>) and the declaration form (<c>using var r = …;</c>, which owns
/// the REST of its block). A resource that never became disposable — a null, a twin without the
/// method — is skipped rather than thrown at, the way the runtime has always treated it.
/// </summary>
public static class UsingLowering
{
    /// <summary>
    /// The resources <paramref name="declaration"/> names, and what each is held for, <paramref name="rest"/>. C# reads
    /// <c>using (A a = One(), B b = Two())</c> as one <c>using</c> inside the other, so each is declared in the <c>try</c> of
    /// the one before it: a second that throws where it is made leaves the first disposed, and they are disposed from the last
    /// to the first. The statement declared the first alone, and the body threw on the name of any other (#2983).
    /// </summary>
    /// <param name="declaration">The resources.</param>
    /// <param name="isAsync">Whether each is awaited where it is disposed.</param>
    /// <param name="scope">All the code that may write one: what they are held for, and the resources themselves, since a
    /// later one is made after those before it.</param>
    /// <param name="rest">What they are held for.</param>
    /// <param name="context">The conversion.</param>
    /// <param name="leading">What the <c>try</c> of the resource of that number, from one, starts with, if anything.</param>
    internal static IReadOnlyList<JsStatement> Declared(VariableDeclarationSyntax declaration, bool isAsync, SyntaxNode? scope,
        Func<IReadOnlyList<JsStatement>> rest, ConversionContext context, Func<int, IReadOnlyList<JsStatement>>? leading = null) =>
        From(declaration, 0, isAsync, scope, rest, context, leading ?? (_ => []));

    private static IReadOnlyList<JsStatement> From(VariableDeclarationSyntax declaration, int at, bool isAsync, SyntaxNode? scope,
        Func<IReadOnlyList<JsStatement>> rest, ConversionContext context, Func<int, IReadOnlyList<JsStatement>> leading)
    {
        if (at == declaration.Variables.Count) return rest();
        var variable = declaration.Variables[at];
        var symbol = context.SemanticHelper.GetDeclaredSymbol(variable) as ILocalSymbol;
        var type = symbol?.Type
            ?? (variable.Initializer is { } start ? context.SemanticHelper.GetType(start.Value) : null)
            ?? (declaration.Type.IsVar ? null : context.SemanticHelper.GetType(declaration.Type));
        return Held(variable.Identifier.ValueText.ToJsIdentifier(), type, variable.Initializer?.Value, variable, isAsync,
            isWritten: ValueCopies.DeclaredAs([symbol], scope, context) == "let",
            () => [.. leading(at + 1), .. From(declaration, at + 1, isAsync, scope, rest, context, leading)], context);
    }

    /// <summary>
    /// One resource of <paramref name="type"/>, held under <paramref name="name"/> for <paramref name="rest"/>. The variable is
    /// one of its own, so a <c>Dispose</c> that writes the value it is called on writes the variable's, which is given its copy
    /// first as at any other call of such a method (<see cref="ValueCopies"/>): <c>using (var g = kept) { }</c> disposed
    /// <c>kept</c> (#2982).
    /// </summary>
    internal static IReadOnlyList<JsStatement> Held(string name, ITypeSymbol? type, ExpressionSyntax? value, SyntaxNode at, bool isAsync,
        bool isWritten, Func<IReadOnlyList<JsStatement>> rest, ConversionContext context)
    {
        // What the value declares (`using (var r = Open(out var size))`) is read by whatever the resource is held for.
        var origin = at.FirstAncestorOrSelf<StatementSyntax>();
        var declared = origin is not null && context.DeclaredAhead.Contains(origin) ? "" : ExpressionVariableScanner.Declarations(value, context).TrimEnd();
        var made = value is null ? JsExpr.Literal("null") : context.Converter.ConvertIr(value);
        var dispose = DisposeOf(type, isAsync, context);
        var held = type.UnwrapNullable();
        if (held is INamedTypeSymbol named) dispose?.ReportIfHostOnly(value ?? at, context, named);
        var copied = dispose is not null && ValueCopies.WritesA(held, dispose, context)
            ? JsStatement.Expression(ValueCopies.Owned(held!, JsExpr.Identifier(name), context))
            : null;

        IReadOnlyList<JsStatement> body;
        context.Depth++;
        try { body = rest(); }
        finally { context.Depth--; }

        var statements = new List<JsStatement>();
        if (declared.Length > 0) statements.Add(JsStatement.Raw(declared) with { Origin = origin });
        statements.Add((isWritten || copied is not null ? JsStatement.Let(name, "", made) : JsStatement.Const(name, made)) with { Origin = origin });
        statements.Add(JsStatement.Try(JsStatement.Block(body), null, JsStatement.Block([Dispose(name, copied, isAsync)])) with { Origin = origin });
        return statements;
    }

    private static JsStatement Dispose(string resource, JsStatement? copied, bool isAsync)
    {
        var sync = When("dispose", JsExpr.Call(JsExpr.Member(JsExpr.Identifier(resource), "dispose")), null);
        return isAsync ? When("disposeAsync", JsExpr.Opaque($"await {resource}.disposeAsync()"), sync) : sync;

        JsStatement When(string method, JsExpr call, JsStatement? otherwise) => JsStatement.If(
            JsExpr.Opaque($"{resource} && typeof {resource}.{method} === 'function'"),
            JsStatement.Block(copied is null ? [JsStatement.Expression(call)] : [copied, JsStatement.Expression(call)]),
            otherwise);
    }

    /// <summary>The method a <c>using</c> calls on a resource of <paramref name="resourceType"/>: what answers the interface,
    /// or the type's own by name, and the interface's on one of a type parameter.</summary>
    private static IMethodSymbol? DisposeOf(ITypeSymbol? resourceType, bool isAsync, ConversionContext context)
    {
        var methodName = isAsync ? "DisposeAsync" : "Dispose";
        var interfaceName = isAsync ? "System.IAsyncDisposable" : "System.IDisposable";
        var contract = (context.ProjectCompilation ?? context.SemanticModel?.Compilation)
            ?.GetTypeByMetadataName(interfaceName)
            ?.GetMembers(methodName).OfType<IMethodSymbol>().FirstOrDefault();
        if (resourceType.UnwrapNullable() is not INamedTypeSymbol type)
            return resourceType.UnwrapNullable() is ITypeParameterSymbol ? contract : null;
        return type.TypeKind == TypeKind.Interface
            ? OwnDispose(type, methodName) ?? contract
            : (contract is not null && type.AllInterfaces.Any(face =>
                SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, contract.ContainingType.OriginalDefinition))
                ? type.FindImplementationForInterfaceMember(contract) as IMethodSymbol
                : null) ?? OwnDispose(type, methodName);
    }

    private static IMethodSymbol? OwnDispose(INamedTypeSymbol type, string name)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (at.GetMembers(name).OfType<IMethodSymbol>()
                    .FirstOrDefault(method => method is { IsStatic: false, Parameters.Length: 0 }) is { } own)
                return own;
        return null;
    }
}
