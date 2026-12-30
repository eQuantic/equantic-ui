using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The fence for a COMPARER handed to a collection's constructor.
/// <para>
/// What these collections lower to, an array, a plain object, a <c>Set</c> or a runtime map,
/// compares with <c>===</c> and ordinal strings, and takes no comparer. The argument used to be
/// dropped in silence: <c>new Dictionary&lt;string, T&gt;(StringComparer.OrdinalIgnoreCase)</c>
/// found <c>"CSharp"</c> in C# and nothing on the web, and with no initializer the dictionary
/// became the comparer itself. A comparer that asks only for what the lowering already does
/// passes: the type's own default, and ordinal strings. Any other is an error, never a drop, which
/// is the rule <c>with(…)</c> in a collection expression and <c>GroupBy</c>'s key comparer already
/// follow.
/// </para>
/// <para>
/// It runs where every expression passes (<see cref="CSharpToJsConverter.ConvertIr"/>) rather than
/// in the strategies that build collections: three of them do, and a fence copied into each is the
/// shape the host-only fence had when it kept being found missing a door.
/// </para>
/// </summary>
public static class CollectionComparerExtensions
{
    /// <summary>Reports EQ2007 at every comparer argument of <paramref name="creation"/> that has
    /// no JavaScript translation.</summary>
    public static void ReportUntranslatableComparer(this BaseObjectCreationExpressionSyntax creation,
        ConversionContext context)
    {
        if (creation.ArgumentList is not { Arguments.Count: > 0 }) return;
        if (context.SemanticHelper.GetOperation(creation) is not IObjectCreationOperation
            {
                Constructor.ContainingType: { } created,
            } operation) return;
        if (!(created.ContainingNamespace?.ToDisplayString() ?? "")
                .StartsWith("System.Collections", StringComparison.Ordinal)) return;

        foreach (var argument in operation.Arguments)
        {
            if (argument.ArgumentKind == ArgumentKind.DefaultValue) continue;
            if (!(argument.Parameter?.Type).IsCollectionComparer()) continue;
            if (AsksForTheDefault(argument.Value)) continue;

            context.Report(argument.Syntax, ConversionSeverity.Error, "EQ2007",
                $"'{created.Name}' built with a comparer has no JavaScript translation: what it "
                + "lowers to compares with === and ordinal strings, and takes no comparer. "
                + "Normalize the keys yourself (lower-case them on the way in and on every lookup), "
                + "or drop the comparer.");
        }
    }

    /// <summary>
    /// Reports EQ2007 at an equality comparer handed to a LINQ operator that finds its elements or its
    /// keys by it (<c>ToHashSet</c>, <c>Distinct</c>, <c>ToDictionary</c>, <c>ToLookup</c>, <c>GroupBy</c>),
    /// where it has no JavaScript translation, and answers whether it reported. The comparers that ask
    /// for the default pass, as they do for a constructor, and the operator's lowering, which already
    /// finds them as the default does, drops them: each operator once kept a stricter copy of this test
    /// of its own, or none, and refused <c>StringComparer.Ordinal</c> or dropped
    /// <c>StringComparer.OrdinalIgnoreCase</c> (#578).
    /// </summary>
    internal static bool RefusesAsUntranslatable(this IOperation comparer, string what, ConversionContext context)
    {
        if (AsksForTheDefault(comparer)) return false;
        context.Report(comparer.Syntax, ConversionSeverity.Error, "EQ2007",
            $"'{what}' with a comparer has no JavaScript translation: what it builds finds its elements and its keys as "
            + "their type's default comparer does, and takes no other. Normalize them yourself (in the key selector), "
            + "or drop the comparer.");
        return true;
    }

