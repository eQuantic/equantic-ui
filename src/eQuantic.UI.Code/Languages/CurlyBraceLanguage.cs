using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The shared scanner for the languages written with braces: C#, TypeScript, Java, Go, Rust and their
/// siblings. They differ in their words and in a few shapes, so the SCANNING lives here once, and each
/// language brings its tables and says the shapes that are its own: how a string opens and ends
/// (<see cref="StringAt"/>, <see cref="StringEnd"/>), what a word is (<see cref="WordEnd"/>), what an
/// attribute is (<see cref="AttributeEnd"/>).
/// <para>
/// The carried state is what makes a construct that spans lines work: a block comment opened on
/// one line, a C# verbatim string, a JS template literal. Anything else re-starts fresh on every
/// line, which is what keeps re-colouring a keystroke cheap.
/// </para>
/// </summary>
public abstract class CurlyBraceLanguage : ICodeLanguage
{
    /// <summary>Nothing carried — the line starts clean.</summary>
    protected const int StateNormal = 0;

    /// <summary>Inside a <c>/* … */</c> that opened on an earlier line.</summary>
    protected const int StateBlockComment = 1;

    /// <summary>Inside a multi-line string: C#'s <c>@"…"</c>, JS's <c>`…`</c>.</summary>
    protected const int StateMultilineString = 2;

    /// <summary>Inside a string between double quotes, <c>"…"</c>, where a backslash escapes.</summary>
    protected const int StateQuoted = 3;

    /// <summary>Inside a string or a character between single quotes, <c>'…'</c>, where a backslash escapes.</summary>
    protected const int StateSingleQuoted = 4;

    /// <summary>Inside what a directive says (<see cref="TextFollows"/>).</summary>
    protected const int StateText = 6;

    /// <summary>
    /// Inside a RAW string that opened on an earlier line: this plus what closes it, which in C# is
    /// the number of quotes that opened it (C# 11: <c>"""</c>, <c>""""</c>, …). Every state from here
    /// on is a string's, for a language to say what its own closes with.
    /// </summary>
    protected const int StateRawString = 16;

    /// <summary>How many strings are read one inside the expression of another. Past it an expression is read as the
    /// text of its string, so a line that nests a thousand costs no more than one that nests a few.</summary>
    protected const int MostNested = 16;

    /// <summary>How many of a mark are counted before a string's quote: Swift's hashes, C#'s dollars. A run that opens nothing
    /// is asked for a string at each of its marks, and past this a longer one costs no more. It is Rust's own limit.</summary>
    protected const int MostMarks = 255;

    public abstract string Name { get; }

    /// <summary>What the family shares, <c>//</c> and <c>/* … */</c> with the usual pairs, for a language to start from:
    /// <c>SharedRules with { IndentWidth = 2 }</c>.</summary>
    protected static readonly CodeLanguageRules SharedRules = new() { LineComment = "//", BlockComment = ("/*", "*/") };

    /// <summary>The family's own (<see cref="SharedRules"/>), unless the language says others.</summary>
    public virtual CodeLanguageRules Rules { get; } = SharedRules;

    /// <summary>The reserved words, exactly as written.</summary>
    protected abstract IReadOnlySet<string> ReservedWords { get; }

    /// <summary>Words that name a TYPE (the built-ins; declared types are caught by convention).</summary>
    protected abstract IReadOnlySet<string> TypeWords { get; }

    /// <summary>Words that ARE a value: <c>true</c>, <c>false</c> and <c>null</c>, unless a language has others.</summary>
    protected virtual IReadOnlySet<string> ConstantWords { get; } = new HashSet<string> { "false", "null", "true" };

    private IReadOnlyList<string>? _keywords;

    /// <summary>The words that are the language's only where another word follows, and a name anywhere else:
    /// Kotlin's <c>data class</c> beside a value called <c>data</c>. None unless a language says so.</summary>
    protected virtual IReadOnlySet<string> SoftWords => NoWords;

