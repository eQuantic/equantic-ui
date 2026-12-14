namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// The lines of code of a TypeScript file. What it leaves out: whitespace, comments, and an
/// <c>import</c> declaration (everything from the keyword through its module string). What it
/// normalizes: a name the file declares as a <c>const</c>, <c>let</c> or <c>var</c> (a destructured
/// one included), a <c>catch</c> binding, or a parameter of a function, method or arrow function,
/// becomes a <see cref="CodeToken.IsLocal"/> token, wherever it is written but after a <c>.</c>.
/// <para>
/// What it does not normalize: any other identifier, a string, a number, a property, a type. A
/// parameter whose function declares a return type of an object literal keeps its name too. The
/// rule is deliberately plain, so that two windows are the same when a reader would call them the
/// same code with the locals' names changed, and not when they merely look alike.
/// </para>
/// </summary>
public sealed class TypeScriptCodeLines(string name) : ICodeLines
{
    private static readonly HashSet<string> Declarations = new(StringComparer.Ordinal) { "const", "let", "var" };

    private static readonly HashSet<string> Modifiers = new(StringComparer.Ordinal)
    {
        "public", "private", "protected", "readonly", "override", "async",
    };

    /// <summary>Words that precede a parenthesis without that parenthesis being a parameter list.</summary>
    private static readonly HashSet<string> NotAFunction = new(StringComparer.Ordinal)
    {
        "if", "for", "while", "switch", "catch", "with", "return", "typeof", "await", "yield", "in", "of",
        "new", "delete", "void", "throw", "case", "else", "do",
    };