    /// <summary>
    /// The order an <c>IComparer&lt;T&gt;</c> handed to a sort or a search asks for, as the runtime's
    /// <c>SortOrder</c> (<c>utils/list.ts</c>): the element type's default for <c>null</c> and
    /// <c>Comparer&lt;T&gt;.Default</c> (<paramref name="fallback"/>); a <c>StringComparer</c>'s comparison
    /// for one of its six; a <c>Comparer&lt;T&gt;.Create(comparison)</c>'s comparison; and any other value
    /// as the comparer its twin is, whose <c>compare</c> the runtime calls (a null one at run time is the
    /// default, as .NET takes it), written into <paramref name="hole"/>, where the call's template puts
    /// the argument. <c>Value</c> is what fills the hole, the comparer or <c>Create</c>'s comparison, and
    /// null where nothing does: the others are no value this side, and converting one would name a member
    /// nothing emits. Null after reporting EQ2007 for a comparer of the platform no twin carries (a
    /// <c>StringComparer</c> made for a culture, a comparer a library compiled).
    /// </summary>
    internal static (string Order, IOperation? Value)? SortOrderAskedFor(this IOperation comparer, string fallback,
        string hole, ConversionContext context)
    {
        var value = comparer;
        while (value is IConversionOperation conversion) value = conversion.Operand;
        switch (value)
        {
            case ILiteralOperation { ConstantValue: { HasValue: true, Value: null } }:
            case IPropertyReferenceOperation { Property: { Name: "Default", ContainingType: var home } }
                when IsNamed(home, "Comparer`1"):
                return (fallback, null);
            case IPropertyReferenceOperation { Property: { IsStatic: true, Name: var name, ContainingType: var home } }
                when home.ToDisplayString() == "System.StringComparer" && StringComparisonOf(name) is { } comparison:
                context.UsedHelpers.Add(Eq.Import);
                return ($"{Eq.StringOrder}('{comparison}')", null);
            case IInvocationOperation { TargetMethod: { Name: "Create", IsStatic: true, ContainingType: var home } } create
                when IsNamed(home, "Comparer`1") && create.Arguments.Length == 1:
                context.UsedHelpers.Add(Eq.Import);
                return ($"{Eq.ComparerOrder}({{ compare: {hole} }}, {fallback}, "
                    + $"'System.Collections.Generic.ComparisonComparer`1[{ReflectionName.Of((create.Type as INamedTypeSymbol)?.TypeArguments.FirstOrDefault())}]')",
                    create.Arguments[0].Value);
        }
        if (value.Type is { } type && (type.Locations.Any(location => location.IsInSource) || type.TypeKind == TypeKind.Interface))
        {
            context.UsedHelpers.Add(Eq.Import);
            return ($"{Eq.ComparerOrder}({hole}, {fallback}, '{ReflectionName.Of(type)}')", comparer);
        }
        context.Report(comparer.Syntax, ConversionSeverity.Error, "EQ2007",
            $"A sort, a search or an ordering handed '{comparer.Syntax}' has no JavaScript translation: the comparers that cross "
            + "are the element type's default, a StringComparer's six, Comparer<T>.Create, and a comparer the app writes. "
            + "Pass one of those, or a Comparison<T> where the call takes one.");
        return null;
    }

    /// <summary>
    /// The equality an <c>IEqualityComparer&lt;T&gt;</c> handed to an operator that keeps nothing asks for, as the comparer the
    /// runtime calls (<c>utils/list.ts</c>): null for one that asks for the element type's default, which the operator has beside
    /// it; a <c>StringComparer</c>'s comparison for one of its six; the function an <c>EqualityComparer&lt;T&gt;.Create</c> is given;
    /// and any other value as the comparer its twin is, a null one at run time being the default, as .NET takes it. Null after
    /// reporting EQ2007 for a comparer of the platform no twin carries.
    /// </summary>
    internal static JsExpr? EqualityAskedFor(this IOperation comparer, string what, ConversionContext context)
    {
        if (AsksForTheDefault(comparer)) return JsExpr.Literal("null");
        var value = comparer;
        while (value is IConversionOperation conversion) value = conversion.Operand;
        switch (value)
        {
            case IPropertyReferenceOperation { Property: { IsStatic: true, Name: var name, ContainingType: var home } }
                when home.ToDisplayString() == "System.StringComparer" && StringComparisonOf(name) is { } comparison:
                context.UsedHelpers.Add(Eq.Import);
                return JsExpr.Call(JsExpr.Identifier(Eq.StringEquality), JsExpr.Literal(JsStringLiteral.Quote(comparison)));
            case IInvocationOperation { TargetMethod: { Name: "Create", IsStatic: true, ContainingType: var home }, Syntax: InvocationExpressionSyntax syntax } create
                when IsNamed(home, "EqualityComparer`1"):
                context.UsedHelpers.Add(Eq.Import);
                return Strategies.ParameterTemplate.Call(
                    create.Arguments.Any(argument => argument is { Parameter.Ordinal: 1, ArgumentKind: not ArgumentKind.DefaultValue })
                        ? $"{Eq.CreatedEquality}({{0}}, {{1}})"
                        : $"{Eq.CreatedEquality}({{0}})",
                    null, syntax, create.TargetMethod, context);
        }
        if (value.Type is { } type && (type.Locations.Any(location => location.IsInSource) || type.TypeKind == TypeKind.Interface))
            return context.Converter.ConvertIr((ExpressionSyntax)comparer.Syntax);
        context.Report(comparer.Syntax, ConversionSeverity.Error, "EQ2007",
            $"'{what}' handed '{comparer.Syntax}' has no JavaScript translation: the comparers that cross are the element type's "
            + "default, a StringComparer's six and EqualityComparer<T>.Create, each written in the call, and a class of the app's "
            + "that implements IEqualityComparer<T>. Write the test yourself with Any, or hand one of those.");
        return null;
    }

