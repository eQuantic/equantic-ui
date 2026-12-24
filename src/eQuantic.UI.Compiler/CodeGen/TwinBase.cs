using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>The class a twin extends, which has to be one the browser has.</summary>
internal static class TwinBase
{
    /// <summary>
    /// Refuses the class <paramref name="type"/> derives from where the browser has nothing of it (#2552): a package's
    /// (EQ2004), or one only a host uses (EQ2010). The module said <c>extends LottiePlayer</c>, a name nothing in it defines,
    /// so the page that is the class stopped at a ReferenceError where it loaded. An exception over a package's extends the
    /// runtime's (<see cref="Eq.ExceptionBase"/>), and a class of source the build keeps out is refused by its own rule.
    /// </summary>
    internal static void RefuseOneWithNoTwin(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (type is InterfaceDeclarationSyntax || type.BaseList is not { Types: [{ Type: var written }, ..] }) return;
        if (model?.SyntaxTree != type.SyntaxTree || model.GetSymbolInfo(written).Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } of
            || ExceptionTypes.Is(of) || of.Locations.Any(location => location.IsInSource))
            return;
        if (of.IsPackages())
            converter.Report(written, ConversionSeverity.Error, "EQ2004",
                $"'{of.ToDisplayString()}' has no JavaScript translation: {of.PackageReason()}, so `{type.Identifier.ValueText}` would "
                + $"extend a class nothing defines. {TwinlessTypeExtensions.PackageRemedy}");
        else if (of.IsHostOnly())
            converter.Report(written, ConversionSeverity.Error, "EQ2010", HostOnlySymbolExtensions.Message(of.ToDisplayString()));
    }
}
