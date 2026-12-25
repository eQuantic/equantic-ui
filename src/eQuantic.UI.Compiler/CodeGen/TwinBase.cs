using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>The class a twin extends, which the browser has to have a name for.</summary>
internal static class TwinBase
{
    /// <summary>
    /// Refuses a class, a record or a component whose base is a package's (EQ2004): an assembly the build has no source for
    /// has no twin to extend, and the module was written all the same, <c>class Row extends Loading</c> with no
    /// <c>Loading</c> anywhere, which threw as the page's modules loaded (#2958). Nothing else tells it: the base's name is
    /// in no expression, where the fences of a package's type stand.
    /// </summary>
    internal static void RefuseAPackages(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (model?.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol { BaseType: { } @base } || !@base.IsPackages())
            return;
        converter.Report((SyntaxNode?)type.BaseList?.Types.FirstOrDefault() ?? type, ConversionSeverity.Error, "EQ2004",
            $"'{type.Identifier.ValueText}' derives from '{@base.ToDisplayString()}', which has no JavaScript translation: "
            + $"{@base.PackageReason()}, so its class in the browser would extend one nothing defines, and what the base loads or "
            + "answers would be nowhere. Reference the project the base is written in, or a package of it that carries its "
            + "sources, whose types the build compiles.");
    }
}
