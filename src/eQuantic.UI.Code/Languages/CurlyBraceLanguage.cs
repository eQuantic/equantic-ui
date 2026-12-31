using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The shared scanner for the languages written with braces: C#, TypeScript, Java, Go, Rust and their
/// siblings, and for the ones whose comments, strings and words have the same shapes, SQL and the shells.
/// They differ in their words and in a few shapes, so the SCANNING lives here once, and each
/// language brings its tables and says the shapes that are its own: how a string opens and stops
/// (<see cref="StringAt"/>, <see cref="StringStop"/>), what a word is (<see cref="WordEnd"/>), what an
/// attribute is (<see cref="AttributeEnd"/>). What opens a comment is what its <see cref="Rules"/> say.
/// <para>
/// The carried state is what makes a construct that spans lines work: a block comment opened on
/// one line, a C# verbatim string, a JS template literal and the expression in one. Anything else re-starts
/// fresh on every line, which is what keeps re-colouring a keystroke cheap.
/// </para>
/// <para>
/// A line is read ONCE. A string stops where an expression opens in it, the expression is read as the code it is, and the bracket that
/// closes it takes the string back, so nothing is looked for ahead but the end of an attribute and of a regular expression, and those
/// not again once one closes nowhere.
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

    /// <summary>How many strings are read one inside the expression of another. Past it an expression is the text of its string, so
    /// what a line hands the next one has an end.</summary>
    private const int MostNested = 16;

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

    public virtual CodeState Tokenize(string line, CodeState state, List<CodeToken> into) =>
        AfterLine(line, Scan(line, 0, state, true, into).State);

    /// <summary>
    /// Reads <paramref name="line"/> from <paramref name="from"/> to its end, or to where it leaves the language
    /// (<see cref="LeavesAt"/>), and answers where it stopped, the state it is in there, and whether the rest of the line may still be
    /// looked through. <paramref name="looks"/> is true at the head of a line and what the last scan of it answered after that:
    /// false once an attribute or a regular expression opened and does not close on the line, and nothing else is looked for then.
    /// </summary>
    protected (int At, CodeState State, bool Looks) Scan(string line, int from, CodeState state, bool looks, List<CodeToken> into)
    {
        var i = from;
        var marks = Rules.BlockComment;
        // Where the second of two divisions stands that were looked at as a regular expression: none is looked for before it, so
        // a line is still read a fixed number of times.
        var divided = from;

        while (i < line.Length)
        {
            // What the line above left open, or the string an expression stood in, goes on first.
            if (CommentDepth(state.Value) > 0)
            {
                (i, var inside) = Comment(line, i, i, CommentDepth(state.Value), into);
                state = In(state, inside);
                continue;
            }
            if (state.Value != StateNormal)
            {
                (i, state) = Text(line, i, i, state.Value, In(state, StateNormal), into);
                continue;
            }

            var c = line[i];

            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (state.Around is { } text)
            {
                var past = c == ExpressionClose && !state.Open.Contains(OpeningOf(c)) ? ExpressionEnd(line, i, text.Value) : i;
                if (past > i)
                {
                    Add(into, i, past - i, CodeTokenKind.Punctuation);
                    i = past;
                    state = text;
                    continue;
                }
                past = state.Open.Length == 0 ? ExpressionTail(line, i) : i;
                if (past > i)
                {
                    Add(into, i, past - i, CodeTokenKind.String);
                    i = past;
                    continue;
                }
                state = Bracketed(state, c);
            }
            else if (LeavesAt(line, i)) return (i, state, looks);

            // Comments first: everything else could be inside one.
            if (OpensLineComment(line, i))
            {
                var end = LineCommentEnd(line, i);
                Add(into, i, end - i, CodeTokenKind.Comment);
                i = end;
                continue;
            }
            if (marks is { } comment && StartsAt(line, i, comment.Open))
            {
                (i, var inside) = Comment(line, i, i + comment.Open.Length, 1, into);
                state = In(state, inside);
                continue;
            }

            // A regular expression is one literal, so the brackets and the quotes it is written with are its own.
            if (HasRegexLiterals && c == '/' && i >= divided && looks && AValueStartsAfter(line, into, into.Count - 1))
            {
                var close = RegexClose(line, i + 1);
                var end = close < 0 ? -1 : RegexEnd(line, close + 1);
                if (close < 0) looks = false;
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
                (i, state) = Text(line, i, opened.TextStart, opened.State, state, into);
                continue;
            }

            // Numbers: 42, 3.14, 0xFF, 1_000, 1e-9, 10f.
            var number = NumberEnd(line, i);
            if (number > i)
            {
                Add(into, i, number - i, CodeTokenKind.Number);
                i = number;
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
                if (i < line.Length) (i, state) = Text(line, i, i, StateText, state, into);
                continue;
            }

            var attribute = looks ? AttributeEnd(line, i) : i;
            if (attribute < 0) looks = false;
            if (attribute > i)
            {
                Add(into, i, attribute - i, CodeTokenKind.Attribute);
                i = attribute;
                continue;
            }

            Add(into, i, 1, Punctuation.Contains(c) ? CodeTokenKind.Punctuation : CodeTokenKind.Operator);
            i++;
        }

        return (i, state, looks);
    }

    /// <summary>
    /// The state the line after <paramref name="line"/> starts in, when this one ends in <paramref name="state"/>. A string that ends
    /// with its line takes what stands in it along, so an expression nobody closed costs its line and not the rest of the file.
    /// </summary>
    protected CodeState AfterLine(string line, CodeState state)
    {
        CodeState? ended = null;
        var text = state.Value != StateNormal && CommentDepth(state.Value) == 0 ? state : state.Around;
        while (text is not null)
        {
            if (!SpansLines(line, text.Value)) ended = text;
            text = text.Around;
        }
        return ended is null ? state : In(ended, StateNormal);
    }

    /// <summary><paramref name="state"/> with <paramref name="value"/> in the place of its own.</summary>
    internal static CodeState In(CodeState state, int value) =>
        state.Value == value ? state : state.Around is null ? value : state with { Value = value };

    /// <summary>Colours the string that opened at <paramref name="start"/>, whose text is read from <paramref name="from"/>, to where
    /// it closes, an expression opens in it or the line ends, and answers the state there. <paramref name="code"/> is the one of the
    /// code it stands in.</summary>
    private (int At, CodeState State) Text(string line, int start, int from, int value, CodeState code, List<CodeToken> into)
    {
        var expressions = HoldsAnother(code);
        while (StringStop(line, from, value, expressions) is { } stop)
        {
            if (stop.Kind == CodeStringStopKind.Closes)
            {
                Add(into, start, stop.Past - start, CodeTokenKind.String);
                return (stop.Past, code);
            }
            Add(into, start, stop.At - start, CodeTokenKind.String);
            if (stop.Kind == CodeStringStopKind.Opens)
            {
                Add(into, stop.At, stop.Past - stop.At, CodeTokenKind.Punctuation);
                return (stop.Past, new CodeState(StateNormal) { Around = In(code, value) });
            }
            Add(into, stop.At, stop.Past - stop.At, WordKind(line[stop.At..stop.Past], line, stop.Past));
            start = stop.Past;
            from = stop.Past;
        }
        Add(into, start, line.Length - start, CodeTokenKind.String);
        return (line.Length, In(code, value));
    }

    /// <summary>Whether an expression may open in a string of <paramref name="code"/>, by how many it stands in.</summary>
    private static bool HoldsAnother(CodeState code)
    {
        var depth = 0;
        for (var text = code.Around; text is not null; text = text.Around) depth++;
        return depth < MostNested;
    }

    /// <summary><paramref name="state"/> after the bracket <paramref name="c"/> of its expression, if it is one. Past
    /// <see cref="MostMarks"/> open they are not counted.</summary>
    private static CodeState Bracketed(CodeState state, char c)
    {
        if (c is '(' or '[' or '{') return state.Open.Length < MostMarks ? state with { Open = state.Open + c } : state;
        var last = c is ')' or ']' or '}' ? state.Open.LastIndexOf(OpeningOf(c)) : -1;
        return last < 0 ? state : state with { Open = state.Open[..last] };
    }

    private static char OpeningOf(char close) => close == ')' ? '(' : close == ']' ? '[' : '{';

    /// <summary>Colours the comment that opened at <paramref name="start"/> and is read from <paramref name="from"/>,
    /// <paramref name="depth"/> comments deep there, to its end or the line's.</summary>
    private (int At, int State) Comment(string line, int start, int from, int depth, List<CodeToken> into)
    {
        var i = from;
        var (open, close) = Rules.BlockComment ?? ("", "");
        while (close.Length > 0 && i + close.Length <= line.Length)
        {
            if (StartsAt(line, i, close))
            {
                i += close.Length;
                depth--;
                if (depth > 0) continue;
                Add(into, start, i - start, CodeTokenKind.Comment);
                return (i, StateNormal);
            }
            if (NestsBlockComments && StartsAt(line, i, open))
            {
                i += open.Length;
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
    /// The string that opens at <paramref name="index"/>, or null when none does. A string's PREFIX belongs to it (C#'s <c>$</c>, Rust's
    /// <c>br#</c>), and it is read AT the prefix. Read from the quote looking back, a $ right after an operator had already joined that
    /// operator's token (<c>x=>$"…"</c>), and the two tokens drew it twice.
    /// </summary>
    protected virtual CodeStringStart? StringAt(string line, int index)
    {
        if (line[index] == '"') return new CodeStringStart(index + 1, StateQuoted);
        return line[index] == '\'' ? new CodeStringStart(index + 1, StateSingleQuoted) : null;
    }

    /// <summary>Where the string a line is inside, by its <paramref name="state"/>, stops when it is read from <paramref name="from"/>:
    /// at what closes it, at an expression that opens in it or at a name, or null when it goes on past the line. With
    /// <paramref name="expressions"/> false what would open one is text, and so is a name.</summary>
    protected virtual CodeStringStop? StringStop(string line, int from, int state, bool expressions) =>
        state == StateText ? null : ScanQuoted(line, from, state == StateSingleQuoted ? '\'' : '"', state, expressions);

    /// <summary>Where what opens an expression at <paramref name="index"/>, in a string in <paramref name="state"/>, ends
    /// (<c>${</c>), or <paramref name="index"/> when nothing does there.</summary>
    protected virtual int ExpressionStart(string line, int index, int state) => index;

    /// <summary>Where the name that stands at <paramref name="index"/>, in a string in <paramref name="state"/>, ends
    /// (<c>$name</c>), or <paramref name="index"/> when none does. It is coloured as <see cref="WordKind"/> says.</summary>
    protected virtual int NameEnd(string line, int index, int state) => index;

    /// <summary>What is no text at <paramref name="index"/> in a string in <paramref name="state"/>: an expression that opens
    /// (<see cref="ExpressionStart"/>) or a name (<see cref="NameEnd"/>). Null when it is text.</summary>
    protected CodeStringStop? HeldAt(string line, int index, int state)
    {
        var past = ExpressionStart(line, index, state);
        if (past > index) return new CodeStringStop(index, past, CodeStringStopKind.Opens);
        past = NameEnd(line, index, state);
        return past > index ? new CodeStringStop(index, past, CodeStringStopKind.Names) : null;
    }

    /// <summary>The bracket that closes an expression in a string.</summary>
    protected virtual char ExpressionClose => '}';

    /// <summary>Where the bracket at <paramref name="index"/> that closes an expression ends, in a string in <paramref name="state"/>,
    /// or <paramref name="index"/> when that string takes more of them.</summary>
    protected virtual int ExpressionEnd(string line, int index, int state) => index + 1;

    /// <summary>Where what follows an expression before it closes ends, and is no code: C#'s format, <c>{total:N2}</c>. It is
    /// <paramref name="index"/> when it does not start there.</summary>
    protected virtual int ExpressionTail(string line, int index) => index;

    /// <summary>Whether a string in <paramref name="state"/> goes on into the next line when <paramref name="line"/> does
    /// not close it. Any other ends with its line.</summary>
    protected virtual bool SpansLines(string line, int state) => state == StateMultilineString || state >= StateRawString;

    /// <summary>Whether what stands at <paramref name="index"/> belongs to another language, and the scan stops there
    /// (PHP's closing tag).</summary>
    protected virtual bool LeavesAt(string line, int index) => false;

    /// <summary>Whether what follows the word from <paramref name="start"/> to <paramref name="end"/> is a text, and no code: what a
    /// directive says, as the title of a C# region is. It runs to the end of the line, unless the language ends it before that
    /// (<see cref="StringStop"/>) or takes it on into the next (<see cref="SpansLines"/>), in <see cref="StateText"/>.</summary>
    protected virtual bool TextFollows(string line, int start, int end) => false;

    /// <summary>Whether a comment that runs to the end of the line opens at <paramref name="index"/>.</summary>
    protected virtual bool OpensLineComment(string line, int index) => Rules.LineComment is { } mark && StartsAt(line, index, mark);

    /// <summary>Where the line comment that opens at <paramref name="index"/> ends.</summary>
    protected virtual int LineCommentEnd(string line, int index) => line.Length;

    /// <summary>Where the number that starts at <paramref name="index"/> ends, or <paramref name="index"/> when none starts
    /// there. A language whose words start with a digit too says so here.</summary>
    protected virtual int NumberEnd(string line, int index) => char.IsDigit(line[index]) ? ScanNumber(line, index) : index;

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
    protected int BracketsEnd(string line, int index)
    {
        var opened = 0;
        for (var i = index; i < line.Length; i++)
        {
            var literal = LiteralEnd(line, i);
            if (literal > i) i = literal - 1;
            else if (line[i] == '[') opened++;
            else if (line[i] == ']' && --opened == 0) return i + 1;
        }
        return -1;
    }

    /// <summary>What a bare word means here. Overridable for a language with its own habits.</summary>
    protected virtual CodeTokenKind WordKind(string word, string line, int afterIndex)
    {
        // A variable that carries its mark is no word of the language, whatever it is called.
        if (word[0] == '$') return CodeTokenKind.Plain;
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

    /// <summary>Adds a token, and joins it to the last one when they are one run of one kind.</summary>
    protected static void Add(List<CodeToken> into, int start, int length, CodeTokenKind kind) => CodeTokenLayer.Add(into, start, length, kind);

    /// <summary>Where a string closed by <paramref name="quote"/> stops, a backslash escaping what follows it
    /// (<see cref="StringStop"/>).</summary>
    protected CodeStringStop? ScanQuoted(string line, int from, char quote, int state, bool expressions)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\') { i++; continue; }
            if (line[i] == quote) return new CodeStringStop(i, i + 1, CodeStringStopKind.Closes);
            if (expressions && HeldAt(line, i, state) is { } held) return held;
        }
        return null;
    }

    /// <summary>The first expression or name from <paramref name="from"/> in a string no mark in the line closes, a backslash escaping
    /// what follows it (<see cref="StringStop"/>).</summary>
    protected CodeStringStop? ScanHeld(string line, int from, int state)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (HeldAt(line, i, state) is { } held) return held;
            if (line[i] == '\\') i++;
        }
        return null;
    }

    /// <summary>Where the string or the character that opens at <paramref name="index"/> ends, its expressions read as text,
    /// <paramref name="index"/> when none opens there, and the line's end when the line does not close it.</summary>
    internal int LiteralEnd(string line, int index)
    {
        if (StringAt(line, index) is not { } text) return index;
        return StringStop(line, text.TextStart, text.State, false)?.Past ?? line.Length;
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

    /// <summary>Whether <paramref name="mark"/> stands at <paramref name="index"/>.</summary>
    protected static bool StartsAt(string line, int index, string mark)
    {
        if (index + mark.Length > line.Length) return false;
        for (var i = 0; i < mark.Length; i++)
            if (line[index + i] != mark[i]) return false;
        return true;
    }

    /// <summary>Whether <paramref name="times"/> of <paramref name="mark"/> run from <paramref name="index"/>, whatever follows
    /// them: the three quotes of a text block, the hashes a string closes with.</summary>
    protected static bool Repeats(string line, int index, char mark, int times) => CountOf(line, index, mark, times) == times;

    /// <summary>Where a raw string of <paramref name="quotes"/> quotes stops (<see cref="StringStop"/>). A shorter run of quotes is part
    /// of its text, and a longer one closes it whole.</summary>
    protected CodeStringStop? ScanRaw(string line, int from, int quotes, int state, bool expressions)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '"')
            {
                var run = QuotesAt(line, i);
                if (run >= quotes) return new CodeStringStop(i, i + run, CodeStringStopKind.Closes);
                i += run - 1;
                continue;
            }
            if (expressions && HeldAt(line, i, state) is { } held) return held;
        }
        return null;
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
    protected static int PastSpace(string line, int index) => CodeLineScan.PastSpace(line, index);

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
