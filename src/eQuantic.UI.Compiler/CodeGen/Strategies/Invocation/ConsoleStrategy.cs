using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Invocation;

/// <summary>
/// Strategy for Console method invocations.
/// Handles: Console.WriteLine, Console.Write → console.log
/// </summary>
public class ConsoleStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        if (node is not InvocationExpressionSyntax invocation)
            return false;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
            return false;

        var methodName = memberAccess.Name.Identifier.ValueText;
        if (methodName is not ("WriteLine" or "Write"))
            return false;

        // Check via semantic model if available
        var symbol = context.SemanticHelper.GetSymbol(invocation) as IMethodSymbol;
        if (symbol != null)
        {
            return context.SemanticHelper.IsSystemConsole(symbol.ContainingType);
        }

        // Fallback: check expression text
        var callerText = memberAccess.Expression.ToString();
        return callerText is "Console" or "console" or "System.Console";
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        
        var args = string.Join(", ", invocation.ArgumentList.Arguments.Select(a => Written(a.Expression, context)));

        return $"console.log({args})";
    }

    /// <summary>What the console is handed for an argument: the value, which it shows as it is, a list and an object of the app's
    /// included, and the text of one held as an <c>object</c> or an interface, which may be in a box, and of an enum's member, which is
    /// a key of its twin here (#3169).</summary>
    private static string Written(ExpressionSyntax argument, ConversionContext context)
    {
        var value = context.Converter.ConvertIr(argument);
        var type = context.SemanticHelper.GetType(argument);
        var asText = type?.UnwrapNullable() is { TypeKind: TypeKind.Enum } || Boxing.IsABox(type) && !Boxing.IsCollection(type);
        return JsExprWriter.Write(asText ? StringConversion.ToText(argument, value, context) : value);
    }

    public int Priority => 10; // Higher than InvocationStrategy (1)
}
