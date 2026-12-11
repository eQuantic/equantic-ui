namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// Reads TypeScript into tokens, and nothing else: whitespace and comments are dropped, a string, a
/// template literal (its holes included) and a regular expression are each ONE token, so a
/// <c>//</c> inside a string or a quote inside a regex never starts a comment or a string of its own.
/// It is a lexer and not a parser on purpose: the measure needs where each line of code starts and
/// what its words are, and a tokenizer that stops at an unterminated string or template says so
/// instead of reading on.
/// <para>
/// A <c>/</c> opens a regular expression after an operator, an opening bracket, a comma or one of
/// the keywords that take an expression, and divides after a name, a number or a closing bracket.
/// </para>
/// </summary>
public sealed class TypeScriptLexer(string source, string name)
{
    private static readonly string[] Operators =
    [
        "...", "===", "!==", "**=", "<<=", ">>=", ">>>", "&&=", "||=", "??=",
        "=>", "==", "!=", "<=", ">=", "&&", "||", "??", "?.", "++", "--", "+=", "-=", "*=", "/=", "%=",
        "&=", "|=", "^=", "<<", ">>", "**",
    ];

    /// <summary>The keywords after which a <c>/</c> starts a regular expression and does not divide.</summary>
    private static readonly HashSet<string> BeforeAnExpression = new(StringComparer.Ordinal)
    {
        "return", "typeof", "case", "in", "of", "delete", "void", "throw", "new", "else", "do", "yield", "await",
    };

    private int _at;
    private int _line = 1;

    public IReadOnlyList<TypeScriptToken> Tokenize()
    {
        var tokens = new List<TypeScriptToken>();
        while (SkipTrivia())
        {
            var start = _at;
            var line = _line;
            var kind = ReadToken(tokens.Count == 0 ? null : tokens[^1]);
            tokens.Add(new TypeScriptToken(source[start.._at], line, kind));
        }

        return tokens;
    }

    /// <summary>Moves past whitespace and comments. False at the end of the file.</summary>
    private bool SkipTrivia()
    {
        while (_at < source.Length)
        {
            var c = source[_at];
            if (c == '\n') { _line++; _at++; }
            else if (char.IsWhiteSpace(c)) _at++;
            else if (c == '/' && Next(1) == '/')
                while (_at < source.Length && source[_at] != '\n') _at++;
            else if (c == '/' && Next(1) == '*')
            {
                var end = source.IndexOf("*/", _at + 2, StringComparison.Ordinal);
                if (end < 0) throw Unterminated("comment");
                Advance(end + 2);
            }
            else return true;
        }

        return false;
    }

    private TypeScriptTokenKind ReadToken(TypeScriptToken? previous)
    {
        var c = source[_at];
        if (char.IsLetter(c) || c == '_' || c == '$' || c == '#')
        {
            _at++;
            while (_at < source.Length && (char.IsLetterOrDigit(source[_at]) || source[_at] is '_' or '$')) _at++;
            return TypeScriptTokenKind.Identifier;
        }

        if (char.IsDigit(c))
        {
            _at++;
            while (_at < source.Length && (char.IsLetterOrDigit(source[_at]) || source[_at] is '.' or '_')) _at++;
            return TypeScriptTokenKind.Number;
        }

        if (c is '\'' or '"') { ReadString(c); return TypeScriptTokenKind.String; }
        if (c == '`') { _at++; ReadTemplateBody(); return TypeScriptTokenKind.Template; }

        if (c == '/' && StartsRegex(previous) && TryReadRegex()) return TypeScriptTokenKind.Regex;

        foreach (var op in Operators)
            if (string.CompareOrdinal(source, _at, op, 0, op.Length) == 0)
            {
                _at += op.Length;
                return TypeScriptTokenKind.Punctuation;
            }

        _at++;
        return TypeScriptTokenKind.Punctuation;
    }

    private static bool StartsRegex(TypeScriptToken? previous) => previous switch
    {
        null => true,
        { Kind: TypeScriptTokenKind.Identifier } word => BeforeAnExpression.Contains(word.Text),
        { Kind: TypeScriptTokenKind.Punctuation } punctuation =>
            punctuation.Text is not (")" or "]" or "}" or "++" or "--"),
        _ => false,
    };

    private void ReadString(char quote)
    {
        _at++;
        while (_at < source.Length && source[_at] != quote)
        {
            if (source[_at] == '\n') throw Unterminated("string");
            _at += source[_at] == '\\' ? 2 : 1;
        }

        if (_at >= source.Length) throw Unterminated("string");
        _at++;
    }

    /// <summary>Reads up to and past the closing backtick; a <c>${…}</c> hole is read as code, so a backtick inside it nests.</summary>
    private void ReadTemplateBody()
    {
        while (_at < source.Length)
        {
            var c = source[_at];
            if (c == '`') { _at++; return; }
            if (c == '\\') { Advance(_at + 2); continue; }
            if (c == '$' && Next(1) == '{')
            {
                _at += 2;
                ReadHole();
                continue;
            }

            if (c == '\n') _line++;
            _at++;
        }

        throw Unterminated("template literal");
    }

    /// <summary>Reads a <c>${…}</c> hole as code, token by token, so a regular expression or a string inside it is read as one.</summary>
    private void ReadHole()
    {
        var depth = 1;
        var previous = new TypeScriptToken("{", _line, TypeScriptTokenKind.Punctuation);
        while (SkipTrivia())
        {
            var start = _at;
            var kind = ReadToken(previous);
            previous = new TypeScriptToken(source[start.._at], _line, kind);
            if (previous.Text == "{") depth++;
            else if (previous.Text == "}" && --depth == 0) return;
        }

        throw Unterminated("template hole");
    }

    /// <summary>A regular expression on one line, class brackets and escapes honoured; false (and nothing consumed) when the line does not close one.</summary>
    private bool TryReadRegex()
    {
        var i = _at + 1;
        var inClass = false;
        while (i < source.Length && source[i] != '\n')
        {
            var c = source[i];
            if (c == '\\') { i += 2; continue; }
            if (c == '[') inClass = true;
            else if (c == ']') inClass = false;
            else if (c == '/' && !inClass)
            {
                i++;
                while (i < source.Length && char.IsLetter(source[i])) i++;
                _at = i;
                return true;
            }

            i++;
        }

        return false;
    }

    private char Next(int ahead) => _at + ahead < source.Length ? source[_at + ahead] : '\0';

    private void Advance(int to)
    {
        for (; _at < to && _at < source.Length; _at++)
            if (source[_at] == '\n') _line++;
    }

    private InvalidOperationException Unterminated(string what) =>
        new($"{name}:{_line}: an unterminated {what}, so the lexer lost its place");
}
