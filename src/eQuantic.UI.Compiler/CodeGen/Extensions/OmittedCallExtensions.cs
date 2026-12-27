using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The calls C# leaves out of what it compiles (#2969). <c>partial void OnChanged(int n);</c> with no implementing half is
/// a method nobody wrote, and a call of it is dropped whole, its receiver and its arguments with it, so <c>OnChanged(Next())</c>
/// never runs <c>Next</c>. Written, the call named a method no twin has, and threw.
/// </summary>
internal static class OmittedCallExtensions
{
    /// <summary>Whether C# drops <paramref name="expression"/>: a call of a partial method nobody implements, or a
    /// <c>?.</c> that ends in one. Only one that answers nothing may have no implementing half: one that answers is
    /// written by a generator, and a call of it is never dropped in silence.</summary>
    internal static bool IsOmitted(this ExpressionSyntax expression, ConversionContext context) => expression switch
    {
        ConditionalAccessExpressionSyntax access => access.WhenNotNull.IsOmitted(context),
        InvocationExpressionSyntax call => context.SemanticHelper.GetSymbol(call) is IMethodSymbol { ReturnsVoid: true } method
            && (method.ReducedFrom ?? method).OriginalDefinition is { IsPartialDefinition: true, PartialImplementationPart: null },
        _ => false,
    };
}
