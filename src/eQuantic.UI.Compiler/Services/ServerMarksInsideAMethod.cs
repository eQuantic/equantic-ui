using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A <c>[ServerOnly]</c> on a local function or a lambda, refused where it is written (EQ2019, #3277). C# takes a method's
/// attribute on both, and the mark says that a METHOD stays on the server. The code around one of these crosses and runs it, so
/// there is nothing to leave out: the body was written into the browser's module with nothing said. A mark in code that stays on
/// the server says what is so already, and is not read.
/// </summary>
internal static class ServerMarksInsideAMethod
{
    /// <summary>The refusals of the <paramref name="methods"/> one module is written from (<see cref="CrossingMethods.Of"/>), at
    /// each mark.</summary>
    public static IEnumerable<CompilationError> Check(IReadOnlyList<IMethodSymbol> methods, string sourcePath) =>
        from method in methods
        where method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction
        let mark = method.GetAttributes().FirstOrDefault(ServerContract.IsTheMark)?.ReadApplication()?.GetSyntax()
        where mark is not null
        select Refusal(method, mark.GetLocation().GetLineSpan(), sourcePath);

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
