using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The block a function runs, whatever declares the function: a method, an accessor, an operator or a local function.
/// One that yields fills a buffer and returns it, and the BLOCK says whether it does. Each caller said it before, and
/// the ones that never asked, an operator and a local function, wrote <c>yield</c> outside a generator, which no
/// module that holds it loads with (#432, #2884).
/// </summary>
internal static class FunctionBody
{
    /// <summary>
    /// The array an iterator's body fills. A function inside another has a buffer of its own, which hides the outer
    /// one's name for as long as its body lasts. Where the function names a variable the same way, its own or one it
    /// captures, the buffer takes a <c>$</c>, which no C# name holds.
    /// </summary>
    private static string BufferOf(SyntaxNode function) =>
        function.DescendantTokens().Any(token => token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == "_seq")
            ? "_seq$"
            : "_seq";

    /// <summary>The block as the function's body, an iterator's included.</summary>
    public static JsStatement Of(BlockSyntax block, CSharpToJsConverter converter)
    {
        if (!block.IsIteratorBody()) return converter.ConvertBlockIr(block);
        ReportIfEndless(block, converter);

        // An iterator's yields lower to pushes onto a buffer the body fills and returns, so the
        // buffer is named while the body converts.
        var function = block.Parent ?? block;
        var buffer = BufferOf(function);
        var converted = converter.WithIteratorBuffer(buffer, () => converter.ConvertBlockIr(block));
        // The buffer's two lines are the declaration's, as an out parameter's wrapper is: the body's
        // statements carry their own origins, and without one here those two inherited none.
        return JsStatement.Block([
            JsStatement.Const(buffer, JsExpr.Array([])),
            .. converted is JsBlock filled ? filled.Statements : [converted],
            JsStatement.Return(JsExpr.Identifier(buffer)),
        ]) with { Origin = function };
    }

    /// <summary>
    /// An iterator that never ends is ordinary C#, where the caller stops taking. Materialised into an array it is a
    /// hang, and a hung tab says nothing about why. Named here instead.
    /// </summary>
    private static void ReportIfEndless(BlockSyntax body, CSharpToJsConverter converter)
    {
        if (body.FindEndlessYieldLoop() is not { } loop) return;
        converter.Report(loop, ConversionSeverity.Error, "EQ2005",
            "This iterator never finishes, and iterators are MATERIALISED into an array — the loop "
            + "would run forever instead of yielding lazily. Give the loop an end (a bound, a "
            + "`yield break`), or take what you need inside it and return a finished sequence.");
    }
}
