using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Invocation;

/// <summary>
/// <c>Console.WriteLine</c> and <c>Console.Write</c>: <c>console.log</c> of the one text .NET writes. The arguments went on one by one,
/// so a format was printed as it is written and a value as JavaScript shows it (#3280). The browser's console has no line that is
/// left open, so each <c>Write</c> is a line of its own there.
/// </summary>
public class ConsoleStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        if (node is not InvocationExpressionSyntax invocation)
            return false;

        var name = invocation.Expression switch
        {
            MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
            // `WriteLine(…)` alone, through a `using static System.Console;`.
            IdentifierNameSyntax bare => bare.Identifier.ValueText,
            _ => null,
        };
        if (name is not ("WriteLine" or "Write"))
            return false;

        // Check via semantic model if available
        if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol method)
            return context.SemanticHelper.IsSystemConsole(method.ContainingType);

        // Fallback: check expression text
        return invocation.Expression is MemberAccessExpressionSyntax { Expression: var receiver }
            && receiver.ToString() is "Console" or "console" or "System.Console";
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context) =>
        JsExpr.Call(JsExpr.Member(JsExpr.Identifier("console"), "log"), Written((InvocationExpressionSyntax)node, context));

    /// <summary>The text the call writes. A line of nothing is an empty text: <c>console.log()</c> shows no line at all.</summary>
    private static JsExpr Written(InvocationExpressionSyntax invocation, ConversionContext context)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count == 0) return JsExpr.Literal("''");

        var method = context.SemanticHelper.GetSymbol(invocation) as IMethodSymbol;
        if (method is not null && Chars(method, context) is { } chars)
            return ParameterTemplate.Call(chars, null, invocation, method, context);

        // A null array of values writes each hole as nothing, where string.Format refuses it.
        if (method is null ? arguments.Count > 1 : method.Parameters.Any(parameter => parameter.Name == "format"))
            return JsExpr.Callish(StringStaticStrategy.FormatCall(invocation, arguments, context,
                noArray: method?.Parameters[^1].Type is INamedTypeSymbol ? null : "[null, null]"));

        return Text(arguments[0], context);
    }

    /// <summary>The text of the one value an overload takes.</summary>
    private static JsExpr Text(ArgumentSyntax argument, ConversionContext context)
    {
        var converted = context.Converter.ConvertIr(argument.Expression);

        // A type of the app's that converts to what the overload takes arrives converted, and is written as what it converts to. The
        // operator may stand outside a conversion to the base that declares it, and the value inside parentheses.
        for (var bound = context.SemanticHelper.GetArgument(argument)?.Value; bound is IConversionOperation { IsImplicit: true } step; bound = step.Operand)
        {
            if (step.OperatorMethod is not null) return StringConversion.TextOf(step, converted, context);
        }

        // .NET prints an exception's stack too, which the browser's tools show of the exception itself and no text of it holds. One
        // that writes a text of its own is that text, which only the exception can say: a variable is typed Exception as a rule.
        if (IsAnException(context.SemanticHelper.GetType(argument.Expression)))
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.ExceptionShown), converted);
        }
        return StringConversion.ToText(argument.Expression, converted, context);
    }

    /// <summary>Whether the type is an exception's, or a type parameter held to one.</summary>
    private static bool IsAnException(ITypeSymbol? type) =>
        type is ITypeParameterSymbol parameter ? parameter.ConstraintTypes.Any(IsAnException) : ExceptionTypes.Is(type);

    /// <summary>The text of the chars an overload takes, none for a null array: an array, a part of one, or a span, which is held as
    /// the text or as the array it was made of. Null for an overload that takes none.</summary>
    private static string? Chars(IMethodSymbol method, ConversionContext context)
    {
        switch (method.Parameters[0].Type)
        {
            case IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Char } when method.Parameters.Length == 1:
                return "({0} ?? []).join('')";
            case IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Char }:
                context.UsedHelpers.Add(Eq.Import);
                return $"{Eq.CharsWritten}({{0}}, {{1}}, {{2}})";
            case INamedTypeSymbol { Name: "ReadOnlySpan", TypeArguments: [{ SpecialType: SpecialType.System_Char }] }:
                return "[...({0} ?? [])].join('')";
            default:
                return null;
        }
    }

    public int Priority => 10; // Higher than InvocationStrategy (1)
}
