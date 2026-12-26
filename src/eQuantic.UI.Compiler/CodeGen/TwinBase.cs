using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The class a twin extends, which the browser has to have a name for. An assembly the build has no source for has no twin
/// to extend, and the module was written all the same, <c>class Row extends Loading</c> with no <c>Loading</c> anywhere,
/// which threw as the page's modules loaded (#2958). Nothing else tells it: the base's name is in no expression, where the
/// fences of a package's type stand.
/// </summary>
internal static class TwinBase
{
    /// <summary>
    /// Refuses a component or a record whose base is a package's (EQ2004), where it is declared: a component is there to be
    /// drawn, and a record's value is rebuilt by its class in the browser wherever one crosses.
    /// </summary>
    internal static void RefuseAPackages(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (model?.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol { BaseType: { } @base } declared
            || !@base.IsPackages())
            return;
        converter.Report((SyntaxNode?)type.BaseList?.Types.FirstOrDefault() ?? type, ConversionSeverity.Error, "EQ2004", Message(declared));
    }

    /// <summary>
    /// What refuses the name of a plain class that stands on a package's, itself or through a base of the app's, or null where
    /// nothing does. It is asked where code that crosses names the class (<see cref="HostOnlySymbolExtensions.ReportIfKeptOut"/>),
    /// never where it is declared: a database context over a package's, which a page holds for its <c>[ServerAction]</c>, is a
    /// type the browser's code only annotates, and its module is never loaded. A component and a record are refused where they
    /// are declared, and an exception stands on the runtime's own, which carries the .NET types it is.
    /// </summary>
    internal static string? RefusalOf(INamedTypeSymbol type)
    {
        if (type.IsRecord || type.IsUiComponent()) return null;
        for (var at = type; at.BaseType is { } @base && at.Locations.Any(location => location.IsInSource); at = @base)
            if (@base.IsPackages()) return ExceptionTypes.Is(@base) ? null : Message(at);
        return null;
    }

    private static string Message(INamedTypeSymbol type) =>
        $"'{type.Name}' derives from '{type.BaseType!.ToDisplayString()}', which has no JavaScript translation: "
        + $"{type.BaseType.PackageReason()}, so "
        + (type.IsRecord
            ? "its twin would hold nothing the base declares, and compare and print without it. "
            : "its class in the browser would extend one nothing defines, and what the base loads or answers would be nowhere. ")
        + "Reference the project the base is written in, or a package of it that carries its sources, whose types the build compiles.";
}
