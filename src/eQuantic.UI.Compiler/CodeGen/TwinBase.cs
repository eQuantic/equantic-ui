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
            || !HasNone(of))
            return;
        if (of.IsPackages())
            converter.Report(written, ConversionSeverity.Error, "EQ2004",
                $"'{of.ToDisplayString()}' has no JavaScript translation: {of.PackageReason()}, so `{type.Identifier.ValueText}` would "
                + $"extend a class nothing defines. {of.PackageRemedy()} Where only the server uses `{type.Identifier.ValueText}`, mark "
                + "it [ServerOnly].");
        else
            converter.Report(written, ConversionSeverity.Error, "EQ2010", HostOnlySymbolExtensions.Message(of.ToDisplayString()));
    }

    /// <summary>
    /// Whether a component, which crosses whatever it is marked, stays on the server all the same: it says
    /// <c>[ServerOnly]</c>, and the class it derives from has nothing in the browser, a package's or another of the app's
    /// that stays there for the same reason, so no module of it could load.
    /// </summary>
    internal static bool KeepsOnTheServer(INamedTypeSymbol component) =>
        component.BaseType is { } of && Services.PlainClassModule.IsServerOnly(component) && (HasNone(of) || KeepsOnTheServer(of));

    /// <summary>Whether the browser has nothing of <paramref name="of"/>, a class read from an assembly.</summary>
    private static bool HasNone(INamedTypeSymbol of) =>
        !ExceptionTypes.Is(of) && !of.Locations.Any(location => location.IsInSource) && (of.IsPackages() || of.IsHostOnly());
}