    /// <summary>Whether a comparer the call writes is one whatever the page holds: made there, or the platform's. Any other may be null
    /// when the call runs, which asks for the element type's default.</summary>
    internal static bool IsNeverNull(this IOperation comparer)
    {
        while (comparer is IConversionOperation conversion) comparer = conversion.Operand;
        return comparer is IObjectCreationOperation
            || (comparer is IConditionalOperation { WhenFalse: { } otherwise } choice && choice.WhenTrue.IsNeverNull() && otherwise.IsNeverNull())
            || (comparer is ICoalesceOperation fallback && fallback.WhenNull.IsNeverNull())
            || (comparer is IPropertyReferenceOperation { Property: { IsStatic: true, ContainingType: var home } }
                && home.ToDisplayString() == "System.StringComparer")
            || (comparer is IInvocationOperation { TargetMethod: { Name: "Create", ContainingType: var maker } } && IsNamed(maker, "EqualityComparer`1"));
    }

    /// <summary>The <c>StringComparison</c> member a <c>StringComparer</c> property compares by, as it crosses.</summary>
    private static string? StringComparisonOf(string property) => property switch
    {
        "Ordinal" => "ordinal",
        "OrdinalIgnoreCase" => "ordinalIgnoreCase",
        "CurrentCulture" => "currentCulture",
        "CurrentCultureIgnoreCase" => "currentCultureIgnoreCase",
        "InvariantCulture" => "invariantCulture",
        "InvariantCultureIgnoreCase" => "invariantCultureIgnoreCase",
        _ => null,
    };

    /// <summary>
    /// Whether <paramref name="type"/> is a collection constructor's COMPARER parameter:
    /// <c>IEqualityComparer&lt;T&gt;</c> or <c>IComparer&lt;T&gt;</c> of System.Collections.Generic.
    /// The one answer to "which argument is the comparer", for this fence and for every strategy that
    /// builds a collection and has to skip it: a strategy that asks the question its own way is the
    /// copy that refused <c>StringComparer.Ordinal</c> while this fence passed it (#577).
    /// </summary>
    internal static bool IsCollectionComparer(this ITypeSymbol? type) =>
        type is INamedTypeSymbol named && (IsNamed(named, "IEqualityComparer`1") || IsNamed(named, "IComparer`1"));

    /// <summary>Whether <paramref name="type"/> is an <c>IEqualityComparer&lt;T&gt;</c>: the parameter a
    /// LINQ operator finds its keys or its elements by.</summary>
    internal static bool IsEqualityComparer(this ITypeSymbol? type) =>
        type is INamedTypeSymbol named && IsNamed(named, "IEqualityComparer`1");

    /// <summary>
    /// Whether the comparer asks for nothing the lowering does not already do: <c>null</c> (the
    /// constructor's own default), <c>EqualityComparer&lt;T&gt;.Default</c> or
    /// <c>Comparer&lt;T&gt;.Default</c>, and <c>StringComparer.Ordinal</c>, which is how every twin
    /// compares a string, and the order a sorted one is built in when it is named
    /// (<see cref="OrderingAskedFor"/>).
    /// </summary>
    private static bool AsksForTheDefault(IOperation value) => Asked(value) is not Ask.Other;

