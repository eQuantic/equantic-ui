namespace eQuantic.UI.Code;

/// <summary>
/// What is looked for in a document (#1120): the text, and how it is read. The find bar, an app's own
/// <c>CodeEditor.Search</c> and <see cref="CodeEditorController.FindAll"/> all take one, so a search written once
/// finds the same matches in the three.
/// </summary>
/// <param name="Text">What to look for. Empty matches nothing.</param>
/// <param name="MatchCase">Whether <c>Total</c> is another text than <c>total</c>. Off, the case is ignored.</param>
/// <param name="WholeWord">Whether a match that cuts a word at either of its edges is left out, in plain text and in
/// a regular expression alike: <c>item</c> is not in <c>items</c>.</param>
/// <param name="IsRegex">Whether the text is a regular expression, in .NET's syntax on every target. It is run over
/// each line by itself, so <c>^</c> and <c>$</c> are a line's ends, unless it can match a line break (it holds one,
/// or <c>\n</c>, <c>\r</c> or <c>\W</c>): it is then run over the whole text, and a match may span lines.</param>
public sealed record CodeSearch(string Text, bool MatchCase = false, bool WholeWord = false, bool IsRegex = false)
{
    /// <summary>
    /// Why the regular expression cannot be searched, in .NET's words, or null when it can: it does not parse, or
    /// the target has no way to run it. A search with an error matches nothing and throws nowhere, because a pattern
    /// is wrong at nearly every keystroke of typing it.
    /// </summary>
    public string? Error => new CodeSearchPattern(this).Error;
}
