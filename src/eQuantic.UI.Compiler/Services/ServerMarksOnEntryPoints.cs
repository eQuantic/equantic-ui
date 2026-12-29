using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerOnly]</c> on what a component draws itself with, its <c>Build</c> or an element's <c>Render</c>, refused where
/// the method is written (EQ2019, #3277). The browser draws the component with it, so there is no leaving it out: the parser takes
/// the one the class declares whatever it carries, and its code crossed with nothing said, while an element's was left out and the
/// element drew as an empty <c>div</c>. The mark may be the method's own, or handed by the interface or the base it answers.
/// </summary>
internal static class ServerMarksOnEntryPoints
{
    /// <summary>The refusal of the entry point <paramref name="type"/> declares, at its name. None where
    /// <paramref name="model"/> does not hold its tree, as for <see cref="ServerMarksOnAccessors.Check"/>.</summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree) yield break;
        foreach (var written in type.Members.OfType<MethodDeclarationSyntax>().Where(member => member.Modifiers.Any(SyntaxKind.OverrideKeyword)))
        {
            if (model.GetDeclaredSymbol(written) is not { } method || !IsAnEntryPoint(method) || ServerContract.MarkedBy(method) is not { } marked) continue;
            // A base that marks its own is told there, and its heirs have nothing to mend.
            var isItsOwn = SymbolEqualityComparer.Default.Equals(marked, method);
            if (!isItsOwn && marked is IMethodSymbol above && IsAnEntryPoint(above) && marked.Locations.Any(location => location.IsInSource)) continue;
            var position = written.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            yield return new CompilationError
            {
                Code = "EQ2019",
                Message = Message(CrossingMethods.Quoted(method), method.Name, isItsOwn ? null : CrossingMethods.Quoted(marked)),
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            };
        }
    }

    /// <summary>Whether <paramref name="method"/> is the <c>Build</c> of a component or the <c>Render</c> of an element, by the
    /// one of the framework it overrides, or by its name where a base no compilation here binds hides that.</summary>
    private static bool IsAnEntryPoint(IMethodSymbol method)
    {
        if (method.Name is not ("Build" or "Render") || !method.IsOverride) return false;
        var root = method;
        while (root.OverriddenMethod is { } overridden) root = overridden;
        return root.IsOverride ? !method.ContainingType.BasesBind()
            : root.ContainingType is { Name: "UiComponent" or "HtmlElement" } of
                && of.ContainingNamespace.ToDisplayString() is "eQuantic.UI.Primitives" or "eQuantic.UI.Web";
    }

    private static string Message(string method, string name, string? contract) =>
        $"{method} {(contract is null ? "is marked [ServerOnly]" : $"answers {contract}, which is marked [ServerOnly]")}, and the browser draws the component with "
        + $"its {name}: left out, there would be nothing to draw. Move what has to stay on the server into a [ServerOnly] method or a "
        + $"[ServerAction], and take the mark off{(contract is null ? "" : $" {contract}")}.";
}
