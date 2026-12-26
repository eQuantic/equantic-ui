using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Which of the names a call is written with still name the same thing when it returns (#2672): <c>this</c>, a constant, a
/// readonly field of one that stays, and a variable that neither another argument of the call writes nor code the call
/// could run later, a lambda, a local function or a query. A field any code can write, a parameter by reference and a
/// primary constructor's, which is a field, never do, and neither does a readonly field where C# still writes it: in the
/// constructor that sets it, and in a struct, whose method can give <c>this</c> another value whole.
/// </summary>
internal sealed class CallNames(InvocationExpressionSyntax invocation, ConversionContext context)
{
    /// <summary>Whether <paramref name="expression"/> is written of names that stay alone, asked for a place that
    /// <paramref name="argument"/> hands, whose own names it does not count as written, or for the delegate the call runs.</summary>
    public bool Stay(ExpressionSyntax expression, ArgumentSyntax? argument = null)
    {
        expression = expression.Bare();
        if (context.Held.Of(expression) is not null) return true;
        if (expression is ThisExpressionSyntax or BaseExpressionSyntax or LiteralExpressionSyntax) return true;
        if (context.SemanticHelper.TryGetConstantValue(expression, out _)) return true;
        var symbol = context.SemanticHelper.GetSymbol(expression);
        return symbol switch
        {
            INamedTypeSymbol or INamespaceSymbol => true,
            IFieldSymbol { IsReadOnly: true } field => !IsStillSet(field)
                && (field.IsStatic || expression is not MemberAccessExpressionSyntax member || Stay(member.Expression, argument)),
            ILocalSymbol { RefKind: RefKind.None } or IParameterSymbol { RefKind: RefKind.None } =>
                !IsAPrimaryConstructors(symbol) && !WrittenByAnother(symbol, argument) && !WrittenByAFunction(symbol),
            _ => false,
        };
    }

    /// <summary>Whether C# can still write a readonly field while the call runs: the member the call is in is a constructor
    /// or an init accessor of its type, or it is a field of a struct, whose methods assign <c>this</c>.</summary>
    private bool IsStillSet(IFieldSymbol field) =>
        !field.IsStatic && field.ContainingType is { IsValueType: true, IsReadOnly: false }
        || context.SemanticHelper.Original(invocation).Ancestors()
            .TakeWhile(around => around is not TypeDeclarationSyntax)
            .Any(around => around is ConstructorDeclarationSyntax || around.IsKind(SyntaxKind.InitAccessorDeclaration));

    private static bool IsAPrimaryConstructors(ISymbol variable) =>
        variable.ReadDeclarations().Any(declared => declared.GetSyntax().Parent?.Parent is TypeDeclarationSyntax);

    /// <summary>Whether the receiver or an argument other than <paramref name="argument"/> writes the variable:
    /// <c>Two(ref i, ref cells[i])</c>, <c>Set(ref cells[i], i++)</c>.</summary>
    private bool WrittenByAnother(ISymbol variable, ArgumentSyntax? argument) =>
        invocation.Expression is MemberAccessExpressionSyntax { Expression: not (IdentifierNameSyntax or ThisExpressionSyntax or BaseExpressionSyntax) } called
            && context.SemanticHelper.GetSymbol(called.Expression) is not (INamedTypeSymbol or INamespaceSymbol) && Writes(called.Expression, variable)
        || invocation.ArgumentList.Arguments.Any(other => other != argument && other.Expression is not DeclarationExpressionSyntax
            && (other.RefOrOutKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword && Is(other.Expression, variable)
                || Writes(other.Expression, variable)));

    /// <summary>Whether a lambda, a local function or a query of the member around the call, which run when something asks
    /// them, writes a variable declared outside it.</summary>
    private bool WrittenByAFunction(ISymbol variable)
    {
        var call = context.SemanticHelper.Original(invocation);
        if (variable.ReadDeclarations() is not [var declared] || declared.SyntaxTree != call.SyntaxTree) return true;
        var member = call.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax and not GlobalStatementSyntax) ?? call.SyntaxTree.GetRoot();
        return member.DescendantNodes()
            .Where(node => node is AnonymousFunctionExpressionSyntax or QueryExpressionSyntax
                || node is LocalFunctionStatementSyntax && !node.Span.Contains(declared.Span))
            .Any(function => function is LocalFunctionStatementSyntax local
                ? local.Body is { } body ? Writes(body, variable) : local.ExpressionBody is { } arrow && Writes(arrow.Expression, variable)
                : Writes(function, variable));
    }

    /// <summary>Whether <paramref name="code"/> writes the variable, as the bound tree's data flow says; it may, where the
    /// model cannot be asked.</summary>
    private bool Writes(SyntaxNode code, ISymbol variable) =>
        context.SemanticHelper.FlowOf(code) is not { } flow || flow.WrittenInside.Contains(variable, SymbolEqualityComparer.Default);

    private bool Is(ExpressionSyntax expression, ISymbol variable) =>
        SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(expression), variable);
}
