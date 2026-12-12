namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// A language's way of turning a source file into the lines the repetition measure compares: the
/// lines of code only (a blank line, a comment and an import are not code), each as tokens.
/// </summary>
public interface ICodeLines
{
    IReadOnlyList<CodeLine> Read(string source);
}
