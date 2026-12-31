namespace eQuantic.UI.Code;

/// <summary>
/// The colours of a document, kept up to date INCREMENTALLY.
/// <para>
/// A keystroke changes one line. Re-tokenizing the file for it is what makes an editor feel slow
/// on anything real, so this keeps the tokens per line plus the state each line ENDS in: when a
/// line changes, it re-tokenizes that line, and it continues down the file only while the ending
/// state keeps coming out different — which is exactly the case of a block comment being opened or
/// closed, and no other case at all.
/// </para>
/// </summary>
public sealed class CodeHighlighter
{
    private readonly List<List<CodeToken>> _tokens = [];
    private readonly List<int> _endStates = [];
    private readonly CodeBracketLayer _brackets = new();
    private readonly Dictionary<int, CodeLaidLine> _laid = new();
    // One list, so that a line with nothing said of it is laid from what it was laid from.
    private readonly IReadOnlyList<CodeToken> _nothing = [];

    public CodeHighlighter(ICodeLanguage language) => Language = language;

    /// <summary>What a language service said the names are, over the grammar's tokens, or null (#1123).</summary>
    internal CodeSemanticLayer? Semantics { get; set; }

    public ICodeLanguage Language { get; private set; }

    /// <summary>Raised when the language is swapped, for the session whose providers named things in the one before.</summary>
    internal event Action? LanguageChanged;

    /// <summary>Swaps the language — everything re-colours, because everything means something else, what a language
    /// service said of the names included, and the service is asked again.</summary>
    public void UseLanguage(ICodeLanguage language)
    {
        Language = language;
        Invalidate();
        Semantics = null;
        LanguageChanged?.Invoke();
    }

    /// <summary>Drops every cached line; the next read re-tokenizes what it needs.</summary>
    public void Invalidate()
    {
        _tokens.Clear();
        _endStates.Clear();
        _brackets.TrimTo(0);
        _laid.Clear();
    }

    /// <summary>The colours of one line: the grammar's tokens, tokenizing (and caching) whatever is missing above it,
    /// and over them what a language service said its names are (<see cref="CodeSemanticTokens"/>). With
    /// <paramref name="colorBrackets"/> each bracket is in the colour of its pair's depth (#1125), over both.
    /// <para>
    /// While they say the same it answers the very list it answered before, since a row is kept while its tokens are that
    /// list (<c>CodeBlock</c>): a key draws the line it was typed in, and not every one with a bracket or a name in it.
    /// </para>
    /// </summary>
    public IReadOnlyList<CodeToken> TokensFor(CodeDocument document, int line, bool colorBrackets = false)
    {
        var grammar = GrammarFor(document, line);
        var names = Semantics?.Of(line) ?? _nothing;
        var brackets = colorBrackets ? _brackets.Of(this, document, line) : _nothing;
        if (names.Count == 0 && brackets.Count == 0) return grammar;
        _laid.TryGetValue(line, out var kept);
        if (kept is not null && kept.IsOf(grammar, names, brackets)) return kept.Tokens;
        var tokens = CodeTokenLayer.Over(CodeTokenLayer.Over(grammar, names), brackets);
        if (kept is not null && kept.Tokens.SequenceEqual(tokens)) tokens = kept.Tokens;
        _laid[line] = new CodeLaidLine(grammar, names, brackets, tokens);
        return tokens;
    }

    /// <summary>What the grammar alone says of a line, for what asks where it is written, in a comment or in code, and
    /// not how it is drawn.</summary>
    internal IReadOnlyList<CodeToken> GrammarFor(CodeDocument document, int line)
    {
        if (line < 0 || line >= document.LineCount) return [];
        EnsureThrough(document, line);
        return _tokens[line];
    }

    /// <summary>
    /// Tells the highlighter an edit rewrote lines from <paramref name="line"/> on: as many as it
    /// inserted after the first, and it removed <paramref name="linesRemoved"/>. Returns how far down
    /// the file the colours moved — usually just the lines the edit touched, and the rest of the file
    /// when a multi-line construct opened or closed. A caller repainting only what changed uses the
    /// number; a caller repainting everything can ignore it. The colours of the brackets are not counted (#1125): one
    /// written or taken away on a line may change those of every line under it, so a caller that draws them repaints all it
    /// shows.
    /// </summary>
    public int LineChanged(CodeDocument document, int line, int linesInserted = 0, int linesRemoved = 0)
    {
        _brackets.TrimTo(line);
        if (linesInserted != linesRemoved)
        {
            // The line COUNT moved: everything below shifted, and a cache indexed by line number
            // cannot shift with it cheaply. Drop from here down and let it refill lazily.
            TrimTo(line);
            return document.LineCount - 1;
        }

        if (line >= _tokens.Count) return line;

        // EVERY line the edit rewrote, not only the first: ⌘/ and Tab over a selection rewrite each
        // line they touch in one edit, and the lines after the first kept the tokens of the text
        // they used to hold (colours off by the indent Tab added, a comment longer than the line ⌘/
        // had emptied).
        var last = Math.Min(line + linesInserted, _tokens.Count - 1);
        var before = _endStates[last];
        for (var rewritten = line; rewritten <= last; rewritten++) Retokenize(document, rewritten);
        if (_endStates[last] == before) return last;

        // The state at the end of the edit changed, so the next line means something else now.
        for (var next = last + 1; next < _tokens.Count; next++)
        {
            var previous = _endStates[next];
            Retokenize(document, next);
            if (_endStates[next] == previous) return next;
        }
        return _tokens.Count - 1;
    }

    private void EnsureThrough(CodeDocument document, int line)
    {
        while (_tokens.Count <= line && _tokens.Count < document.LineCount)
        {
            var index = _tokens.Count;
            var state = index == 0 ? 0 : _endStates[index - 1];
            var tokens = new List<CodeToken>();
            var endState = Language.Tokenize(document.Line(index), state, tokens);
            _tokens.Add(tokens);
            _endStates.Add(endState);
        }
    }

    /// <summary>Colours <paramref name="line"/> again, in a list of its own: the one before was handed out, and a row that is
    /// kept while its tokens are the same list (<c>CodeBlock</c>) would keep the colours it had.</summary>
    private void Retokenize(CodeDocument document, int line)
    {
        var state = line == 0 ? 0 : _endStates[line - 1];
        var tokens = new List<CodeToken>();
        _endStates[line] = Language.Tokenize(document.Line(line), state, tokens);
        _tokens[line] = tokens;
    }

    private void TrimTo(int line)
    {
        if (line >= _tokens.Count) return;
        _tokens.RemoveRange(line, _tokens.Count - line);
        _endStates.RemoveRange(line, _endStates.Count - line);
    }
}
