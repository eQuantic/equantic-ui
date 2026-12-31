using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// Statements that step one <c>uint</c> one after another, as a generator of noise does (<c>s ^= s &lt;&lt; 13; s ^= s
/// &gt;&gt; 17; s ^= s &lt;&lt; 5;</c>), settle it once, in the last of them: between two of them the variable is read by
/// 32-bit operators alone, which take its low 32 bits whatever its sign (<see cref="IntegerWidth.Unsettled"/>), and nothing
/// else runs. Settled in each, the number passed through the variable as a double, since half of them are past what an engine
/// holds as an integer, and the noise of a sound cost WebKit's engine more than the rest of its sample (#3249).
/// </summary>
internal static class SettledRun
{
    /// <summary><paramref name="written"/>, what <paramref name="first"/> became, without its settling where
    /// <paramref name="next"/>, which became <paramref name="follows"/>, writes the same variable from its bits.</summary>
    public static JsStatement Before(StatementSyntax first, JsStatement written, StatementSyntax next, JsStatement follows, ConversionContext context) =>
        written is JsExpressionStatement { Expr: JsBinary { Operator: "=", Right: JsBinary { Operator: ">>>", Right: JsLiteral { Text: "0" } } } step } statement
        && follows is JsExpressionStatement { Expr: JsBinary { Operator: "=" } after }
        && Stepped(first, context) is { } variable && SymbolEqualityComparer.Default.Equals(variable, Stepped(next, context))
        && JsExprWriter.Write(step.Left) is var name && JsExprWriter.Write(after.Left) == name && Bare.IsMatch(name)
        && ReadsBitsAlone(after.Right, name, asBits: false)
            ? statement with { Expr = step with { Right = IntegerWidth.Unsettled(step.Right) } }
            : written;

    /// <summary>A name, or a member of one or of <c>this</c>: reaching it runs nothing, and reaches the same variable twice. Through
    /// a call or a property, <c>Next()._hash</c>, the second write may be another object's.</summary>
    private static readonly Regex Bare = new(@"^[\w$]+(?:\.[\w$#]+)?$", RegexOptions.Compiled);

    /// <summary>The variable a statement of its own assigns, where a write is a write: a field, a local or a parameter. A
    /// property's setter is handed the value, and what a reference names may be one.</summary>
    private static ISymbol? Stepped(StatementSyntax statement, ConversionContext context) =>
        statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
            ? context.SemanticHelper.GetSymbol(assignment.Left) switch
            {
                IFieldSymbol { RefKind: RefKind.None, Type.SpecialType: SpecialType.System_UInt32 } field => field,
                ILocalSymbol { RefKind: RefKind.None, Type.SpecialType: SpecialType.System_UInt32 } local => local,
                IParameterSymbol { RefKind: RefKind.None, Type.SpecialType: SpecialType.System_UInt32 } parameter => parameter,
                _ => null,
            }
            : null;

    /// <summary>Whether <paramref name="value"/> is made of literals, locals and the variable <paramref name="name"/> alone, so
    /// that nothing it does can refuse or run code, and reads the variable under a 32-bit operator only.</summary>
    private static bool ReadsBitsAlone(JsExpr value, string name, bool asBits) => value switch
    {
        JsGroup group => ReadsBitsAlone(group.Inner, name, asBits),
        JsLiteral => true,
        JsBinary { Operator: "&" or "|" or "^" or "<<" or ">>" or ">>>" } bits =>
            ReadsBitsAlone(bits.Left, name, asBits: true) && ReadsBitsAlone(bits.Right, name, asBits: true),
        _ when JsExprWriter.Write(value) == name => asBits,
        JsIdentifier { Name: var local } => !local.Contains('.'),
        _ => false,
    };
}
