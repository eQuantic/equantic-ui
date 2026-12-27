using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// The variables a statement reads before the scope it opens. C# lets a local function or a lambda hide a name of the method
/// around, so <c>switch (a) { case 1: int a = 0; … }</c> and <c>foreach (var a in a)</c> read the outer variable and declare
/// another. JavaScript puts the declaration in the scope the value is read in, where it is in its temporal dead zone.
/// </summary>
internal static class OuterNames
{
    /// <summary>Whether <paramref name="read"/> names a variable or a local function that one of <paramref name="declared"/>,
    /// the names the statement declares, hides.</summary>
    public static bool AreHidden(ExpressionSyntax read, IEnumerable<string> declared, ConversionContext context)
    {
        var outer = read.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Where(name => context.SemanticHelper.GetSymbol(name) is ILocalSymbol or IParameterSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction })
            .Select(name => name.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
        return outer.Count > 0 && declared.Any(outer.Contains);
    }
}
