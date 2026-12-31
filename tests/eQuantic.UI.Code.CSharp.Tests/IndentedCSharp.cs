namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>C# as a team that indents another way writes it.</summary>
internal sealed class IndentedCSharp(CodeLanguageRules rules) : ICodeLanguage
{
    public string Name => CodeLanguages.CSharp.Name;

    public CodeLanguageRules Rules => rules;

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into) => CodeLanguages.CSharp.Tokenize(line, state, into);
}
