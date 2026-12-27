using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Strategy for array creation.
/// Handles:
/// - new[] { 1, 2, 3 }      → [1, 2, 3]   (implicit)
/// - new int[] { 1, 2, 3 }  → [1, 2, 3]   (explicit, with initializer)
/// - new T[5]               → new Array(5).fill(default(T))  (sized, default-initialized), or one
///   zero struct per element (see <see cref="Sized"/>)
/// A rectangular array's, of more than one dimension, is <see cref="Types.RectangularArrayStrategy"/>'s.
/// </summary>
public class ArrayCreationStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax;
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var initializer = node switch
        {
            ImplicitArrayCreationExpressionSyntax implicitArray => implicitArray.Initializer,
            ArrayCreationExpressionSyntax array => array.Initializer,
            _ => null
        };

        // Initialized array → JS array literal.
        if (initializer != null)
        {
            var elements = initializer.Expressions.Select(e => context.Converter.ConvertExpression(e));
            var literal = $"[{string.Join(", ", elements)}]";
            return EnumUnion(context.SemanticHelper.GetType(node), context) is { } union ? $"({literal} as {union}[])" : literal;
        }

        // Sized array without initializer: new T[n] → new Array(n).fill(<default for T>).
        if (node is ArrayCreationExpressionSyntax sized
            && sized.Type.RankSpecifiers.Count > 0
            && sized.Type.RankSpecifiers[0].Sizes.Count > 0
            && sized.Type.RankSpecifiers[0].Sizes[0] is { } sizeExpr
            && sizeExpr is not OmittedArraySizeExpressionSyntax)
        {
            // A size C# takes as a long or a native integer is a BigInt here, and neither `new Array` nor
            // `Array.from` reads one as a length: the first made an array of the one BigInt, the second threw.
            var size = context.Converter.ConvertExpression(sizeExpr);
            return Sized((context.SemanticHelper.GetType(sized) as IArrayTypeSymbol)?.ElementType, sized.Type, context.SemanticHelper.GetType(sizeExpr).IsLong() ? $"Number({size})" : size, context);
        }

        return "[]";
    }

    /// <summary>
    /// A sized array, each element its type's default as the semantic model gives it (#380): the
    /// default a field of that type starts with, a long's <c>0n</c>, a decimal's zero, a char's
    /// <c>'\0'</c>, an enum's zero member, a struct's zero instance. The element type's SPELLING
    /// decided before, so a long and a decimal started as a plain 0, a char, an enum and a struct as
    /// null, and a type not written as its keyword (<c>Int64</c>) as null too. A struct's zero is an
    /// object, and <c>fill</c> puts ONE object in every slot, so a write through one element showed
    /// through all of them: each slot builds its own, and so does a tuple's, which is an array here.
    /// Every other default is a value nothing mutates, and one fills them all. The memory a <c>stackalloc</c> takes is
    /// filled as an array is.
    /// </summary>
    internal static string Sized(ITypeSymbol? element, ArrayTypeSyntax type, string size, ConversionContext context)
    {
        // One of no slots starts none, so it asks no zero, which a static's code of a generic type is not told (#2961).
        if (TypeParameterZeros.Makes(element) && context.SemanticHelper.TryGetConstantValue(type.RankSpecifiers[0].Sizes[0], out var length) && length is 0)
            return "[]";
        var fill = element is not null ? Strategies.DefaultValue.Of(element, context) : Unbound(type, context);
        // A struct's zero and a tuple's (an array on this side) are objects: each slot builds its own,
        // whether the twin's constructor builds it or its `$zero(…)` does (#413). Asked of the type
        // where the model can say it: the zero's TEXT was read, and a generic struct's, which takes
        // its type arguments' zeros (`Pair.$zero(0)`), filled every slot with one instance. A type
        // parameter's may be a struct's, which only the code that hands it knows (#2961).
        var builds = element is not null
            ? Strategies.DefaultValue.Constructs(element) || TypeParameterZeros.Makes(element) || fill.StartsWith('[')
            : fill.StartsWith("new ", StringComparison.Ordinal) || fill.StartsWith('[') || fill.Contains(".$zero(", StringComparison.Ordinal);
        return builds
            ? $"Array.from({{ length: {size} }}, () => {fill})"
            : $"new Array({size}).fill({fill})";
    }

    /// <summary>The fill with no model to ask: an array of arrays (<c>new int[2][]</c>) holds nulls,
    /// and anything else is what the element type's name says.</summary>
    private static string Unbound(ArrayTypeSyntax type, ConversionContext context)
    {
        if (type.RankSpecifiers.Count > 1) return "null";
        var fill = TypeDeclarationExtensions.DefaultFor(type.ElementType);
        if (fill.Contains("$eq.")) context.UsedHelpers.Add(Eq.Import);
        return fill;
    }

    /// <summary>
    /// The union an array of a vocabulary ENUM's values is typed by, as a local holding one is
    /// (<c>LocalDeclarationStrategy</c>): in the runtime such an enum is a union of its members' names,
    /// and an array literal of them is a <c>string[]</c> to TypeScript unless it says which. Iterating
    /// <c>new[] { ScrollAxis.Vertical, ScrollAxis.Horizontal }</c> then handed each element, a
    /// <c>string</c>, to a parameter of the enum's type, which failed to type-check. A [Flags] enum is
    /// a number, and plain JavaScript has no annotation to write.
    /// </summary>
    internal static string? EnumUnion(ITypeSymbol? type, ConversionContext context)
    {
        if (!context.TypeAnnotations) return null;
        if (type is not IArrayTypeSymbol
            {
                ElementType: { TypeKind: TypeKind.Enum } element,
            })
            return null;
        if (element.GetAttributes().Any(a => a.AttributeClass?.Name == "FlagsAttribute")) return null;
        if (CodeGen.TypeScriptEmitter.VocabularyUnionFor(element) is not { } union) return null;
        // The name has to travel with the module, like every other runtime-provided one.
        context.UsedRuntimeTypes.Add(union);
        return union;
    }

    public int Priority => 0;
}
