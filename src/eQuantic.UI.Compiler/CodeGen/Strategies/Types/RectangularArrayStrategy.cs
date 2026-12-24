using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// A RECTANGULAR array, <c>T[,]</c> and every higher rank (#2651), which the runtime holds as its own class,
/// flat with the length of each dimension beside the elements (<c>utils/rectangular-array.ts</c>):
/// <list type="bullet">
/// <item><c>new int[2, 3]</c> → <c>$eq.collections.rectangular([2, 3], () =&gt; 0)</c></item>
/// <item><c>new[,] { { 1, 2 }, { 3, 4 } }</c>, <c>new int[2, 2] { … }</c> and the bare <c>int[,] g = { … }</c> →
/// <c>$eq.collections.rectangularOf([2, 2], [1, 2, 3, 4])</c></item>
/// <item><c>g.Rank</c>, <c>g.GetLength(0)</c>, <c>g.GetLowerBound(0)</c> and <c>g.GetUpperBound(0)</c> → the class's</item>
/// </list>
/// An element is a <see cref="Place"/>, read and written through the class's <c>item</c> and <c>setItem</c>, and
/// its <c>Length</c>, its <c>foreach</c> and what LINQ reads of it are the class's length and iterator.
/// <para>
/// It was written as an array of arrays by the forms with values, whose <c>Length</c> is the rows' and whose
/// walk hands a row, and by its first size alone where it had none, so the first write to it threw.
/// </para>
/// </summary>
public class RectangularArrayStrategy : IExpressionIrStrategy
{
    private static readonly HashSet<string> Dimensions = ["GetLength", "GetLowerBound", "GetUpperBound"];

    /// <summary>Whether <paramref name="type"/> is a rectangular array.</summary>
    internal static bool IsOne(ITypeSymbol? type) => type is IArrayTypeSymbol { Rank: > 1 };

    public bool CanConvert(SyntaxNode node, ConversionContext context) => node switch
    {
        ArrayCreationExpressionSyntax creation => creation.Type.RankSpecifiers.FirstOrDefault()?.Rank > 1,
        ImplicitArrayCreationExpressionSyntax creation => creation.Commas.Count > 0,
        InitializerExpressionSyntax initializer => initializer.IsKind(SyntaxKind.ArrayInitializerExpression)
            && Declared(initializer) is { } declared && IsRectangular(declared, context),
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax callee } =>
            Dimensions.Contains(callee.Name.Identifier.ValueText) && IsOne(context.SemanticHelper.GetType(callee.Expression)),
        MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Rank" } rank => IsOne(context.SemanticHelper.GetType(rank.Expression)),
        _ => false,
    };

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        switch (node)
        {
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax callee } invocation:
                return JsExpr.Call(JsExpr.Member(context.Converter.ConvertIr(callee.Expression), callee.Name.Identifier.ValueText.ToCamelCase()),
                    [.. invocation.ArgumentList.Arguments.Select(argument => context.Converter.ConvertIr(argument.Expression))]);
            case MemberAccessExpressionSyntax rank:
                return JsExpr.Member(context.Converter.ConvertIr(rank.Expression), "rank");
            case ArrayCreationExpressionSyntax { Initializer: null } sized:
                return Sized(sized, context);
            case ArrayCreationExpressionSyntax { Initializer: { } initializer } creation:
                return Filled(initializer, creation.Type.RankSpecifiers[0].Rank, context.SemanticHelper.GetType(creation), context, creation.Type.RankSpecifiers[0].Sizes);
            case ImplicitArrayCreationExpressionSyntax creation:
                return Filled(creation.Initializer, creation.Commas.Count + 1, context.SemanticHelper.GetType(creation), context);
            case InitializerExpressionSyntax initializer when Declared(initializer) is { } declared:
                return Filled(initializer, RankOf(declared, context), context.SemanticHelper.GetType(declared), context);
            default:
                return JsExpr.Opaque(context.Unhandled(node, "rectangular array"));
        }
    }

    /// <summary>The sizes, evaluated in the order they are written, and what each element starts as: its type's
    /// default, which a function builds for each, so that no two elements share a struct's zero.</summary>
    private static JsExpr Sized(ArrayCreationExpressionSyntax sized, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        var zero = context.SemanticHelper.GetType(sized) is IArrayTypeSymbol array
            ? DefaultValue.Of(array.ElementType, context)
            : sized.Type.RankSpecifiers.Count > 1 ? "null" : TypeDeclarationExtensions.DefaultFor(sized.Type.ElementType);
        return JsExpr.Call(JsExpr.Identifier(Eq.Rectangular),
            JsExpr.Array([.. sized.Type.RankSpecifiers[0].Sizes.Select(size => context.Converter.ConvertIr(size))]),
            Zero(zero));
    }

    /// <summary>A function that answers a default, which holds no C#: an object literal's braces would read as
    /// its body, so a value that starts with one is grouped.</summary>
    internal static JsExpr Zero(string zero) =>
        JsExpr.Arrow("", zero.StartsWith('{') ? JsExpr.Group(JsExpr.Opaque(zero)) : JsExpr.Opaque(zero));

    /// <summary>
    /// The values of a nested initializer in the order they are written, row after row, beside the length of each
    /// dimension: the size written for it, a constant C# checks the initializer against, or how many initializers the
    /// level holds, every row being as long as the first. A level with nothing in it leaves the lengths below it 0,
    /// where <c>new int[0, 3] { }</c> says 3.
    /// </summary>
    private static JsExpr Filled(InitializerExpressionSyntax initializer, int rank, ITypeSymbol? type, ConversionContext context,
        IReadOnlyList<ExpressionSyntax>? sizes = null)
    {
        context.UsedHelpers.Add(Eq.Import);
        var lengths = new List<JsExpr>();
        IReadOnlyList<ExpressionSyntax> level = [initializer];
        for (var dimension = 0; dimension < rank; dimension++)
        {
            lengths.Add(JsExpr.Literal(sizes is not null && context.SemanticHelper.TryGetConstantValue(sizes[dimension], out var size)
                ? Convert.ToInt64(size, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
                : (level.FirstOrDefault() as InitializerExpressionSyntax)?.Expressions.Count.ToString() ?? "0"));
            level = [.. level.OfType<InitializerExpressionSyntax>().SelectMany(row => row.Expressions)];
        }
        var values = JsExpr.Array([.. level.Select(value => context.Converter.ConvertIr(value))]);
        return JsExpr.Call(JsExpr.Identifier(Eq.RectangularOf), JsExpr.Array(lengths),
            Expressions.ArrayCreationStrategy.EnumUnion(type, context) is { } union
                ? JsExpr.Template($"({{0}} as {union}[])", [values])
                : values);
    }

    /// <summary>The type written for the variable, the field or the property a bare array initializer is the value
    /// of, or null for an initializer in another place: a creation's own, or a row of one.</summary>
    private static TypeSyntax? Declared(InitializerExpressionSyntax initializer) => initializer.Parent switch
    {
        EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration } } => declaration.Type,
        EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax property } => property.Type,
        _ => null,
    };

    private static bool IsRectangular(TypeSyntax declared, ConversionContext context) => RankOf(declared, context) > 1;

    private static int RankOf(TypeSyntax declared, ConversionContext context)
    {
        if (context.SemanticHelper.GetType(declared) is IArrayTypeSymbol array) return array.Rank;
        return ((declared as NullableTypeSyntax)?.ElementType ?? declared) is ArrayTypeSyntax written ? written.RankSpecifiers[0].Rank : 1;
    }

    /// <summary>Ahead of the strategies that write an array's own creation and initializer.</summary>
    public int Priority => 15;
}