    /// <summary>The tables the colours read, as one list: the reserved words, the soft ones, the built-in
    /// types and the constants. Read when first asked, since a derived language's tables are not
    /// there yet while this constructor runs.</summary>
    public IReadOnlyList<string> Keywords => _keywords ??= ReservedWords.Concat(SoftWords).Concat(TypeWords).Concat(ConstantWords).Distinct().ToList();

    /// <summary>Whether <c>@"…"</c> opens a string that runs to the closing quote (C# verbatim).</summary>
    protected virtual bool HasVerbatimStrings => false;

    /// <summary>Whether <c>`…`</c> opens a string that spans lines (JS template literal).</summary>
    protected virtual bool HasTemplateStrings => false;

    /// <summary>Whether three or more quotes open a RAW string that ends at the same run of quotes
    /// and may span lines (C# 11).</summary>
    protected virtual bool HasRawStrings => false;

    /// <summary>Whether <c>[Attribute]</c> at the head of a line is an attribute (C#).</summary>
    protected virtual bool HasBracketAttributes => false;

    /// <summary>Whether <c>@decorator</c> marks a decorator (TypeScript) or an annotation (Java).</summary>
    protected virtual bool HasAtDecorators => false;

    /// <summary>Whether <c>/…/</c> is a regular expression where a value can start (JS), and not two divisions.</summary>
    protected virtual bool HasRegexLiterals => false;

    /// <summary>Whether a <c>/*</c> inside a block comment opens another, which needs a <c>*/</c> of its own (Rust).</summary>
    protected virtual bool NestsBlockComments => false;

    /// <summary>What separates the digits of a long number: <c>1_000</c>, and <c>1'000</c> in C++.</summary>
    protected virtual char DigitSeparator => '_';

    public virtual int Tokenize(string line, int state, List<CodeToken> into) => Scan(line, 0, state, 0, into).State;

    /// <summary>
    /// Reads <paramref name="line"/> from <paramref name="from"/> to its end, or to where it leaves the language
    /// (<see cref="LeavesAt"/>), and answers where it stopped, the state what follows starts in and the depth the rest of the
    /// line is read at. <paramref name="depth"/> is 0 at the head of a line, and what the last scan of it answered after that:
    /// it is <see cref="MostNested"/> once something that opened was looked for to the end of the line and does not close there,
    /// and nothing else is looked for that far, so a line is read a fixed number of times.
    /// </summary>
    protected (int At, int State, int Depth) Scan(string line, int from, int state, int depth, List<CodeToken> into)
    {
        var i = from;
        // Where the second of two divisions stands that were looked at as a regular expression: none is looked for before it, so
        // a line is still read a fixed number of times.
        var divided = from;

        // A construct carried over from the line above owns the head of this line.
        if (CommentDepth(state) > 0)
        {
            (i, var inside) = Comment(line, i, i, CommentDepth(state), into);
            if (inside != StateNormal) return (i, inside, depth);
        }
        else if (state != StateNormal)
        {
            (var end, depth) = EndOf(line, i, state, depth);
            (i, var inside) = Literal(line, i, end, state, into);
            if (inside != StateNormal) return (i, inside, depth);
        }

        while (i < line.Length)
        {
            var c = line[i];

            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (LeavesAt(line, i)) return (i, StateNormal, depth);

            // Comments first: everything else could be inside one.
            if (OpensLineComment(line, i))
            {
                var end = LineCommentEnd(line, i);
                Add(into, i, end - i, CodeTokenKind.Comment);
                i = end;
                continue;
            }
            if (c == '/' && i + 1 < line.Length && line[i + 1] == '*')
            {
                (i, var inside) = Comment(line, i, i + 2, 1, into);
                if (inside != StateNormal) return (i, inside, depth);
                continue;
            }

            // A regular expression is one literal, so the brackets and the quotes it is written with are its own.
            if (HasRegexLiterals && c == '/' && i >= divided && depth < MostNested && AValueStartsAfter(line, into, into.Count - 1))
            {
                var close = RegexClose(line, i + 1);
                var end = close < 0 ? -1 : RegexEnd(line, close + 1);
                if (close < 0) depth = MostNested;
                else if (end < 0) divided = close;
                else
                {
                    Add(into, i, end - i, CodeTokenKind.String);
                    i = end;
                    continue;
                }
            }

            if (StringAt(line, i) is { } opened)
            {
                (var end, depth) = EndOf(line, opened.TextStart, opened.State, depth);
                (i, var inside) = Literal(line, i, end, opened.State, into);
                if (inside != StateNormal) return (i, inside, depth);
                continue;
            }

            // Numbers: 42, 3.14, 0xFF, 1_000, 1e-9, 10f.
            if (char.IsDigit(c))
            {
                var end = ScanNumber(line, i);
                Add(into, i, end - i, CodeTokenKind.Number);
                i = end;
                continue;
            }

            var word = WordEnd(line, i);
            if (word > i)
            {
                // A parenthesis that starts the text calls nothing.
                var said = TextFollows(line, i, word);
                Add(into, i, word - i, WordKind(line[i..word], line, said ? line.Length : word));
                i = word;
                if (!said) continue;
                i = PastSpace(line, word);
                if (i >= line.Length) continue;
                (i, var inside) = Literal(line, i, StringEnd(line, i, StateText, depth), StateText, into);
                if (inside != StateNormal) return (i, inside, depth);
                continue;
            }

            var attribute = depth < MostNested ? AttributeEnd(line, i) : i;
            if (attribute < 0) depth = MostNested;
            if (attribute > i)
            {
                Add(into, i, attribute - i, CodeTokenKind.Attribute);
                i = attribute;
                continue;
            }

            Add(into, i, 1, Punctuation.Contains(c) ? CodeTokenKind.Punctuation : CodeTokenKind.Operator);
            i++;
        }

        return (i, StateNormal, depth);
    }

