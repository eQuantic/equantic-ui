namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>What a <see cref="TypeScriptToken"/> is. A template literal is ONE token, its holes inside it.</summary>
public enum TypeScriptTokenKind
{
    Identifier,
    Number,
    String,
    Template,
    Regex,
    Punctuation,
}
