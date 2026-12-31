using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// Strategy for Array static methods.
/// Handles:
/// - Array.Sort, Array.IndexOf, Array.LastIndexOf, Array.Find, Array.FindLast, Array.FindIndex and
///   Array.FindLastIndex through the runtime (utils/list.ts), as .NET answers them (#488, #425)
/// - Array.Reverse(array) -> array.reverse()
/// - Array.Clear and Array.Resize through the runtime, with the element type's default (#2666, #2693)
/// - Array.FindAll(array, predicate) -> array.filter(predicate)
/// - Array.Exists(array, predicate) -> array.some(predicate)
/// - Array.TrueForAll(array, predicate) -> array.every(predicate)
/// </summary>
public class ArrayStaticStrategy : IConversionStrategy
{
    private static readonly HashSet<string> SupportedMethods = new()
    {
        "Sort", "Reverse", "Find", "FindLast", "FindIndex", "FindLastIndex", "FindAll",
        "IndexOf", "LastIndexOf", "Exists", "TrueForAll", "Clear", "Resize"
    };

    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        if (node is not InvocationExpressionSyntax invocation) return false;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess) return false;

        var methodName = memberAccess.Name.Identifier.ValueText;
        if (!SupportedMethods.Contains(methodName)) return false;

        // The receiver must BE System.Array — a user type merely named Array must not route here.
        return context.ReceiverIsType(memberAccess.Expression,
            named => named.SpecialType == SpecialType.System_Array,
            "Array", "System.Array");
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var memberAccess = (MemberAccessExpressionSyntax)invocation.Expression;
        var methodName = memberAccess.Name.Identifier.ValueText;
        var args = invocation.ArgumentList.Arguments;

        if (args.Count == 0) return context.Unhandled(node, "static Array");

        // A rectangular array (#2651): emptied whole, each element its type's default again. .NET itself sorts,
        // reverses and searches no array of more than one dimension (RankException), so the rest is refused here. A value
        // searched for can be one, in an array of them.
        foreach (var argument in args.Where(argument => IsTheArray(argument, context)))
        {
            var array = Held(argument.Expression, context);
            if (context.SemanticHelper.GetType(array) is not IArrayTypeSymbol { Rank: > 1 } || methodName == "Clear" && args.Count == 1) continue;
            context.Report(node, ConversionSeverity.Error, "EQ2004",
                $"'Array.{methodName}' over '{array}', an array of more than one dimension, has no JavaScript translation: "
                + "only 'Array.Clear' of the whole array crosses. Read its elements with 'foreach' or by their indexes.");
            return "undefined";
        }

        // A value typed 'Array' may hold one of any rank, and its type says neither that nor what an element starts as.
        if (methodName == "Clear" && args.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.ValueText == "array", args[0]) is var cleared
            && context.SemanticHelper.GetType(Held(cleared.Expression, context)) is { } held and not IArrayTypeSymbol)
        {
            context.Report(node, ConversionSeverity.Error, "EQ2004",
                $"'Array.Clear' of '{cleared.Expression}', a value of the type '{held.ToDisplayString()}', has no JavaScript translation: "
                + "the type says neither how many dimensions the array has nor what its elements start as. Clear it by a variable "
                + "of the array's own type, or cast it to that type.");
            return "undefined";
        }

        // Bound: the searches, the sorts and the finds as .NET answers them, each argument in its
        // parameter's place (#488, #425).
        if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol method
            && Bound(methodName, invocation, method, context) is { } bound)
        {
            return Ir.JsExprWriter.Write(bound);
        }

        var arrayArg = context.Converter.ConvertExpression(args[0].Expression);

        switch (methodName)
        {
            case "Sort":
                // Array.Sort(array) -> array.sort()
                // Array.Sort(array, comparison) -> array.sort(comparison)
                if (args.Count == 1)
                    return $"{arrayArg}.sort()";
                else if (args.Count >= 2)
                {
                    var comparison = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.sort({comparison})";
                }
                break;

            case "Reverse":
                // Array.Reverse(array) -> array.reverse()
                return $"{arrayArg}.reverse()";

            case "Find":
                // Array.Find(array, predicate) -> array.find(predicate)
                if (args.Count >= 2)
                {
                    var predicate = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.find({predicate})";
                }
                break;

            case "FindIndex":
                // Array.FindIndex(array, predicate) -> array.findIndex(predicate)
                if (args.Count >= 2)
                {
                    var predicate = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.findIndex({predicate})";
                }
                break;

            case "FindAll":
                // Array.FindAll(array, predicate) -> array.filter(predicate)
                if (args.Count >= 2)
                {
                    var predicate = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.filter({predicate})";
                }
                break;

            case "IndexOf":
                // Array.IndexOf(array, value) -> array.indexOf(value)
                if (args.Count >= 2)
                {
                    var value = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.indexOf({value})";
                }
                break;

            case "LastIndexOf":
                // Array.LastIndexOf(array, value) -> array.lastIndexOf(value)
                if (args.Count >= 2)
                {
                    var value = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.lastIndexOf({value})";
                }
                break;

            case "Exists":
                // Array.Exists(array, predicate) -> array.some(predicate)
                if (args.Count >= 2)
                {
                    var predicate = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.some({predicate})";
                }
                break;

            case "TrueForAll":
                // Array.TrueForAll(array, predicate) -> array.every(predicate)
                if (args.Count >= 2)
                {
                    var predicate = context.Converter.ConvertExpression(args[1].Expression);
                    return $"{arrayArg}.every({predicate})";
                }
                break;

        }

        return context.Unhandled(node, "static Array");
    }

    /// <summary>
    /// <c>Sort</c> by .NET's introspective sort and the comparer it is handed; <c>IndexOf</c> and
    /// <c>LastIndexOf</c> by the element type's equality, a NaN, a record and a tuple found as
    /// <c>EqualityComparer&lt;T&gt;.Default</c> finds them, where <c>indexOf</c>'s <c>===</c> found none
    /// of them; <c>Find</c> and <c>FindLast</c> with the element type's default; and every range checked
    /// as .NET checks it (<c>utils/list.ts</c>). Null for the members whose array method answers alike.
    /// </summary>
    private static Ir.JsExpr? Bound(string name, InvocationExpressionSyntax invocation, IMethodSymbol method,
        ConversionContext context)
    {
        // The element type: T of the generic overload, or what the non-generic one compares, `object`.
        var element = method.TypeArguments.Length == 1
            ? method.TypeArguments[0]
            : name is "IndexOf" or "LastIndexOf" ? method.Parameters.ElementAtOrDefault(1)?.Type
            : method.Parameters.FirstOrDefault()?.Type is IArrayTypeSymbol array ? array.ElementType : null;
        var count = method.Parameters.Length;
        switch (name)
        {
            // In place, as .NET reverses an array, its range read and a null array refused (#1076): the range
            // was not read at all, and the whole array reversed.
            case "Reverse":
                context.UsedHelpers.Add(Eq.Import);
                return ParameterTemplate.Call(count == 3 ? $"{Eq.ArrayReverse}({{0}}, {{1}}, {{2}})" : $"{Eq.ArrayReverse}({{0}})",
                    null, invocation, method, context);
            // Every element its type's default again, or a range of them, and the array as long as it was (#2666): it was
            // emptied, whatever the range.
            case "Clear":
            {
                context.UsedHelpers.Add(Eq.Import);
                var cleared = Held(ArgumentOf(invocation, method, 0).Expression, context);
                var zero = ZeroOf(cleared, context);
                return ParameterTemplate.Call(count == 3 ? $"{Eq.ArrayClear}({{0}}, {zero}, {{1}}, {{2}})" : $"{Eq.ArrayClear}({{0}}, {zero})",
                    null, invocation, method, context, argument => context.Converter.ConvertIr(Held(argument.Expression, context)));
            }
            // Another array of the new length, what the variable holds from then on: the one it held is as it was for
            // every other name of it, as .NET leaves it (#2693). The size is read first, and then the array the variable holds.
            case "Resize":
            {
                context.UsedHelpers.Add(Eq.Import);
                var resized = ArgumentOf(invocation, method, 0);
                var size = ArgumentOf(invocation, method, 1);
                var zero = ZeroOf(resized.Expression, context);
                // Where naming the variable twice is naming one variable, it is assigned, as it reads best.
                if (ValueCopies.IsStill(resized.Expression, context) && ValueCopies.IsStill(size.Expression, context)
                    && context.Converter.ConvertIr(resized.Expression.Bare()) is (Ir.JsIdentifier or Ir.JsMember or Ir.JsIndex) and var place)
                    return Ir.JsExpr.Binary(place, "=", Ir.JsExpr.Call(Ir.JsExpr.Identifier(Eq.ArrayResize),
                        context.Converter.ConvertIr(size.Expression), place, Ir.JsExpr.Opaque(zero)));
                // Any other is taken once, where it is written, and read once the size was.
                var held = Ir.JsExprWriter.Write(VariableReference.Variable("{0}"));
                return ParameterTemplate.Call($"({held} = {Eq.ArrayResize}({{1}}, {held}, {zero}))", null, invocation, method, context,
                    argument => ReferenceEquals(argument, resized)
                        ? VariableReference.Handed(argument.Expression, method.Parameters[0], context)
                        : context.Converter.ConvertIr(argument.Expression));
            }
            case "Sort":
            {
                context.UsedHelpers.Add(Eq.Import);
                if (method.Parameters.Any(parameter => parameter.Type.Name == "Array")
                    || method.TypeArguments.Length > 1)
                {
                    return Ir.JsExpr.Opaque(context.Unhandled(invocation, "Array.Sort of keys and items"));
                }
                if (method.Parameters is [_, { Type: INamedTypeSymbol { TypeKind: TypeKind.Delegate } comparison }])
                {
                    return ParameterTemplate.Call($"{Eq.ArraySortBy}({{0}}, {{1}}, '{ReflectionName.Of(comparison)}')",
                        null, invocation, method, context);
                }
                // (array), (array, comparer), (array, index, length), (array, index, length, comparer)
                int? comparer = count is 2 or 4 ? count - 1 : null;
                return SortOrders.Call(count >= 3
                        ? $"{Eq.ArraySort}({{0}}, {{order}}, {{1}}, {{2}})"
                        : $"{Eq.ArraySort}({{0}}, {{order}})",
                    null, invocation, method, comparer, element, context);
            }
            case "IndexOf" or "LastIndexOf":
            {
                context.UsedHelpers.Add(Eq.Import);
                var helper = name == "IndexOf" ? Eq.ArrayIndexOf : Eq.ArrayLastIndexOf;
                var equality = ElementEquality.Of(element, invocation, context);
                var range = string.Concat(Enumerable.Range(2, count - 2).Select(slot => ", {" + slot + "}"));
                var equalityArgument = equality is null && count == 2 ? "" : $", {equality ?? "false"}";
                // The overload over `Array` compares objects, so each element is one, in its box (#3169).
                var searched = method.TypeArguments.Length == 0 ? $"{Eq.LinqSeq}({Eq.LinqEnumerable}({{0}}, true), 'array')" : "{0}";
                return ParameterTemplate.Call($"{helper}({searched}, {{1}}{equalityArgument}{range})", null, invocation, method, context);
            }
            case "Find" or "FindLast":
            {
                context.UsedHelpers.Add(Eq.Import);
                var fallback = DefaultValue.Of(method.ReturnType, context);
                return ParameterTemplate.Call($"{(name == "Find" ? Eq.ArrayFind : Eq.ArrayFindLast)}({{0}}, {{1}}, {fallback})",
                    null, invocation, method, context);
            }
            case "FindIndex" or "FindLastIndex":
            {
                context.UsedHelpers.Add(Eq.Import);
                var helper = name == "FindIndex" ? Eq.ArrayFindIndex : Eq.ArrayFindLastIndex;
                // (array, match), (array, startIndex, match), (array, startIndex, count, match).
                return ParameterTemplate.Call(count switch
                {
                    2 => $"{helper}({{0}}, {{1}})",
                    3 => $"{helper}({{0}}, {{2}}, {{1}})",
                    _ => $"{helper}({{0}}, {{3}}, {{1}}, {{2}})",
                }, null, invocation, method, context);
            }
        }
        return null;
    }

    /// <summary>A function that answers what an element of <paramref name="array"/> starts as, each one its own.</summary>
    private static string ZeroOf(ExpressionSyntax array, ConversionContext context) => Ir.JsExprWriter.Write(
        Types.RectangularArrayStrategy.Zero(DefaultValue.OfElement(context.SemanticHelper.GetType(array), context)));

    /// <summary>The argument written for the parameter at <paramref name="ordinal"/>, wherever it is written.</summary>
    private static ArgumentSyntax ArgumentOf(InvocationExpressionSyntax invocation, IMethodSymbol method, int ordinal) =>
        invocation.ArgumentList.Arguments[ParameterTemplate.WrittenFor(invocation.ArgumentList.Arguments, method)[ordinal]];

    /// <summary>Whether <paramref name="argument"/> hands the array the call works on, and not a value it is asked about.</summary>
    private static bool IsTheArray(ArgumentSyntax argument, ConversionContext context) =>
        context.SemanticHelper.GetOperation(argument) is not IArgumentOperation { Parameter.OriginalDefinition.Type: var type }
        || type is IArrayTypeSymbol or { SpecialType: SpecialType.System_Array };

    public int Priority => 20; // Higher than StringStaticStrategy to handle static array methods

    /// <summary>The value an argument hands, under the casts to <c>Array</c> a call may spell: the first one whose type
    /// is an array's own, or the last one there is.</summary>
    private static ExpressionSyntax Held(ExpressionSyntax argument, ConversionContext context) => argument switch
    {
        ParenthesizedExpressionSyntax parenthesized => Held(parenthesized.Expression, context),
        CastExpressionSyntax cast when context.SemanticHelper.GetType(cast) is not IArrayTypeSymbol => Held(cast.Expression, context),
        _ => argument,
    };
}