    /// <summary>Colours the comment that opened at <paramref name="start"/> and is read from <paramref name="from"/>,
    /// <paramref name="depth"/> comments deep there, to its end or the line's.</summary>
    private (int At, int State) Comment(string line, int start, int from, int depth, List<CodeToken> into)
    {
        var i = from;
        while (i + 1 < line.Length)
        {
            if (line[i] == '*' && line[i + 1] == '/')
            {
                i += 2;
                depth--;
                if (depth > 0) continue;
                Add(into, start, i - start, CodeTokenKind.Comment);
                return (i, StateNormal);
            }
            if (NestsBlockComments && line[i] == '/' && line[i + 1] == '*')
            {
                i += 2;
                depth++;
                continue;
            }
            i++;
        }
        Add(into, start, line.Length - start, CodeTokenKind.Comment);
        // One comment deep is the state every language has, and each one more goes down from it.
        return (line.Length, depth == 1 ? StateBlockComment : -depth);
    }

    /// <summary>How many block comments a line in <paramref name="state"/> starts inside.</summary>
    private static int CommentDepth(int state) => state == StateBlockComment ? 1 : state < 0 ? -state : 0;

    /// <summary>
    /// Where the string read from <paramref name="from"/> ends (<see cref="StringEnd"/>), and the depth the next one on the
    /// line is read at. An expression may close nowhere on the line, because it goes on over the next ones or because a
    /// regular expression in it holds a quote. The string is then read again as text alone, and so is every one after it,
    /// so a line is read a fixed number of times.
    /// </summary>
    private (int End, int Depth) EndOf(string line, int from, int state, int depth)
    {
        var end = StringEnd(line, from, state, depth);
        return end >= 0 || depth == MostNested ? (end, depth) : (StringEnd(line, from, state, MostNested), MostNested);
    }

    /// <summary>Colours the string that opened at <paramref name="start"/>, to its <paramref name="end"/>, or to the line's
    /// when it is -1.</summary>
    private (int At, int State) Literal(string line, int start, int end, int state, List<CodeToken> into)
    {
        if (end < 0)
        {
            Add(into, start, line.Length - start, CodeTokenKind.String);
            return (line.Length, SpansLines(line, state) ? state : StateNormal);
        }
        Add(into, start, end - start, CodeTokenKind.String);
        return (end, StateNormal);
    }

