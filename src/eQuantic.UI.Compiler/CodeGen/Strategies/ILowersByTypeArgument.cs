using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A strategy that lowers a call by what its METHOD's type argument names (#2464, <c>design.md</c> decision 5): a type
/// argument does not reach JavaScript, so the strategy hands the runtime what it named, a record's full name and its
/// twin (<c>AppThemeExtensions.value(theme, 'Shop.Inks', Inks)</c>) or the twin a lookup tests for
/// (<c>context.find(Theme)</c>). A GROUP of such a method is the delegate its call is, the arrow over that call
/// (<see cref="Expressions.MethodGroupStrategy"/>), which asks this of every strategy: the method bound to its
/// receiver lost the type argument, and built with no diagnostic. <c>TypeArgumentLoweringCoverageTests</c> fails on a
/// strategy that writes a twin from a method's type argument without saying so here.
/// </summary>
internal interface ILowersByTypeArgument
{
    /// <summary>Whether this strategy lowers a call of <paramref name="method"/>, as the model binds it, by its type
    /// argument.</summary>
    bool LowersByTypeArgument(IMethodSymbol method, ConversionContext context);
}
