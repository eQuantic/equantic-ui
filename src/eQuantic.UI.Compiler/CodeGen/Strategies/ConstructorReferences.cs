using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// What a constructor is handed by <c>ref</c> or <c>out</c>, in a <c>new</c>, a <c>: this(…)</c> or a <c>: base(…)</c>. A
/// method hands back what it assigned beside its value (<see cref="OutParameters"/>), and a JavaScript constructor answers
/// the object it builds and nothing else. So a mutable value goes by <c>ref</c>, since the constructor writes it in place,
/// and what the constructor would have to assign is refused: the variable kept what it held, and nothing said so.
/// </summary>
internal static class ConstructorReferences
{
    /// <summary>What the parameter <paramref name="argument"/> binds takes, the variable given a copy of its own where it is
    /// evaluated (<see cref="ValueCopies.HandedOver"/>).</summary>
    /// <param name="argument">The argument, as C# bound it.</param>
    /// <param name="convert">Its conversion.</param>
    /// <param name="context">The conversion it is part of.</param>
    public static JsExpr Handed(IArgumentOperation argument, Func<JsExpr> convert, ConversionContext context) =>
        ValueCopies.HandedOver(argument, Taken(argument, convert, context), context);

    /// <summary>As <see cref="Handed(IArgumentOperation, Func{JsExpr}, ConversionContext)"/>, for an argument read from its syntax.</summary>
    public static JsExpr Handed(ArgumentSyntax argument, ConversionContext context) =>
        context.SemanticHelper.GetOperation(argument) is IArgumentOperation { Parameter.RefKind: not RefKind.None } handed
            ? Handed(handed, () => BoundArguments.Convert(argument, context), context)
            : BoundArguments.Convert(argument, context);

    /// <summary>What the parameter takes where its copies are taken around the construction
    /// (<see cref="ValueCopies.Constructed"/>). A discarded out starts as the method's own does.</summary>
    public static JsExpr Taken(IArgumentOperation argument, Func<JsExpr> convert, ConversionContext context)
    {
        if (argument.Parameter is not { } parameter) return convert();
        if (parameter.RefKind == RefKind.Out && argument.Syntax is ArgumentSyntax written && OutArgument.IsDiscard(written, context))
            return ValueCopies.Unassigned(parameter.Type, context) ?? JsExpr.Identifier("undefined");
        if (!IsLost(parameter, context)) return convert();
        context.Report(argument.Syntax, ConversionSeverity.Error, "EQ2004",
            $"'{parameter.ContainingSymbol.ContainingType.Name}' assigns its constructor's '{parameter.Name}', and a JavaScript "
            + "constructor answers only the object it builds, so the variable would never receive it. Answer the value from a "
            + "static method that builds the object, or keep it in a member of the object.");
        return JsExpr.Identifier("undefined");
    }

    /// <summary>Whether what the constructor assigns to <paramref name="parameter"/> would reach nobody: any out, and a ref it
    /// assigns that is no mutable value.</summary>
    private static bool IsLost(IParameterSymbol parameter, ConversionContext context)
    {
        var declared = parameter.OriginalDefinition;
        return declared.ContainingSymbol.Locations.Any(location => location.IsInSource)
            && (declared.RefKind == RefKind.Out
                || declared.RefKind == RefKind.Ref && !ValueCopies.IsMutableValue(declared.Type) && ValueCopies.IsAssigned(declared, context));
    }
}