    /// <summary>
    /// The string that opens at <paramref name="index"/>, or null when none does. A string's PREFIX belongs to it
    /// (C#'s $, @, $@ or @$, and a raw string's run of $), and it is read AT the prefix. Read from the quote looking
    /// back, a $ right after an operator had already joined that operator's token (x=>$"…"), and the two tokens drew
    /// it twice.
    /// </summary>
    protected virtual CodeStringStart? StringAt(string line, int index)
    {
        var c = line[index];
        if (HasVerbatimStrings && (c == '$' || c == '@') && PrefixedString(line, index) is { } prefixed)
        {
            // A raw string takes $ and never @: @$""" opens a VERBATIM string whose first
            // character is an escaped quote.
            var run = QuotesAt(line, prefixed.Quote);
            if (HasRawStrings && !prefixed.Verbatim && run >= 3) return new CodeStringStart(prefixed.Quote + run, StateRawString + run);
            return new CodeStringStart(prefixed.Quote + 1, prefixed.Verbatim ? StateMultilineString : StateQuoted);
        }
        if (HasTemplateStrings && c == '`') return new CodeStringStart(index + 1, StateMultilineString);
        if (HasRawStrings && c == '"' && QuotesAt(line, index) >= 3)
        {
            var quotes = QuotesAt(line, index);
            return new CodeStringStart(index + quotes, StateRawString + quotes);
        }
        if (c == '"') return new CodeStringStart(index + 1, StateQuoted);
        return c == '\'' ? new CodeStringStart(index + 1, StateSingleQuoted) : null;
    }

    /// <summary>Where the string a line is inside, by its <paramref name="state"/>, ends when it is read from
    /// <paramref name="from"/>: after what closes it, or -1 if it goes on past the line. It stands in the expressions of
    /// <paramref name="depth"/> other strings, which a language that asks for one inside it hands on.</summary>
    protected virtual int StringEnd(string line, int from, int state, int depth) => state switch
    {
        StateQuoted => ScanQuoted(line, from, '"', depth),
        StateSingleQuoted => ScanQuoted(line, from, '\'', depth),
        StateMultilineString => HasTemplateStrings ? ScanQuoted(line, from, '`', depth) : ScanVerbatim(line, from),
        StateText => -1,
        _ => CloseRaw(line, from, state - StateRawString, depth),
    };

    /// <summary>
    /// Where the expression that opens at <paramref name="index"/>, inside a string between <paramref name="quote"/>s, ends:
    /// Kotlin's <c>${…}</c>. It is <paramref name="index"/> when none opens there, and -1 when the line does not close it,
    /// and then the string is read as text alone. A quote in an expression opens a string of its own, and does not end the
    /// one around it.
    /// </summary>
    protected virtual int ExpressionEnd(string line, int index, char quote, int depth) => index;

    /// <summary><see cref="ExpressionEnd"/>, as deep as expressions are read.</summary>
    private int PastExpression(string line, int index, char quote, int depth) =>
        depth < MostNested ? ExpressionEnd(line, index, quote, depth) : index;

    /// <summary>Whether a string in <paramref name="state"/> goes on into the next line when <paramref name="line"/> does
    /// not close it. Any other ends with its line.</summary>
    protected virtual bool SpansLines(string line, int state) => state == StateMultilineString || state >= StateRawString;

    /// <summary>Whether what stands at <paramref name="index"/> belongs to another language, and the scan stops there
    /// (PHP's closing tag).</summary>
    protected virtual bool LeavesAt(string line, int index) => false;

    /// <summary>Whether what follows the word from <paramref name="start"/> to <paramref name="end"/> is a text, and no code: what a
    /// directive says, as the title of a C# region is. It runs to the end of the line, unless the language ends it before that
    /// (<see cref="StringEnd"/>) or takes it on into the next (<see cref="SpansLines"/>), in <see cref="StateText"/>.</summary>
    protected virtual bool TextFollows(string line, int start, int end) => false;

