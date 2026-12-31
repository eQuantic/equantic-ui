using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The nodes of System.Text.Json (<c>JsonNode</c>, <c>JsonValue</c>, <c>JsonArray</c>, <c>JsonObject</c>), which the browser holds as
/// the JSON itself: an array, an object, a text, a number, a bool, and null for a null. What .NET's node says and JSON does not goes
/// through the runtime (<c>utils/json-node.ts</c>):
/// <list type="bullet">
/// <item>a node a page makes from a value of C#'s keeps the type it was made from, and is read as that one alone (#3330);</item>
/// <item>a member is read and written by its own name, never through what every object of JavaScript's answers to (#3331);</item>
/// <item>its text is the JSON, and a <c>JsonObject</c> counts and walks its members (#3396).</item>
/// </list>
/// Which node a value is, nothing here says: two that hold the same number are one number, so a comparison of two is refused.
/// </summary>
internal static class JsonNodes
{
    private const string Namespace = "System.Text.Json.Nodes.";
    private const string Node = Namespace + "JsonNode";
    private const string Object = Namespace + "JsonObject";

    /// <summary>Whether <paramref name="type"/> is a node, of whatever kind.</summary>
    internal static bool IsOne(ITypeSymbol? type) => MayBeAValue(type) || type.IsNamed(Namespace + "JsonArray") || type.IsNamed(Object);

    /// <summary>Whether a node of <paramref name="type"/> may hold a text, a number or a bool, which the browser holds as itself.</summary>
    internal static bool MayBeAValue(ITypeSymbol? type) => type.IsNamed(Node) || type.IsNamed(Namespace + "JsonValue");

    /// <summary>Whether <paramref name="indexer"/> is a node's, <c>node["name"]</c> or <c>node[0]</c>, whichever kind of node it is asked of.</summary>
    internal static bool IsIndexer(IPropertySymbol? indexer) =>
        indexer is { IsIndexer: true, IsStatic: false } && indexer.ContainingType.IsNamed(Node);

    /// <summary>
    /// A conversion a <c>JsonNode</c> declares: <c>(int)node</c>, which asks what kind of value it holds and whether the type holds it,
    /// and throws as .NET does where it does not, and <c>node = 3</c>, which keeps the type the value had. Null for any other conversion.
    /// </summary>
    internal static JsExpr? Conversion(IMethodSymbol method, JsExpr operand, ConversionContext context)
    {
        if (!method.ContainingType.IsNamed(Node)) return null;
        if (method.Name == "op_Implicit") return Call(Eq.NodeOf, context, operand, TypeName(method.Parameters[0].Type));
        var name = TypeName(method.ReturnType);
        return method.ReturnType.IsNullableValue() || method.ReturnType.SpecialType == SpecialType.System_String
            ? Call(Eq.ReadNode, context, operand, name, JsExpr.Literal("true"))
            : Call(Eq.ReadNode, context, operand, name);
    }

    /// <summary>The text .NET writes for <paramref name="node"/>: a text's own, and the JSON of any other. A null one writes nothing.</summary>
    internal static JsExpr Text(JsExpr node, ConversionContext context) => Call(Eq.NodeText, context, node);

    /// <summary><paramref name="node"/> on its way into an <c>object</c>, where nothing says any more that it is one.</summary>
    internal static JsExpr Held(JsExpr node, ConversionContext context) => Call(Eq.HeldNode, context, node);

    /// <summary>How many members a <c>JsonObject</c> has, or null for a value of any other type.</summary>
    internal static JsExpr? Count(ITypeSymbol? type, JsExpr receiver) =>
        type.IsNamed(Object) ? JsExpr.Member(JsExpr.Call(JsExpr.Identifier("Object.keys"), receiver), "length") : null;

    /// <summary>
    /// The members of a <c>JsonObject</c> where C# walks it (<paramref name="at"/>, the object in the bound tree: a loop, a spread and an
    /// interface it is handed on as), each a pair of its name and its node; null for anything else. As a dictionary, or a list that is
    /// written to, it is refused: the pairs are not the object, and a write to them would be lost.
    /// </summary>
    internal static JsExpr? Members(IOperation at, JsExpr node, ConversionContext context)
    {
        if (!at.Type.IsNamed(Object)) return null;
        while (at.Parent is IConversionOperation { IsImplicit: true, OperatorMethod: null } same && same.Type.IsNamed(Object)) at = same;
        switch (at.Parent)
        {
            case IForEachLoopOperation loop when loop.Collection == at:
            case ISpreadOperation:
                return Call(Eq.NodeMembers, context, node);
            case IConversionOperation { OperatorMethod: null, Type: { TypeKind: TypeKind.Interface } face }:
                if (face.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T or SpecialType.System_Collections_IEnumerable)
                    return Call(Eq.NodeMembers, context, node);
                context.Report(at.Syntax, ConversionSeverity.Error, "EQ2004", $"A 'JsonObject' held as '{face.ToDisplayString()}' has no JavaScript "
                    + "form: the browser holds the JSON itself, which is none. Read and write it as the JsonObject it is, or walk it as an IEnumerable.");
                return JsExpr.Callish("undefined");
            default:
                return null;
        }
    }

    /// <summary>
    /// Refuses a comparison of two nodes that may each be a value: .NET answers whether they are one node, and JSON says only that they
    /// hold the same text or number. A null beside one asks whether there is one, and is answered.
    /// </summary>
    internal static bool ReportIfCompared(SyntaxNode node, IOperation? left, IOperation? right, ConversionContext context)
    {
        if (Compared(left) is not { Type: var one } || Compared(right) is not { Type: var other }
            || !MayBeAValue(one) && !MayBeAValue(other) || !SaysNothing(one) || !SaysNothing(other)) return false;
        context.Report(node, ConversionSeverity.Error, "EQ2004", $"'{node}' compares two JSON nodes, which has no JavaScript translation: .NET answers "
            + "whether they are one node, and the browser holds the JSON itself, where two of the same value are one. Compare what they hold: '(int?)a == (int?)b'.");
        return true;
    }

    /// <summary>The same of a call that compares two: <c>a.Equals(b)</c>, <c>Equals(a, b)</c> and <c>ReferenceEquals(a, b)</c>.</summary>
    internal static bool ReportIfCompared(InvocationExpressionSyntax call, ConversionContext context) =>
        context.SemanticHelper.GetOperation(call) is IInvocationOperation { Arguments: var arguments } compared
        && (arguments.Length == 2
            ? ReportIfCompared(call, arguments[0].Value, arguments[1].Value, context)
            : arguments.Length == 1 && ReportIfCompared(call, compared.Instance, arguments[0].Value, context));

    /// <summary>What a side of a comparison is before C# converts it for one, or null where it is a null.</summary>
    private static IOperation? Compared(IOperation? side)
    {
        while (side is IConversionOperation { IsImplicit: true, OperatorMethod: null } converted) side = converted.Operand;
        return side is null || TranslatedOperators.IsNull(side) ? null : side;
    }

    /// <summary>Whether a value of <paramref name="type"/> may be a text or a number of JSON's, which says nothing of the node it was.</summary>
    private static bool SaysNothing(ITypeSymbol? type) => MayBeAValue(type) || type is { SpecialType: SpecialType.System_Object };

    /// <summary>.NET's name of the type a node is made from or read as, without the <c>Nullable</c> around it.</summary>
    private static JsExpr TypeName(ITypeSymbol type) => JsExpr.Literal(JsStringLiteral.Quote(type.UnwrapNullable()!.Name));

    private static JsExpr Call(string helper, ConversionContext context, params JsExpr[] arguments)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(helper), arguments);
    }
}
