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
        foreach (var written in type.AllMembers(model).OfType<MethodDeclarationSyntax>().Where(member => member.Modifiers.Any(SyntaxKind.OverrideKeyword)))
        {
            if (model.ModelOf(written)?.GetDeclaredSymbol(written) is not { } method || !ComponentRule.IsTheEntryPoint(method)) continue;
            var isItsOwn = ServerContract.IsMarked(method);
            // A base that marks its own is told there, and its heirs have nothing to mend for it.
            var handed = ServerContract.MarksHandedTo(method).Where(marked => !ComponentRule.IsTheEntryPoint(marked) || !marked.Locations.Any(location => location.IsInSource)).ToList();
            if (!isItsOwn && handed.Count == 0) continue;
            var position = written.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            yield return new CompilationError
            {
                Code = "EQ2019",
                Message = Message(CrossingMethods.Quoted(method), method.Name, isItsOwn, string.Join(" and ", handed.Select(CrossingMethods.Quoted))),
                SourcePath = type.FileOf(written, sourcePath),
                Line = position.Line + 1,
                Column = position.Character + 1,
                // Both halves of a partial method carry the mark, and so does every component the same contracts hand it: it is one thing to mend.
                Mistake = $"EQ2019 {string.Join(" ", (isItsOwn ? handed.Prepend(method) : handed).Select(WhereItIsMarked))}",
            };
        }
    }

    private static string WhereItIsMarked(IMethodSymbol marked) =>
        marked.GetAttributes().First(ServerContract.IsTheMark).ReadApplication()?.GetSyntax().GetLocation().GetLineSpan().ToString() ?? marked.ToDisplayString();

    private static string Message(string method, string name, bool isItsOwn, string contracts)
    {
        var (says, off) = (isItsOwn, contracts) switch
        {
            (true, "") => ("is marked [ServerOnly]", ""),
            (true, _) => ($"is marked [ServerOnly] and answers {contracts}, which is marked too", $" it and {contracts}"),
            _ => ($"answers {contracts}, which is marked [ServerOnly]", $" {contracts}"),
        };
        return $"{method} {says}, and the browser draws the component with its {name}: left out, there would be nothing to draw. "
            + $"Move what has to stay on the server into a [ServerOnly] method or a [ServerAction], and take the mark off{off}.";
    }
}