    /// <summary>Whether a comment that runs to the end of the line opens at <paramref name="index"/>.</summary>
    protected virtual bool OpensLineComment(string line, int index) =>
        line[index] == '/' && index + 1 < line.Length && line[index + 1] == '/';

    /// <summary>Where the line comment that opens at <paramref name="index"/> ends.</summary>
    protected virtual int LineCommentEnd(string line, int index) => line.Length;

    /// <summary>Where the word that starts at <paramref name="index"/> ends, or <paramref name="index"/> when none starts
    /// there. A language whose words take another first character, or quotes, says so here.</summary>
    protected virtual int WordEnd(string line, int index)
    {
        var c = line[index];
        if (!char.IsLetter(c) && c != '_' && !(HasAtDecorators && c == '@')) return index;
        return WordCharsEnd(line, c == '@' ? index + 1 : index);
    }

    /// <summary>Where the letters, digits and underscores that run from <paramref name="index"/> end.</summary>
    protected static int WordCharsEnd(string line, int index)
    {
        while (index < line.Length && CodeDocument.IsWordChar(line[index])) index++;
        return index;
    }

    /// <summary>Where the attribute that starts at <paramref name="index"/> ends, <paramref name="index"/> when none
    /// starts there, or -1 when one does and does not close on this line. In C# it is a bracketed name at the head of a line:
    /// [Fact], [Page("/x")], [return: NotNull].</summary>
    protected virtual int AttributeEnd(string line, int index)
    {
        if (!HasBracketAttributes || line[index] != '[' || !IsLineHead(line, index)) return index;
        // A list that starts a line is no attribute: [new Row(), …], [.. rows].
        var end = WordCharsEnd(line, index + 1);
        var word = line[(index + 1)..end];
        if (word.Length == 0 || char.IsDigit(word[0])) return index;
        return ReservedWords.Contains(word) && NextNonSpace(line, end) != ':' ? index : BracketsEnd(line, index);
    }

    /// <summary>Where the brackets that open at <paramref name="index"/> close, or -1 when that is not on this line. A
    /// bracket in a string is the string's.</summary>
    protected int BracketsEnd(string line, int index) => BalancedEnd(line, index + 1, '[', ']', 0);

    /// <summary>Where the <paramref name="close"/> of an <paramref name="open"/> that stands before <paramref name="from"/>
    /// ends, those between them counted and the ones in a string left to it, or -1 when it is not on this line.</summary>
    protected int BalancedEnd(string line, int from, char open, char close, int depth)
    {
        var opened = 1;
        for (var i = from; i < line.Length; i++)
        {
            if (StringAt(line, i) is { } text)
            {
                var end = StringEnd(line, text.TextStart, text.State, depth + 1);
                if (end < 0) return -1;
                i = end - 1;
            }
            else if (line[i] == open) opened++;
            else if (line[i] == close && --opened == 0) return i + 1;
        }
        return -1;
    }

    /// <summary>What a bare word means here. Overridable for a language with its own habits.</summary>
    protected virtual CodeTokenKind WordKind(string word, string line, int afterIndex)
    {
        if (word.Length > 1 && word[0] == '@') return CodeTokenKind.Attribute;
        var next = NextNonSpace(line, afterIndex);
        // A member may be called like a word of the language: map.get(key). Two dots are an operator, or a spread.
        var dot = afterIndex - word.Length - 1;
        if (next == '(' && dot >= 0 && line[dot] == '.' && (dot == 0 || line[dot - 1] != '.')) return CodeTokenKind.Function;
        if (ReservedWords.Contains(word)) return CodeTokenKind.Keyword;
        if (ConstantWords.Contains(word)) return CodeTokenKind.Constant;
        if (TypeWords.Contains(word)) return CodeTokenKind.Type;

        // A word followed by '(' is being CALLED; a word that starts upper-case is a type, which
        // is a convention rather than a rule — and a convention is all a colouriser needs.
        if (SoftWords.Contains(word) && IntroducesAName(line, afterIndex)) return CodeTokenKind.Keyword;
        if (next == '(') return CodeTokenKind.Function;
        if (word.Length > 0 && char.IsUpper(word[0])) return CodeTokenKind.Type;
        return CodeTokenKind.Plain;
    }

