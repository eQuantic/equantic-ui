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

    /// <summary>The function an async iterator's body hands each item to, named as <see cref="Buffer"/> is.</summary>
    private const string Giver = "$give$";

    /// <summary>What <c>this</c> was when an async iterator of a value was called, which each run of its body copies.</summary>
    private const string Self = "$self$";

    /// <summary>The block as the function's body, an iterator's included.</summary>
    /// <param name="block">The block, as the function holds it.</param>
    /// <param name="converter">The converter.</param>
    /// <param name="copied">The type of <c>this</c> where each run of an async iterator starts from a copy of it
    /// (<see cref="Strategies.ValueCopies.StartsOnACopy"/>), or null where it is the function's own.</param>
    public static JsStatement Of(BlockSyntax block, CSharpToJsConverter converter, ITypeSymbol? copied = null)
    {
        if (!block.IsIteratorBody()) return converter.ConvertBlockIr(block);
        if (block.Parent.IsAsyncIterator()) return Produced(block, converter, copied);
        ReportIfEndless(block, converter);

        // An iterator's yields lower to pushes onto a buffer the body fills and returns, so the
        // buffer is named while the body converts.
        var converted = converter.WithIterator(new IteratorTarget(Buffer, IsAsync: false), () => converter.ConvertBlockIr(block));
        // The buffer's two lines are the declaration's, as an out parameter's wrapper is: the body's
        // statements carry their own origins, and without one here those two inherited none.
        return JsStatement.Block([
            JsStatement.Const(Buffer, JsExpr.Array([])),
            .. converted is JsBlock filled ? filled.Statements : [converted],
            JsStatement.Return(JsExpr.Identifier(Buffer)),
        ]) with { Origin = block.Parent ?? block };
    }

    /// <summary>
    /// An async iterator's body, which C# runs again for each loop that walks what the function answers, up to each item as the loop
    /// asks for it: the runtime is handed the body as an async function (<see cref="Eq.LinqProduced"/>), an arrow, so that <c>this</c> and
    /// <c>base</c> are the function's. What it writes to a parameter is its own run's, so it takes a parameter it writes as the
    /// call was handed it (#2889).
    /// </summary>
    private static JsStatement Produced(BlockSyntax block, CSharpToJsConverter converter, ITypeSymbol? copied)
    {
        var function = block.Parent!;
        // The body stands one level into the function, and its block converts at the depth it is laid out at.
        var depth = converter.Depth + 1;
        var body = converter.InBlock(() => converter.WithIterator(new IteratorTarget(Giver, IsAsync: true), () => converter.ConvertBlockIr(block)))
            with { Origin = function };
        var written = Written(function, block, converter);
        var parameters = string.Join(", ", [Giver, .. written.Select(parameter => parameter.Name.ToJsIdentifier())]);
        var produced = JsStatement.Return(JsExpr.Call(JsExpr.Identifier(Eq.LinqProduced),
        [
            copied is null
                ? JsExpr.ArrowBlock(parameters, body, converter.Layout, depth, isAsync: true)
                : JsExpr.Arrow(parameters, JsExpr.Call(JsExpr.Member(
                    JsExpr.FunctionBlock(converter.TypeAnnotations ? "this: any" : "", body, converter.Layout, depth, isAsync: true), "call"), Strategies.ValueCopies.Copy(copied, JsExpr.Identifier(Self)))),
            .. written.Count == 0 ? Array.Empty<JsExpr>()
                : [JsExpr.Arrow("", JsExpr.Array([.. written.Select(parameter => Handed(parameter, converter))]))],
        ]));
        return JsStatement.Block(copied is null ? [produced] : [JsStatement.Const(Self, Strategies.ValueCopies.CopyOfThis(copied)), produced])
            with { Origin = function };
    }

    /// <summary>The parameters of <paramref name="function"/> its body may write, the receiver an extension block declares for it among
    /// them: one it assigns, and a value of the app's, which a method it calls may change. Each run is handed the value itself, which the
    /// body gives a copy before it writes it (<see cref="Strategies.ValueCopies"/>), and a copy of what may be a value held as a
    /// <c>T</c>, which the body writes where it is.</summary>
    private static List<IParameterSymbol> Written(SyntaxNode function, BlockSyntax block, CSharpToJsConverter converter)
    {
        if (converter.SemanticHelper.GetDeclaredSymbol(function) is not IMethodSymbol method
            || converter.SemanticHelper.FlowOf((SyntaxNode)block) is not { Succeeded: true } flow)
            return [];
        IEnumerable<IParameterSymbol> parameters = method.ExtensionBlockReceiver() is { } receiver ? [receiver, .. method.Parameters] : method.Parameters;
        return [.. parameters.Where(parameter => flow.WrittenInside.Contains(parameter, SymbolEqualityComparer.Default)
            || (Strategies.ValueCopies.IsMutableValue(parameter.Type) || MayBeAValue(parameter)) && flow.ReadInside.Contains(parameter, SymbolEqualityComparer.Default))];
    }

    /// <summary>Whether <paramref name="parameter"/> is a <c>T</c> that may hold a struct whose interface the body can call, which is all
    /// it can write one by.</summary>
    private static bool MayBeAValue(IParameterSymbol parameter) =>
        (parameter.Type.UnwrapNullable() ?? parameter.Type) is ITypeParameterSymbol { IsReferenceType: false, ConstraintTypes.IsEmpty: false };

    /// <summary>What each run is handed for <paramref name="parameter"/>.</summary>
    private static JsExpr Handed(IParameterSymbol parameter, CSharpToJsConverter converter) => MayBeAValue(parameter)
        ? Strategies.ValueCopies.CopyOfOpen(parameter.Name.ToJsIdentifier(), converter.TypeAnnotations)
        : JsExpr.Identifier(parameter.Name.ToJsIdentifier());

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