    /// <summary>Words that follow a declaration keyword without being what it declares.</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "enum", "function", "class", "interface", "type", "namespace", "abstract", "async", "declare",
    };

    public IReadOnlyList<CodeLine> Read(string source)
    {
        var tokens = new TypeScriptLexer(source, name).Tokenize();
        var locals = Locals(tokens);

        var lines = new List<CodeLine>();
        var current = new List<CodeToken>();
        var currentNumber = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (IsImport(tokens, i))
            {
                i = EndOfImport(tokens, i);
                continue;
            }

            if (token.Line != currentNumber)
            {
                if (current.Count > 0) lines.Add(new CodeLine(currentNumber, current));
                current = [];
                currentNumber = token.Line;
            }

            var isLocal = token.Kind == TypeScriptTokenKind.Identifier
                && locals.Contains(token.Text)
                && (i == 0 || tokens[i - 1].Text is not ("." or "?."));
            current.Add(new CodeToken(token.Text, isLocal));
        }

        if (current.Count > 0) lines.Add(new CodeLine(currentNumber, current));
        return lines;
    }

    private static bool IsImport(IReadOnlyList<TypeScriptToken> tokens, int i) =>
        tokens[i] is { Text: "import", Kind: TypeScriptTokenKind.Identifier }
        && (i == 0 || tokens[i - 1].Text != ".")
        && i + 1 < tokens.Count && tokens[i + 1].Text is not ("(" or ".");

    /// <summary>The index of the last token of the declaration: its module string, and the semicolon after it.</summary>
    private static int EndOfImport(IReadOnlyList<TypeScriptToken> tokens, int from)
    {
        var i = from;
        while (i < tokens.Count && tokens[i].Kind != TypeScriptTokenKind.String) i++;
        return i + 1 < tokens.Count && tokens[i + 1].Text == ";" ? i + 1 : i;
    }

    private static HashSet<string> Locals(IReadOnlyList<TypeScriptToken> tokens)
    {
        var locals = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.Kind == TypeScriptTokenKind.Identifier && Declarations.Contains(token.Text) && i + 1 < tokens.Count)
                Bind(tokens, i + 1, locals);
            else if (token.Text == "catch" && i + 2 < tokens.Count && tokens[i + 1].Text == "(")
                Bind(tokens, i + 2, locals);
            else if (token.Text == "=>" && i > 0)
            {
                if (tokens[i - 1].Kind == TypeScriptTokenKind.Identifier) Bind(tokens, i - 1, locals);
                else if (tokens[i - 1].Text == ")") Parameters(tokens, OpeningOf(tokens, i - 1), locals);
            }
            else if (token.Text == "(" && i > 0 && IsDeclarationOfAFunction(tokens, i))
                Parameters(tokens, i, locals);
        }

        return locals;
    }

    /// <summary>Whether the parenthesis opens a parameter list: a name or <c>function</c> before it, a body or a return type after it.</summary>
    private static bool IsDeclarationOfAFunction(IReadOnlyList<TypeScriptToken> tokens, int open)
    {
        var before = tokens[open - 1];
        if (before.Kind != TypeScriptTokenKind.Identifier || NotAFunction.Contains(before.Text)) return false;
        var close = ClosingOf(tokens, open);
        if (close < 0 || close + 1 >= tokens.Count) return false;
        var after = tokens[close + 1].Text;
        if (after == "{") return true;
        if (after != ":") return false;

        var depth = 0;
        for (var i = close + 2; i < tokens.Count; i++)
            switch (tokens[i].Text)
            {
                case "{" when depth == 0: return i > close + 2;
                case "(" or "[" or "<": depth++; break;
                case ")" or "]" or ">": depth--; if (depth < 0) return false; break;
                case ";" or "," or "=" when depth == 0: return false;
            }

        return false;
    }

    /// <summary>Binds the names of the parameter list that opens at <paramref name="open"/>: the first name of each comma-separated part.</summary>
    private static void Parameters(IReadOnlyList<TypeScriptToken> tokens, int open, HashSet<string> locals)
    {
        if (open < 0) return;
        var close = ClosingOf(tokens, open);
        if (close < 0) return;
        var depth = 0;
        var partStart = open + 1;
        for (var i = open + 1; i <= close; i++)
        {
            var text = tokens[i].Text;
            if (i == close || (text == "," && depth == 0))
            {
                var first = partStart;
                while (first < i && (tokens[first].Text == "..." || Modifiers.Contains(tokens[first].Text))) first++;
                if (first < i) Bind(tokens, first, locals);
                partStart = i + 1;
            }
            else if (text is "(" or "[" or "{" or "<") depth++;
            else if (text is ")" or "]" or "}" or ">") depth--;
        }
    }

    /// <summary>Binds what the token at <paramref name="at"/> names: an identifier, or the names inside a <c>{…}</c> or <c>[…]</c> pattern.</summary>
    private static void Bind(IReadOnlyList<TypeScriptToken> tokens, int at, HashSet<string> locals)
    {
        var token = tokens[at];
        if (token.Kind == TypeScriptTokenKind.Identifier)
        {
            if (!Reserved.Contains(token.Text)) locals.Add(token.Text);
            return;
        }

        if (token.Text is not ("{" or "[")) return;
        var depth = 0;
        for (var i = at; i < tokens.Count; i++)
        {
            var text = tokens[i].Text;
            if (text is "{" or "[" or "(") depth++;
            else if (text is "}" or "]" or ")")
            {
                if (--depth == 0) return;
            }
            else if (tokens[i].Kind == TypeScriptTokenKind.Identifier && i + 1 < tokens.Count
                && tokens[i + 1].Text is "," or "}" or "]" or "=" && tokens[i - 1].Text != ".")
                locals.Add(text);
        }
    }

    private static int ClosingOf(IReadOnlyList<TypeScriptToken> tokens, int open)
    {
        var depth = 0;
        for (var i = open; i < tokens.Count; i++)
        {
            if (tokens[i].Text == "(") depth++;
            else if (tokens[i].Text == ")" && --depth == 0) return i;
        }

        return -1;
    }

    private static int OpeningOf(IReadOnlyList<TypeScriptToken> tokens, int close)
    {
        var depth = 0;
        for (var i = close; i >= 0; i--)
        {
            if (tokens[i].Text == ")") depth++;
            else if (tokens[i].Text == "(" && --depth == 0) return i;
        }

        return -1;
    }
}