    /// <summary>Whether a word stands at or after <paramref name="index"/> that is no operator: <c>data class</c> declares, and
    /// <c>data in seen</c> reads a value called so.</summary>
    private static bool IntroducesAName(string line, int index)
    {
        index = PastSpace(line, index);
        if (index >= line.Length || (!char.IsLetter(line[index]) && line[index] != '_')) return false;
        return !OperatorWords.Contains(line[index..WordCharsEnd(line, index)]);
    }

    private static readonly HashSet<string> NoWords = [];

    /// <summary>The operators the family writes as words.</summary>
    private static readonly HashSet<string> OperatorWords = ["and", "as", "in", "instanceof", "is", "or", "to", "until", "xor"];

    private static readonly HashSet<char> Punctuation = ['(', ')', '[', ']', '{', '}', ',', ';', '.', ':'];

    /// <summary>
    /// Where the quote of a C# string that opens with a prefix at <paramref name="start"/> is, and
    /// whether the prefix makes it verbatim: <c>$"…"</c>, <c>@"…"</c>, <c>$@"…"</c> and <c>@$"…"</c>,
    /// and a raw string's <c>$$"""…"""</c>. Null when what begins there is not a string.
    /// </summary>
    private static (int Quote, bool Verbatim)? PrefixedString(string line, int start)
    {
        var verbatim = false;
        var i = start;
        while (i < line.Length && i < start + MostMarks && (line[i] == '$' || line[i] == '@'))
        {
            if (line[i] == '@')
            {
                if (verbatim) return null;
                verbatim = true;
            }
            i++;
        }
        return i < line.Length && line[i] == '"' ? (i, verbatim) : null;
    }

    /// <summary>Adds a token, and joins it to the last one when they are one run of one kind.</summary>
    protected static void Add(List<CodeToken> into, int start, int length, CodeTokenKind kind)
    {
        if (length <= 0) return;
        // Runs of the same kind merge — fewer spans means fewer nodes on screen.
        if (into.Count > 0 && into[^1].Kind == kind && into[^1].End == start)
        {
            into[^1] = into[^1] with { Length = into[^1].Length + length };
            return;
        }
        into.Add(new CodeToken(start, length, kind));
    }