    /// <summary>
    /// The order a comparer handed to a sorted collection asks for, as an ordering of
    /// <see cref="Strategies.ValueOrdering"/>: its element type's own for <c>null</c> and
    /// <c>Comparer&lt;T&gt;.Default</c>, and the code-unit order for <c>StringComparer.Ordinal</c>,
    /// where the element type's would be the current culture's. Null for any other comparer, which
    /// <see cref="ReportUntranslatableComparer"/> reports, and for an element type with no order here.
    /// </summary>
    internal static string? OrderingAskedFor(this IOperation comparer, ITypeSymbol element, ConversionContext context) => Asked(comparer) switch
    {
        Ask.Ordinal => "'value'",
        Ask.Default => Strategies.ValueOrdering.OfACollection(element, comparer.Syntax, context),
        _ => null,
    };

    /// <summary>
    /// Whether a comparer handed to a sort or a search asks for the element type's own order: a null
    /// literal or <c>Comparer&lt;T&gt;.Default</c>, by the one reading of a comparer every collection's
    /// fence takes (#577).
    /// </summary>
    internal static bool AsksForTheDefaultOrder(this IOperation comparer) => Asked(comparer) is Ask.Default;

    /// <summary>
    /// Whether .NET makes the comparer: <c>Comparer&lt;T&gt;.Create</c>'s and its <c>Default</c>, and each one <c>StringComparer</c> answers.
    /// None runs a <c>Compare</c> of the app's, whatever class of the app's derives from the type it is declared as (#3278).
    /// </summary>
    internal static bool IsDotNetsOwn(this IOperation comparer)
    {
        ISymbol? answering = comparer switch
        {
            IPropertyReferenceOperation read => read.Property,
            IInvocationOperation call => call.TargetMethod,
            _ => null,
        };
        return answering is { ContainingType: var home } && (IsNamed(home, "Comparer`1") || home.ToDisplayString() == "System.StringComparer");
    }

    private enum Ask { Default, Ordinal, Other }

    private static Ask Asked(IOperation value)
    {
        var handed = value;
        while (handed.Parent is IConversionOperation { IsImplicit: true } around) handed = around;
        while (value is IConversionOperation conversion) value = conversion.Operand;
        return value switch
        {
            ILiteralOperation { ConstantValue: { HasValue: true, Value: null } } => Ask.Default,
            IPropertyReferenceOperation { Property: { Name: "Default", ContainingType: var home } }
                when IsNamed(home, "Comparer`1") || (IsNamed(home, "EqualityComparer`1") && AsksWhatTheElementAsks(home, handed.Type)) => Ask.Default,
            IPropertyReferenceOperation { Property: { Name: "Ordinal", ContainingType: var home } }
                when home.ToDisplayString() == "System.StringComparer" => Ask.Ordinal,
            _ => Ask.Other,
        };
    }

    /// <summary>
    /// Whether the default comparer of a type finds what the default of the type it is handed over finds. An
    /// <c>IEqualityComparer&lt;in T&gt;</c> takes a base's, whose default asks the <c>IEquatable&lt;T&gt;</c> the base answers over itself,
    /// or none, and the element type's own asks another (#3282): <c>EqualityComparer&lt;object&gt;.Default</c> never asks one.
    /// </summary>
    private static bool AsksWhatTheElementAsks(INamedTypeSymbol comparer, ITypeSymbol? handed) =>
        handed is not INamedTypeSymbol { TypeArguments: [var element] }
        || SymbolEqualityComparer.Default.Equals(comparer.TypeArguments[0], element)
        // Nothing says at build which contract a type parameter's own default asks.
        || element is not ITypeParameterSymbol && comparer.TypeArguments[0] is not ITypeParameterSymbol
            && SymbolEqualityComparer.Default.Equals(Typed(comparer.TypeArguments[0]), Typed(element));

    private static IMethodSymbol? Typed(ITypeSymbol type) =>
        type is INamedTypeSymbol named ? Strategies.ElementEquality.SelfMethod(named) : null;

    private static bool IsNamed(INamedTypeSymbol type, string metadataName) =>
        type.OriginalDefinition.MetadataName == metadataName
        && type.OriginalDefinition.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic";
}
