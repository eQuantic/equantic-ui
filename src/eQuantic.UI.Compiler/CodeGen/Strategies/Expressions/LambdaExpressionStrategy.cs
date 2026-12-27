using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Strategy for converting lambda expressions.
/// Handles:
/// - () => expr
/// - (a, b) => { stmt; }
/// - x => x + 1
/// </summary>
public class LambdaExpressionStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is LambdaExpressionSyntax;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        if (node is ParenthesizedLambdaExpressionSyntax parenthesized)
        {
            // A parameter the body never reads takes an underscore and keeps its place (UnreadParameters,
            // #1992): the runtime's build refuses an unused name, and an app hands a callback that passes
            // an argument a lambda that does not need it.
            var signature = parenthesized.ParameterList.Parameters;
            var names = UnreadParameters.Of(signature, parenthesized.Body, context.SemanticHelper.GetSymbol,
                context.SemanticHelper.GetDeclaredSymbol);
            // The parameter TYPES come from the semantic model: a lambda handed to a config object
            // has nothing to infer from on the other side, and an untyped parameter is an error in
            // the runtime's own build rather than merely a missing type.
            var parameters = string.Join(", ", signature.Select(p => Typed(names.NameOf(p), p, context)));
            var isAsyncLambda = parenthesized.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AsyncKeyword);
            return parenthesized.Block != null
                ? Block(parameters, parenthesized.Block, isAsyncLambda, context)
                : ExpressionBody(parameters, parenthesized.ExpressionBody!, isAsyncLambda, context);
        }
        
        if (node is SimpleLambdaExpressionSyntax simple)
        {
            var names = UnreadParameters.Of([simple.Parameter], simple.Body, context.SemanticHelper.GetSymbol,
                context.SemanticHelper.GetDeclaredSymbol);
            var param = Typed(names.NameOf(simple.Parameter), simple.Parameter, context);
            var isAsyncLambda = simple.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AsyncKeyword);
            return simple.Block != null
                ? Block(param, simple.Block, isAsyncLambda, context)
                : ExpressionBody(param, simple.ExpressionBody!, isAsyncLambda, context);
        }

        // A lambda's syntax is one of the two above; there is no third to write.
        throw new System.Diagnostics.UnreachableException($"A lambda of kind {node.GetType().Name}.");
    }

    /// <summary>
    /// A lambda's block as the statement IR, laid out where the lambda stands: each statement keeps
    /// the C# it came from, so wherever a writer places the arrow, its lines map to their own
    /// (#384). As text, the block was laid out before any writer saw it, and its marks went with it.
    /// </summary>
    internal static JsExpr Block(string parameters, BlockSyntax block, bool isAsync, ConversionContext context) =>
        JsExpr.ArrowBlock(parameters, context.Converter.ConvertBlockIr(block), context.Layout, context.Depth, isAsync);

    /// <summary>
    /// A concise lambda body, given a BLOCK when it declares variables.
    /// <para>
    /// `x => Maybe(x) is { } y ? y : ""` converts to an assignment of `y` inside the condition, and
    /// a concise body has nowhere to declare it — so the name was assigned and never declared,
    /// which in a module (strict mode) is a ReferenceError the first time the lambda runs. An
    /// `out var` there (`t => int.TryParse(t, out var n) ? n : -1`) was declared by the enclosing
    /// METHOD instead, one slot for every call. The block is added only when there is something
    /// to declare, so every other lambda stays an expression — the writer parenthesizes an object
    /// literal there.
    /// </para>
    /// <para>
    /// A temporary the body binds (#539) is the other thing to declare, and it is known only once
    /// the body is converted, so the body is converted in a scope of its own and given its block
    /// then: the lambda's every call has its own slot, where the statement around the lambda would
    /// have shared one between calls that run at once.
    /// </para>
    /// </summary>
    private static JsExpr ExpressionBody(string parameters, ExpressionSyntax expression, bool isAsync,
        ConversionContext context)
    {
        // Asked before the expression is converted: converted, it is cached at the depth it was
        // converted at, and the block's return sits one level deeper than the arrow.
        if (ExpressionVariableScanner.Names(expression).Count > 0)
            return JsExpr.ArrowBlock(parameters, context.Converter.ConvertExpressionBodyIr(expression, returns: true),
                context.Layout, context.Depth, isAsync);

        var (body, bound) = context.Temporaries.In(() => context.Converter.ConvertIr(expression));
        return bound.Count == 0
            ? JsExpr.Arrow(parameters, body, isAsync)
            : JsExpr.ArrowBlock(parameters, context.Converter.ExpressionBodyBlock(expression, body, bound, returns: true),
                context.Layout, context.Depth, isAsync);
    }

    /// <summary>A parameter with its TS type, resolved through the model. Falls back to the bare
    /// name when nothing can be said — an untyped parameter beats a wrong one.</summary>
    internal static string Typed(string name, ParameterSyntax parameter, ConversionContext context)
    {
        // A lambda parameter is DECLARED by the lambda, so it answers to GetDeclaredSymbol —
        // GetSymbolInfo is for references, and asking it here came back empty every time.
        var declared = parameter.Type is { } syntax
            ? context.SemanticHelper.GetSymbol(syntax) as ITypeSymbol
            : context.SemanticHelper.GetDeclaredSymbol(parameter) is IParameterSymbol symbol
                ? symbol.Type
                : null;
        return VariableReference.Is(parameter) ? Reference(name, declared, context) : Typed(name, declared, context);
    }

    /// <summary>The same, of a parameter known by its symbol: a method group's, whose arrow is the delegate's
    /// parameters.</summary>
    internal static string Typed(string name, IParameterSymbol parameter, ConversionContext context) =>
        VariableReference.Is(parameter) ? Reference(name, parameter.Type, context) : Typed(name, parameter.Type, context);

    /// <summary>A parameter that is a reference to a variable of <paramref name="declared"/> type, and to one of any where
    /// nothing can be said of it.</summary>
    private static string Reference(string name, ITypeSymbol? declared, ConversionContext context)
    {
        if (!context.TypeAnnotations) return name;
        var typed = Typed(name, declared, context);
        return $"{name}: {VariableReference.TypeOf(typed == name ? "any" : typed[(name.Length + 2)..])}";
    }

    /// <summary>A parameter of <paramref name="declared"/> type with its TS type, and the bare name where
    /// nothing can be said.</summary>
    private static string Typed(string name, ITypeSymbol? declared, ConversionContext context)
    {
        if (declared is null || !context.TypeAnnotations) return name;
        // From the SPECIAL type, not the name: a `float` parameter's symbol is named "Single", and
        // the name-keyed mapper answers "Single" — a type nothing declares. A long is a bigint on this
        // side and a decimal the runtime's Decimal, as a member of either is annotated: a `number`
        // over them contradicted the array the lambda is handed, and a type-checked module failed on
        // the first one (#758).
        var special = declared.SpecialType switch
        {
            SpecialType.System_String or SpecialType.System_Char => "string",
            SpecialType.System_Boolean => "boolean",
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr => "bigint",
            SpecialType.System_Decimal => Decimal(context),
            SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Double
                or SpecialType.System_Single or SpecialType.System_Int16 or SpecialType.System_UInt16
                or SpecialType.System_Byte or SpecialType.System_SByte => "number",
            _ => null,
        };
        if (special is not null) return $"{name}: {special}";
        var ts = declared.TypeKind switch
        {
            // A non-flags enum is held as its member's key, a flags one as its value: a number, a 64-bit
            // one's a BigInt (#551). Every enum was annotated a string, a flags one's value included.
            TypeKind.Enum => declared is INamedTypeSymbol { } enumType && enumType.IsFlagsEnum()
                ? Types.EnumShape.FlagsTsType(enumType)
                : "string",
            TypeKind.Interface or TypeKind.TypeParameter => "any",
            _ => TypeScriptEmitter.CSharpTypeToTypeScript(declared.Name),
        };
        // A class the runtime provides is named by its twin and imported, as a local of one is: handed to a transpiled
        // component's constructor, whose parameters are `any`, a lambda has nothing else to infer from (#815).
        if (ts == declared.Name && declared is INamedTypeSymbol { TypeKind: TypeKind.Class, IsGenericType: false } provided
            && provided.IsRuntimeProvided())
        {
            var twin = provided.IntroduceTwin(context);
            return $"{name}: {(declared.NullableAnnotation == NullableAnnotation.Annotated ? TypeScriptEmitter.OrNull(twin) : twin)}";
        }
        // `any` is worse than nothing: an unannotated parameter INFERS from what it is passed, and
        // only says nothing where there was nothing to say. Nor is a C# name the mapper handed back
        // as it came, which names nothing in TypeScript.
        return ts == "any" || ts == declared.Name ? name : $"{name}: {ts}";
    }

    /// <summary>The runtime's Decimal, which an annotation names and the module imports: the name is
    /// the translation's, in no syntax the import scan reads.</summary>
    private static string Decimal(ConversionContext context)
    {
        context.UsedRuntimeTypes.Add(TypeScriptEmitter.Decimal);
        return TypeScriptEmitter.Decimal;
    }

    public int Priority => 10;
}
