namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>One line of code that is not blank, a comment or an import, with its number in the file (from 1).</summary>
public sealed record CodeLine(int Number, IReadOnlyList<CodeToken> Tokens);