    /// <summary>Scans to the closing quote, honouring backslash escapes and the expressions in it (<see cref="ExpressionEnd"/>).
    /// -1 = the line ended first.</summary>
    protected int ScanQuoted(string line, int from, char quote, int depth)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\') { i++; continue; }
            if (line[i] == quote) return i + 1;
            var past = PastExpression(line, i, quote, depth);
            if (past < 0) return -1;
            if (past > i) i = past - 1;
        }
        return -1;
    }

    /// <summary>Where the string or the character that opens at <paramref name="index"/> ends, <paramref name="index"/> when
    /// none opens there, and the line's end when the line does not close it.</summary>
    internal int LiteralEnd(string line, int index)
    {
        if (StringAt(line, index) is not { } text) return index;
        var end = StringEnd(line, text.TextStart, text.State, 0);
        return end < 0 ? line.Length : end;
    }

    /// <summary>Whether what is read of the line, up to its token <paramref name="last"/>, leaves room for a value, so a slash there
    /// opens a regular expression: after an operator, an opening bracket, a comma or a keyword. After a value it divides, and
    /// after an angle bracket it belongs to a tag.</summary>
    private static bool AValueStartsAfter(string line, List<CodeToken> read, int last)
    {
        while (last >= 0 && read[last].Kind == CodeTokenKind.Comment) last--;
        if (last < 0) return true;
        var token = read[last];
        // A member may be called like a word of the language: range.from. Three dots spread what follows them.
        if (token.Kind == CodeTokenKind.Keyword)
            return line[token.Start..token.End] is not ("this" or "super")
                && (token.Start == 0 || line[token.Start - 1] != '.' || (token.Start > 1 && line[token.Start - 2] == '.'));
        if (token.Kind != CodeTokenKind.Operator && token.Kind != CodeTokenKind.Punctuation) return false;
        var before = line[token.End - 1];
        var twice = token.Length > 1 ? line[token.End - 2] : '\0';
        return before switch
        {
            ')' or ']' or '}' or '<' => false,
            '>' => twice == '=',
            '+' or '-' => twice != before,
            // Right after a value it says that there is one, and before one it negates it. What a parenthesis or a brace closes may
            // be a value or a condition: in if(a)!/b/.test(c) the slash touches it, and what follows the second one says the rest
            // (RegexEnd).
            '!' => token.Length > 1 || last == 0 || read[last - 1].End != token.Start
                || (line[token.Start - 1] is ')' or '}' && token.End < line.Length && line[token.End] == '/')
                || AValueStartsAfter(line, read, last - 1),
            _ => true,
        };
    }

    /// <summary>The slash that closes the regular expression that opened before <paramref name="from"/>: one in a class of
    /// characters, or escaped, is part of it. -1 = the line ended first.</summary>
    private static int RegexClose(string line, int from)
    {
        var inClass = false;
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\') i++;
            else if (line[i] == '[') inClass = true;
            else if (line[i] == ']') inClass = false;
            else if (line[i] == '/' && !inClass) return i;
        }
        return -1;
    }

    /// <summary>Where the regular expression whose last slash is before <paramref name="from"/> ends, its flags included, or -1
    /// when what follows says that there is none: a value, a parenthesis, a minus or another slash, which make its two slashes
    /// divisions, or the end of a tag, which a line of JSX may start with.</summary>
    private static int RegexEnd(string line, int from)
    {
        var end = from;
        while (end < line.Length && line[end] is 'd' or 'g' or 'i' or 'm' or 's' or 'u' or 'v' or 'y') end++;
        if (end < line.Length && (CodeDocument.IsWordChar(line[end]) || line[end] is '$' or '/')) return -1;
        var next = PastSpace(line, end);
        if (next >= line.Length) return end;
        if (line[next] is '(' or '"' or '\'' or '`' or '$' or '>' or '-') return -1;
        if (line[next] == '/') return next + 1 < line.Length && line[next + 1] is '/' or '*' ? end : -1;
        if (!CodeDocument.IsWordChar(line[next])) return end;
        return line[next..WordCharsEnd(line, next)] is "in" or "instanceof" or "as" or "satisfies" ? end : -1;
    }

    /// <summary>How many quotes run from <paramref name="index"/>.</summary>
    protected static int QuotesAt(string line, int index) => CountOf(line, index, '"');

    /// <summary>How many of <paramref name="mark"/> run from <paramref name="index"/>: the quotes, or the hashes, a string
    /// opens and closes with. It stops at <paramref name="most"/>.</summary>
    protected static int CountOf(string line, int index, char mark, int most = int.MaxValue)
    {
        var count = 0;
        while (count < most && index + count < line.Length && line[index + count] == mark) count++;
        return count;
    }

    /// <summary>Whether <paramref name="times"/> of <paramref name="mark"/> run from <paramref name="index"/>, whatever follows
    /// them: the three quotes of a text block, the hashes a string closes with.</summary>
    protected static bool Repeats(string line, int index, char mark, int times) => CountOf(line, index, mark, times) == times;

    /// <summary>Where a raw string of <paramref name="quotes"/> quotes ends on this line, after
    /// the run that closes it, or -1 if it goes on. A shorter run of quotes is part of its text.</summary>
    protected int CloseRaw(string line, int from, int quotes, int depth)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] != '"')
            {
                var past = PastExpression(line, i, '"', depth);
                if (past < 0) return -1;
                if (past > i) i = past - 1;
                continue;
            }
            var run = QuotesAt(line, i);
            if (run >= quotes) return i + run;
            i += run - 1;
        }
        return -1;
    }

    /// <summary>Scans a verbatim string, where the only escape is a doubled quote.</summary>
    protected static int ScanVerbatim(string line, int from)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] != '"') continue;
            if (i + 1 < line.Length && line[i + 1] == '"') { i++; continue; }
            return i + 1;
        }
        return -1;
    }

    /// <summary>Where the number that starts at <paramref name="from"/> ends, its suffix included.</summary>
    protected int ScanNumber(string line, int from)
    {
        var i = from;
        if (line[i] == '0' && i + 1 < line.Length && (line[i + 1] == 'x' || line[i + 1] == 'X' ||
                                                      line[i + 1] == 'b' || line[i + 1] == 'B'))
        {
            i += 2;
            while (i < line.Length && (char.IsLetterOrDigit(line[i]) || Separates(line, i))) i++;
            return i;
        }
        while (i < line.Length && (char.IsDigit(line[i]) || Separates(line, i))) i++;
        if (i < line.Length && line[i] == '.' && i + 1 < line.Length && char.IsDigit(line[i + 1]))
        {
            i++;
            while (i < line.Length && (char.IsDigit(line[i]) || Separates(line, i))) i++;
        }
        if (i < line.Length && (line[i] == 'e' || line[i] == 'E'))
        {
            var exponent = i + 1;
            if (exponent < line.Length && (line[exponent] == '+' || line[exponent] == '-')) exponent++;
            if (exponent < line.Length && char.IsDigit(line[exponent]))
            {
                i = exponent;
                while (i < line.Length && char.IsDigit(line[i])) i++;
            }
        }
        // A numeric suffix: 10f, 3.14m, 42L, 1u.
        while (i < line.Length && char.IsLetter(line[i])) i++;
        return i;
    }

    /// <summary>Whether a separator of digits stands at <paramref name="index"/>. A quote is one only before another digit:
    /// after the last it opens a character.</summary>
    private bool Separates(string line, int index) =>
        line[index] == DigitSeparator
        && (DigitSeparator == '_' || (index + 1 < line.Length && char.IsLetterOrDigit(line[index + 1])));

    /// <summary>Scans a string between three quotes, honouring backslash escapes, from <paramref name="from"/> to after the
    /// three that close it. -1 = the line ended first.</summary>
    protected static int ScanTripleQuoted(string line, int from)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\') { i++; continue; }
            if (Repeats(line, i, '"', 3)) return i + 3;
        }
        return -1;
    }

    /// <summary>Where a name between backticks that opens at <paramref name="index"/> ends (<c>`is`</c> in Kotlin and in
    /// Swift), or <paramref name="index"/> when the line does not close it.</summary>
    protected static int QuotedNameEnd(string line, int index)
    {
        var close = line.IndexOf('`', index + 1);
        return close < 0 ? index : close + 1;
    }

    protected static char NextNonSpace(string line, int from)
    {
        var next = PastSpace(line, from);
        return next < line.Length ? line[next] : '\0';
    }

    /// <summary>Where the white space that runs from <paramref name="index"/> ends.</summary>
    protected static int PastSpace(string line, int index)
    {
        while (index < line.Length && char.IsWhiteSpace(line[index])) index++;
        return index;
    }

    /// <summary>Where the white space that runs up to <paramref name="index"/> starts.</summary>
    protected static int SpaceStart(string line, int index)
    {
        while (index > 0 && char.IsWhiteSpace(line[index - 1])) index--;
        return index;
    }

    /// <summary>Whether nothing but white space stands before <paramref name="index"/>. It is read back from there, so what
    /// asks at every mark of a line reads the white space at its head once.</summary>
    protected static bool IsLineHead(string line, int index) => SpaceStart(line, index) == 0;
}
