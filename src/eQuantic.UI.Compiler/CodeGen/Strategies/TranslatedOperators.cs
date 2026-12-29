using System.Collections.Generic;
using System.Collections.Frozen;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The operators and the conversions a COMPILED type declares that the browser answers as .NET does, one signature each, and the
/// refusal of every other one (#3257).
/// <para>
/// JavaScript has no operator of a type's own, so one the build has no translation for was written as JavaScript's own, or as the
/// operand alone, and said nothing: <c>(Half)0.1 + (Half)0.2</c> was never rounded, an <c>Int128</c> divided into fractions, two
/// vectors the server sent were added into a text, and <c>version &lt; other</c> compared two texts. What the page showed
/// depended on whether the values happened to answer alike.
/// </para>
/// <para>
/// So the list is of what IS translated, never of what is not: an operator the next .NET brings, or a package's, is refused until
/// someone translates it and adds its signature here with a row that runs on both sides
/// (<c>TranslatedOperatorsConformanceTests</c>, which fails on a signature with no row). A whole type is never an entry, since the
/// one operator nobody looked at is how this began.
/// </para>
/// </summary>
public static class TranslatedOperators
{
    /// <summary>The signatures, each as C#'s documentation names it, a conversion's with what it answers.</summary>
    public static IReadOnlyCollection<string> Signatures { get; } = FrozenSet.ToFrozenSet(
    [
        // A date, and what a span moves it by.
        "M:System.DateTime.op_Equality(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_Inequality(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_LessThan(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_LessThanOrEqual(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_GreaterThan(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_GreaterThanOrEqual(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_Subtraction(System.DateTime,System.DateTime)",
        "M:System.DateTime.op_Addition(System.DateTime,System.TimeSpan)",
        "M:System.DateTime.op_Subtraction(System.DateTime,System.TimeSpan)",
        // An instant, and the date that becomes one.
        "M:System.DateTimeOffset.op_Equality(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_Inequality(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_LessThan(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_LessThanOrEqual(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_GreaterThan(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_GreaterThanOrEqual(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_Subtraction(System.DateTimeOffset,System.DateTimeOffset)",
        "M:System.DateTimeOffset.op_Addition(System.DateTimeOffset,System.TimeSpan)",
        "M:System.DateTimeOffset.op_Subtraction(System.DateTimeOffset,System.TimeSpan)",
        "M:System.DateTimeOffset.op_Implicit(System.DateTime)~System.DateTimeOffset",
        // A day.
        "M:System.DateOnly.op_Equality(System.DateOnly,System.DateOnly)",
        "M:System.DateOnly.op_Inequality(System.DateOnly,System.DateOnly)",
        "M:System.DateOnly.op_LessThan(System.DateOnly,System.DateOnly)",
        "M:System.DateOnly.op_LessThanOrEqual(System.DateOnly,System.DateOnly)",
        "M:System.DateOnly.op_GreaterThan(System.DateOnly,System.DateOnly)",
        "M:System.DateOnly.op_GreaterThanOrEqual(System.DateOnly,System.DateOnly)",
        // A time of day.
        "M:System.TimeOnly.op_Equality(System.TimeOnly,System.TimeOnly)",
        "M:System.TimeOnly.op_Inequality(System.TimeOnly,System.TimeOnly)",
        "M:System.TimeOnly.op_LessThan(System.TimeOnly,System.TimeOnly)",
        "M:System.TimeOnly.op_LessThanOrEqual(System.TimeOnly,System.TimeOnly)",
        "M:System.TimeOnly.op_GreaterThan(System.TimeOnly,System.TimeOnly)",
        "M:System.TimeOnly.op_GreaterThanOrEqual(System.TimeOnly,System.TimeOnly)",
        "M:System.TimeOnly.op_Subtraction(System.TimeOnly,System.TimeOnly)",
        // A span.
        "M:System.TimeSpan.op_Equality(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_Inequality(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_LessThan(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_LessThanOrEqual(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_GreaterThan(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_GreaterThanOrEqual(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_Addition(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_Subtraction(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_Division(System.TimeSpan,System.TimeSpan)",
        "M:System.TimeSpan.op_Division(System.TimeSpan,System.Double)",
        "M:System.TimeSpan.op_Multiply(System.TimeSpan,System.Double)",
        "M:System.TimeSpan.op_Multiply(System.Double,System.TimeSpan)",
        "M:System.TimeSpan.op_UnaryNegation(System.TimeSpan)",
        "M:System.TimeSpan.op_UnaryPlus(System.TimeSpan)",
        // A Guid is its text, whose digits stand in the order .NET compares its fields.
        "M:System.Guid.op_Equality(System.Guid,System.Guid)",
        "M:System.Guid.op_Inequality(System.Guid,System.Guid)",
        "M:System.Guid.op_LessThan(System.Guid,System.Guid)",
        "M:System.Guid.op_LessThanOrEqual(System.Guid,System.Guid)",
        "M:System.Guid.op_GreaterThan(System.Guid,System.Guid)",
        "M:System.Guid.op_GreaterThanOrEqual(System.Guid,System.Guid)",
        // A type is one object, on both sides.
        "M:System.Type.op_Equality(System.Type,System.Type)",
        "M:System.Type.op_Inequality(System.Type,System.Type)",
        // An index is its number until something counts from the end.
        "M:System.Index.op_Implicit(System.Int32)~System.Index",
        // An array on the way into a segment, and a segment into a span. What makes a span of an array or a text is C#'s own
        // conversion since C# 14, which names no operator.
        "M:System.ArraySegment`1.op_Implicit(`0[])~System.ArraySegment{`0}",
        "M:System.Span`1.op_Implicit(System.ArraySegment{`0})~System.Span{`0}",
        "M:System.ReadOnlySpan`1.op_Implicit(System.ArraySegment{`0})~System.ReadOnlySpan{`0}",
        // A JSON value holds what it was made from, and prints it.
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Boolean)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Boolean})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Byte)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Byte})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Decimal)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Decimal})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Double)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Double})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Int16)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Int16})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Int32)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Int32})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Int64)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.Int64})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.SByte)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.SByte})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.UInt16)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.UInt16})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.UInt32)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.UInt32})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.UInt64)~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.Nullable{System.UInt64})~System.Text.Json.Nodes.JsonNode",
        "M:System.Text.Json.Nodes.JsonNode.op_Implicit(System.String)~System.Text.Json.Nodes.JsonNode",
        // What a cast reads back out of one (ReadOfANode). A long, a decimal, a float and a date are not here: JSON holds each as a
        // number or a text the browser has already read as its own.
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Boolean",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.Boolean}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Byte",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.Byte}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Char",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.Char}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Double",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.Double}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Int16",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.Int16}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Int32",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.Int32}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.SByte",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.SByte}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.UInt16",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.UInt16}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.UInt32",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.Nullable{System.UInt32}",
        "M:System.Text.Json.Nodes.JsonNode.op_Explicit(System.Text.Json.Nodes.JsonNode)~System.String",
        // C# writes this == itself, so the bound tree names no method. A handler is one function here, however often it is taken
        // (boundDelegate).
        "M:System.Delegate.op_Equality(System.Delegate,System.Delegate)",
        "M:System.Delegate.op_Inequality(System.Delegate,System.Delegate)",
        // A token is its source's.
        "M:System.Threading.CancellationToken.op_Equality(System.Threading.CancellationToken,System.Threading.CancellationToken)",
        "M:System.Threading.CancellationToken.op_Inequality(System.Threading.CancellationToken,System.Threading.CancellationToken)",
    ]);

    /// <summary>
    /// Reports EQ2004 at <paramref name="at"/> where the operator or the conversion is a compiled type's that nothing translates, and
    /// says whether it did. A type of source and one of the vocabulary answer for theirs in <see cref="UserDefinedOperators"/>. A
    /// comparison with a null asks whether there is a value at all, which JavaScript's own answers for every type; and the equality
    /// the compiler writes for a package's record is the record's value, which <c>$eq.equals</c> compares.
    /// </summary>
    internal static bool ReportIfUntranslated(IMethodSymbol method, SyntaxNode at, ConversionContext context) =>
        context.SemanticHelper.GetOperation(at) is IBinaryOperation compared
            ? ReportIfUntranslated(method, at, compared.LeftOperand, compared.RightOperand, context)
            : ReportIfUntranslated(method, at, null, null, context);

    /// <summary>The same, of an operator over two operands no node of its own holds: two items of the tuples it compares.</summary>
    internal static bool ReportIfUntranslated(IMethodSymbol method, SyntaxNode at, IOperation? left, IOperation? right, ConversionContext context)
    {
        if (method.ContainingType is not { } declaring || UserDefinedOperators.IsInSource(method) || declaring.HasARuntimeTwin()
            || Signatures.Contains(method.OriginalDefinition.GetDocumentationCommentId() ?? "")
            || IsEquality(method) && (IsTheCompilers(method) || AsksForANull(method, 0, left) || AsksForANull(method, 1, right)))
            return false;
        // A number's through INumber<T> is whichever type's the type argument is, and JavaScript's own is no type's: it wraps no
        // int, divides two into a fraction and joins two decimals as texts.
        if (ClosedStatics.RefusedThrough(method, at, context)) return true;
        context.Report(at, ConversionSeverity.Error, "EQ2004", $"'{method.ToDisplayString()}' has no JavaScript translation: "
            + (declaring.IsPackages()
                ? $"{declaring.PackageReason()}. {declaring.PackageRemedy()}"
                : $"JavaScript's own would answer for it, and says something else. {Remedy(declaring)}"));
        return true;
    }

    /// <summary><c>(int)node</c>, a value read out of a <c>JsonNode</c>, or null for any other conversion. The browser holds the JSON
    /// itself, so the read asks what kind of value it is and whether the type holds it, and throws what .NET throws.</summary>
    internal static JsExpr? ReadOfANode(IMethodSymbol method, JsExpr node, ConversionContext context)
    {
        if (method.Name != "op_Explicit" || !method.ContainingType.IsNamed("System.Text.Json.Nodes.JsonNode")) return null;
        context.UsedHelpers.Add(Eq.Import);
        var name = JsExpr.Literal($"'{method.ReturnType.UnwrapNullable()!.Name}'");
        return method.ReturnType.IsNullableValue() || method.ReturnType.SpecialType == SpecialType.System_String
            ? JsExpr.Call(JsExpr.Identifier(Eq.ReadNode), node, name, JsExpr.Literal("true"))
            : JsExpr.Call(JsExpr.Identifier(Eq.ReadNode), node, name);
    }

    /// <summary>Refuses a step, or a compound assignment, that C# makes of a conversion, an operator and a conversion back, where the
    /// build has no form of the three in one, and says the assignment that has.</summary>
    internal static JsExpr ThroughConversions(SyntaxNode node, ExpressionSyntax target, string op, ExpressionSyntax? operand, ConversionContext context)
    {
        // The operand is one value of the assignment written out, whatever it is made of.
        var right = operand switch
        {
            null => "1",
            LiteralExpressionSyntax or IdentifierNameSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax
                or ElementAccessExpressionSyntax or ParenthesizedExpressionSyntax or InterpolatedStringExpressionSyntax => operand.ToString(),
            _ => $"({operand})",
        };
        var computed = $"{target} {op} {right}";
        if (CastBack(node, target, computed, context) is { } type) computed = $"({type})({computed})";
        var twice = target.DescendantNodesAndSelf().Any(part => part is InvocationExpressionSyntax or AssignmentExpressionSyntax
            or PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax or BaseObjectCreationExpressionSyntax);
        context.Report(node, ConversionSeverity.Error, "EQ1004", $"'{node}' converts the value, computes with it and converts the answer back, "
            + $"which has no JavaScript form in one. Write it out: '{target} = {computed}'"
            + (twice ? $", with what '{target}' calls kept in a variable first, or it runs twice." : "."));
        return JsExpr.Callish("undefined");
    }

    /// <summary>The type an assignment written out casts what it computes to, or null where C# converts it by itself. A step goes back
    /// through the conversion however it is declared, and an assignment through an implicit one alone.</summary>
    private static string? CastBack(SyntaxNode node, ExpressionSyntax target, string computed, ConversionContext context)
    {
        if (context.SemanticModel is not { } model || !context.SemanticHelper.Knows(node) || context.SemanticHelper.GetType(target) is not { } type) return null;
        var answered = model.GetSpeculativeTypeInfo(node.SpanStart, SyntaxFactory.ParseExpression(computed), SpeculativeBindingOption.BindAsExpression).Type;
        return answered is null || model.Compilation.ClassifyConversion(answered, type).IsImplicit ? null : type.ToMinimalDisplayString(model, node.SpanStart);
    }

    private static bool IsEquality(IMethodSymbol method) => method.Name is "op_Equality" or "op_Inequality";

    private static bool IsTheCompilers(IMethodSymbol method) =>
        method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "CompilerGeneratedAttribute");

    /// <summary>Whether the operand is a null that stands for no value of the type at all. One an operator takes for a value of
    /// another type is the operator's to answer: a <c>StringValues</c> of nothing equals a null text.</summary>
    private static bool AsksForANull(IMethodSymbol method, int index, IOperation? operand) =>
        IsNull(operand) && method.Parameters[index].Type.UnwrapNullable() is { } taken
        && (taken is ITypeParameterSymbol || SymbolEqualityComparer.Default.Equals(taken, method.ContainingType));

    /// <summary>Whether the value is a null C# reads as one while it compiles: the literal, a <c>default</c> of a type that may be
    /// null, and either under a cast.</summary>
    internal static bool IsNull(IOperation? value)
    {
        while (value is IConversionOperation { OperatorMethod: null } converted) value = converted.Operand;
        return value?.ConstantValue is { HasValue: true, Value: null }
            || value is IDefaultValueOperation { Type: { } type } && (type.IsReferenceType || type.IsNullableValue());
    }

    /// <summary>What to write instead, by the type that declares the operator.</summary>
    private static string Remedy(INamedTypeSymbol declaring)
    {
        const string onTheServer = "or compute it in a [ServerAction] and hand the browser the answer.";
        if (declaring.MetadataName is "Memory`1" or "ReadOnlyMemory`1") return $"Hold the array, or an ArraySegment of it, {onTheServer}";
        return declaring.ToDisplayString() switch
        {
            "System.Half" => $"Hold the value as a float, which holds every Half, {onTheServer}",
            "System.Int128" or "System.UInt128" or "System.Numerics.BigInteger" => $"Hold the value as a long or a decimal, {onTheServer}",
            "System.Text.Rune" => $"Hold the character as a string, {onTheServer}",
            "System.Uri" => $"Hold the address as a string and compare two of those, {onTheServer}",
            "System.Text.Json.Nodes.JsonNode" => $"Hold the JSON as a record of the app's own, whose members have their types, {onTheServer}",
            _ => $"Hold what the page computes with in a record or a struct of the app's own, whose operators the build writes, {onTheServer}",
        };
    }
}
