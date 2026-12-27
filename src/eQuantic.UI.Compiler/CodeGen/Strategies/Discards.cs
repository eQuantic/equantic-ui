using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>What C# throws away under the name <c>_</c>, asked of what it binds and never of its spelling.</summary>
internal static class Discards
{
    /// <summary>
    /// Whether <paramref name="target"/>, what an <c>out</c>, an assignment or a deconstruction names, takes nothing:
    /// <c>var _</c>, <c>int _</c>, and a bare <c>_</c> where nothing in scope has that name. Over a local, a parameter or a
    /// member called <c>_</c>, C# assigns it (#2683). Read as a name, a discard was a member of the component:
    /// <c>this._ = …</c> gave it a property nobody declared.
    /// </summary>
    public static bool Is(SyntaxNode target, ConversionContext context) =>
        target is DiscardDesignationSyntax or DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax }
        || target is IdentifierNameSyntax { Identifier.ValueText: "_" }
            && context.SemanticHelper.GetSymbol(target) is null or IDiscardSymbol;
}
