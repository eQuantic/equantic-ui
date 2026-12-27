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
    /// The array an iterator's body fills, under a name nothing else in the module has. A <c>$</c> in front keeps it from
    /// every name C# writes (#397), and the one behind from the element of a <c>foreach</c> that converts it, which is
    /// held as <c>$</c> and the variable's name: <c>foreach (long seq in ints)</c> hid a buffer named <c>$seq</c>. That
    /// element ends in a <c>$</c> only where the variable's name is one JavaScript reserves, and <c>seq</c> is not. A
    /// function inside another has a buffer of its own, which hides the outer one's for as long as its body lasts.
    /// </summary>
    private const string Buffer = "$seq$";

    /// <summary>The block as the function's body, an iterator's included.</summary>
    public static JsStatement Of(BlockSyntax block, CSharpToJsConverter converter)
    {
        if (!block.IsIteratorBody()) return converter.ConvertBlockIr(block);
        ReportIfEndless(block, converter);

        // An iterator's yields lower to pushes onto a buffer the body fills and returns, so the
        // buffer is named while the body converts.
        var converted = converter.WithIteratorBuffer(Buffer, () => converter.ConvertBlockIr(block));
        // The buffer's two lines are the declaration's, as an out parameter's wrapper is: the body's
        // statements carry their own origins, and without one here those two inherited none.
        return JsStatement.Block([
            JsStatement.Const(Buffer, JsExpr.Array([])),
            .. converted is JsBlock filled ? filled.Statements : [converted],
            JsStatement.Return(JsExpr.Identifier(Buffer)),
        ]) with { Origin = converter.Source(block.Parent ?? block) };
    }

    /// <summary>
    /// An iterator that never ends is ordinary C#, where the caller stops taking. Materialised into an array it is a
    /// hang, and a hung tab says nothing about why. Named here instead.
    /// </summary>
    private static void ReportIfEndless(BlockSyntax body, CSharpToJsConverter converter)
    {
        if (body.FindEndlessYieldLoop(converter.SemanticHelper) is not { } loop) return;
        converter.Report(loop, ConversionSeverity.Error, "EQ2005",
            "This iterator never finishes, and iterators are MATERIALISED into an array — the loop "
            + "would run forever instead of yielding lazily. Give the loop an end (a bound, a "
            + "`yield break`), or take what you need inside it and return a finished sequence.");
    }
}
