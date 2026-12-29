using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerOnly]</c> on a local function or a lambda, refused where it is written (EQ2019, #3277). C# takes a method's
/// attribute on both, and the mark says that a METHOD stays on the server. The code around one of these crosses and runs it, so
/// there is nothing to leave out: the body was written into the browser's module with nothing said. A mark in code that stays on
/// the server says what is so already, and is not read.
/// </summary>
internal static class ServerMarksInsideAMethod
{
    /// <summary>The refusals of one module of <paramref name="type"/>, at each mark, as <see cref="UnregisteredServerActions.Check"/>
    /// asks them. None where <paramref name="model"/> does not hold its tree.</summary>
    public static IEnumerable<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model, SyntaxNode? function = null)
    {
        if (model is null || model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol self) return [];
        return from method in CrossingMethods.Of(type, self, model, function)
               where method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction
               let mark = method.GetAttributes().FirstOrDefault(ServerContract.IsTheMark)?.ReadApplication()?.GetSyntax()
               where mark is not null
               select Refusal(method, mark.GetLocation().GetLineSpan(), sourcePath);
    }

    private static CompilationError Refusal(IMethodSymbol method, FileLinePositionSpan at, string sourcePath) => new()
    {
        Code = "EQ2019",
        Message = $"{CrossingMethods.NameOf(method)} is marked [ServerOnly], and the mark keeps a method on the server, not a part of one: "
            + "the code around this one crosses to the browser, and would run it there. Move the code into a [ServerOnly] method and "
            + "call that from server code, or take the mark off.",
        SourcePath = string.IsNullOrEmpty(at.Path) ? sourcePath : at.Path,
        Line = at.StartLinePosition.Line + 1,
        Column = at.StartLinePosition.Character + 1,
        // Every type that takes an interface meets the mark in its default, and it is one thing to mend.
        Mistake = $"EQ2019 {at}",
    };
}
