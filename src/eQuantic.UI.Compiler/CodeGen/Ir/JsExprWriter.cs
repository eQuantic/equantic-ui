using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Compiler.CodeGen.Ir;

/// <summary>
/// The single writer of JavaScript expressions. Every parenthesis in migrated output is decided
/// here, from precedence and associativity — never by a strategy guessing in an interpolated
/// string, which is how a defensive <c>(…)</c> ended up around output that never needed one and
/// how <c>f ?? g &amp;&amp; g</c> shipped as a SyntaxError.
/// <para>
/// Every piece it writes carries the marks of the statements inside it, which only an arrow's block
/// has, so a statement that holds a lambda can map each line of the lambda's block (#384).
/// </para>
/// </summary>
public static class JsExprWriter
{
    /// <summary>The expression standing alone — no surrounding operator, so nothing to protect it from.</summary>
    public static string Write(JsExpr expr) => Write(expr, JsPrecedence.Opaque, parentOperator: null).Text;

    /// <summary>
    /// The expression placed where it must bind at least as tightly as <paramref name="required"/>.
    /// <see cref="JsPrecedence.Call"/> is the receiver position: <c>(a + b).toFixed()</c> needs the
    /// parentheses that <c>a.toFixed()</c> does not.
    /// </summary>
    public static string WriteIn(JsExpr expr, JsPrecedence required) => Write(expr, required, null).Text;

    /// <summary>The expression standing alone, with the marks of every statement of an arrow's block
    /// in it, counted from the start of its text: what the statement writer places (#384).</summary>
    internal static JsWritten Written(JsExpr expr) => Write(expr, JsPrecedence.Opaque, null);

    private static JsWritten Write(JsExpr expr, JsPrecedence required, string? parentOperator)
    {
        // The author's parentheses. Where the surroundings are unknown (text handed to an
        // unmigrated consumer) or the inside is (opaque text), they stay exactly as written; where
        // the writer can see both, they are re-derived like any other — which is how a redundant
        // pair disappears and a needed pair is put back.
        if (expr is JsGroup group)
        {
            // A self-delimiting inside (a name, a member chain, a call, a string) reads the same in
            // every position, so its parentheses go even at the string seam. A number keeps them:
            // `(1).toString()` parses, `1.toString()` does not.
            var selfDelimiting = group.Inner.Precedence >= JsPrecedence.Call
                                 && group.Inner is not JsLiteral { IsNumeric: true };
            if (selfDelimiting) return Write(group.Inner, required, parentOperator);

            var keep = required == JsPrecedence.Opaque || group.Inner.Precedence == JsPrecedence.Opaque;
            return keep ? Parenthesized(Written(group.Inner)) : Write(group.Inner, required, parentOperator);
        }

        var written = Render(expr);

        // Text of unknown shape governs itself: it carries whatever parentheses the string world
        // gave it, and adding more would change output that is not ours to change yet.
        if (expr.Precedence == JsPrecedence.Opaque) return written;

        var mixes = parentOperator is not null && expr is JsBinary inner
                    && JsOperators.ForbiddenMix(parentOperator, inner.Operator);

        return expr.Precedence < required || mixes ? Parenthesized(written) : written;
    }

    private static JsWritten Parenthesized(JsWritten inner) =>
        inner.Carries ? new JsWrittenBuilder().Add("(").Add(inner).Add(")").Done() : JsWritten.Of($"({inner.Text})");

    private static JsWritten Render(JsExpr expr) => expr switch
    {
        JsOpaque opaque => JsWritten.Of(opaque.Text),
        JsIdentifier identifier => JsWritten.Of(identifier.Name),
        JsLiteral literal => JsWritten.Of(literal.Text),
        JsMember member => new JsWrittenBuilder().Add(Receiver(member.Target)).Add("." + member.Name).Done(),
        JsIndex index => new JsWrittenBuilder().Add(Receiver(index.Target)).Add("[")
            .Add(Written(index.IndexExpression)).Add("]").Done(),
        JsCall call => new JsWrittenBuilder().Add(Receiver(call.Target)).Add("(")
            .AddJoined(", ", call.Arguments.Select(Argument)).Add(")").Done(),
        JsArray array => new JsWrittenBuilder().Add("[").AddJoined(", ", array.Elements.Select(Argument)).Add("]").Done(),
        JsNew creation => new JsWrittenBuilder().Add("new ").Add(Constructed(creation.Target)).Add("(")
            .AddJoined(", ", creation.Arguments.Select(Argument)).Add(")").Done(),
        JsObject literal => literal.Properties.Count == 0
            ? JsWritten.Of("{}")
            : new JsWrittenBuilder().Add("{ ").AddJoined(", ", literal.Properties.Select(Property)).Add(" }").Done(),
        JsSpread spread => new JsWrittenBuilder().Add("...").Add(Write(spread.Operand, JsPrecedence.Assignment, null)).Done(),
        JsTemplate template => RenderTemplate(template),
        JsArrow arrow => RenderArrow(arrow),
        JsArrowBlock arrow => RenderArrowBlock(arrow),
        JsBinary binary => RenderBinary(binary),
        JsUnary unary => RenderUnary(unary),
        JsConditional conditional => RenderConditional(conditional),
        _ => throw new InvalidOperationException($"No writer for IR node {expr.GetType().Name}."),
    };

    private static string ArrowHead(bool isAsync, string parameters, string returns = "") => $"{(isAsync ? "async " : "")}({parameters}){returns} => ";

    private static JsWritten RenderArrow(JsArrow arrow)
    {
        // An object literal as the body needs its own parentheses: `=> { a: 1 }` is a BLOCK with
        // a label in it, and the arrow returns undefined — the shape `Select(s => new { … })`
        // used to ship.
        var body = Write(arrow.Body, JsPrecedence.Assignment, null);
        return new JsWrittenBuilder().Add(ArrowHead(arrow.IsAsync, arrow.Parameters))
            .Add(body.Text.StartsWith('{') ? Parenthesized(body) : body).Done();
    }

    /// <summary>A block, laid out once for each arrow however many times a text seam writes it:
    /// it depends on nothing but the arrow, which holds its layout and depth.</summary>
    private static readonly ConditionalWeakTable<JsArrowBlock, JsWritten> LaidOut = new();

    /// <summary>
    /// The arrow's head and its block, laid out as the lambda's place in the C# laid it out, its
    /// statements carrying their marks out with it. Where the block closes on a line of its own,
    /// the statement around the arrow takes that line back (<see cref="JsWritten.Resumes"/>).
    /// </summary>
    private static JsWritten RenderArrowBlock(JsArrowBlock arrow)
    {
        var block = LaidOut.GetValue(arrow, laid => JsStatementWriter.Written(laid.Block, laid.Layout, laid.Depth));
        var text = new JsWrittenBuilder()
            .Add(arrow.HasItsOwnThis
                ? $"{(arrow.IsAsync ? "async " : "")}function ({arrow.Parameters}) "
                : ArrowHead(arrow.IsAsync, arrow.Parameters, arrow.Returns))
            .Add(block);
        return (block.Text.Contains('\n') ? text.Resume() : text).Done();
    }

    /// <summary>A hole is its part's index, of any number of digits: a call of eleven arguments has a
    /// <c>{10}</c>, which a single digit left in the text as code.</summary>
    private static readonly Regex Hole = new(@"\{(\d+)\}", RegexOptions.Compiled);

    /// <summary>The holes of a template's text, which are CODE: a string the text holds may spell one
    /// (<c>s is "{0}"</c> compares with that text) and is left as it is (<see cref="CodeOf"/>).</summary>
    private static MatchCollection HolesOf(string text) => Hole.Matches(CodeOf(text));

    /// <summary>
    /// Single evaluation, decided here and nowhere else. A part the template mentions more than
    /// once is bound to a parameter of an arrow and passed exactly once — unless it is a literal, or a
    /// plain name that nothing can reassign between its reads, in which case it is inlined. A lambda
    /// among the parts can, since the template may call it anywhere, and so can a part that runs code
    /// where it stands between the first read and the last:
    /// <c>xs.Average(x => { xs = new[] { 1 }; return x; })</c> divided the first array's total by the
    /// second array's length. Once
    /// any part is bound, every earlier part that is not <see cref="IsFixed">fixed</see> is bound
    /// too, so the arguments are still evaluated in the order C# evaluates them (receiver first,
    /// then each argument). The fill is ONE pass — a part's text is never scanned for holes of its
    /// own.
    /// <para>
    /// A part whose hole sits inside a function the template itself defines is bound the same way,
    /// however many times it is mentioned: there it ran once per call of that function, where C#
    /// evaluated it once, before the call it is an argument of (<see cref="InsideAFunction"/>, #657).
    /// A plain name too: read again on each call, it is whatever the function's earlier calls left in
    /// it, where C# read it once (a selector that reassigns its own variable). Only what is
    /// <see cref="IsFixed">fixed</see> stays where it is, a lambda written in place among it, and so
    /// does a part that reads a name the template's own function declares, which only exists in there:
    /// <c>(($v, _provider) => {0})(…)</c> hands its <c>{0}</c> the <c>$v</c> it converts
    /// (<see cref="DeclaredBy"/>).
    /// </para>
    /// </summary>
    private static JsWritten RenderTemplate(JsTemplate template)
    {
        var filled = Fill(template);
        if (filled.Kept.Count == 0) return filled.Body;
        // Bare in TypeScript too: a strict tsc types an arrow called where it is written from the
        // arguments it is called with, so `$0` keeps the receiver's type and a callback the template
        // hands it is typed from there. Annotated `any`, the receiver lost its type, and the template's
        // own callbacks fell to TS7006 (Copilot's third review of #661).
        var names = string.Join(", ", filled.Kept.Select(kept => kept.Name));
        // A part left inline that suspends runs inside this arrow, so the arrow is async and the template
        // awaits it (Awaited). Binding the part instead would run it before the template: a `??=`'s value
        // would run when nothing is written, and a compound would read its target after the await.
        return new JsWrittenBuilder().Add(filled.Suspends ? "(await (async " : "(").Add($"({names}) => ").Add(filled.Suspends ? "[" : "")
            .Add(filled.Body).Add(filled.Suspends ? "])(" : ")(")
            .AddJoined(", ", filled.Kept.Select(kept => Written(kept.Part))).Add(filled.Suspends ? "))[0]" : ")").Done();
    }

    /// <summary>
    /// An expression that stands as a statement of its own. A template that keeps a part keeps it in a constant of a block,
    /// <c>{ const $0 = this._last; ($0[c] = …); }</c>, where an expression needs the function <see cref="RenderTemplate"/>
    /// writes around it: nothing reads what the statement answers, and a loop over an array made one function and called it for
    /// each element (#3249). The constants are made in the order the arguments were evaluated in, and a part that suspends
    /// does so where it stands.
    /// </summary>
    internal static JsWritten Statement(JsExpr expression)
    {
        var bare = expression;
        while (bare is JsGroup group) bare = group.Inner;
        if (bare is not JsTemplate template || Fill(template) is not { Kept.Count: > 0 } filled)
            return new JsWrittenBuilder().Add(Written(expression)).Add(";").Done();
        // A constant is in scope in its own value, where a function's parameter is not in its argument: a part with a template
        // of its own in it has that one's `$0`, so the block takes names none of its parts has.
        var taken = filled.Kept.SelectMany(kept => KeptName.Matches(CodeOf(Written(kept.Part).Text))).Select(match => match.Value).ToHashSet();
        if (filled.Kept.Any(kept => taken.Contains(kept.Name))) filled = Fill(template, taken);
        return new JsWrittenBuilder().Add("{ const ")
            .AddJoined(", ", filled.Kept.Select(kept => new JsWrittenBuilder().Add($"{kept.Name} = ").Add(Argument(kept.Part)).Done()))
            .Add("; ").Add(filled.Body).Add("; }").Done();
    }

    private static readonly Regex KeptName = new(@"(?<![\w$])\$+\d+(?![\w$])", RegexOptions.Compiled);

    /// <summary>A template with its parts in it: what its text became, each part it keeps under the name it is kept by, in the
    /// order C# evaluates them, and whether a part left in the text suspends the function around it.</summary>
    private readonly record struct Filled(JsWritten Body, IReadOnlyList<(string Name, JsExpr Part)> Kept, bool Suspends);

    /// <param name="template">The template.</param>
    /// <param name="taken">Names no part is to be kept by, beside the ones the text declares.</param>
    private static Filled Fill(JsTemplate template, IReadOnlySet<string>? taken = null)
    {
        var parts = template.Parts;
        var holes = HolesOf(template.Text);
        var uses = new int[parts.Count];
        var deferred = new bool[parts.Count];
        var inside = InsideAFunction(template.Text, holes);
        var declared = DeclaredBy(template.Text);
        for (var at = 0; at < holes.Count; at++)
        {
            var index = int.Parse(holes[at].Groups[1].Value);
            uses[index]++;
            deferred[index] |= inside[at];
        }

        var bound = new bool[parts.Count];
        for (var i = 0; i < parts.Count; i++)
            bound[i] = (uses[i] > 1 || template.PartsFirst && !IsFunctionLiteral(parts[i])) && !IsInlinable(parts[i])
                || deferred[i] && !IsFixed(parts[i]) && !Reads(parts[i], declared);
        // A plain name read twice, once the parts that run first are known.
        for (var i = 0; i < parts.Count; i++)
            bound[i] |= uses[i] > 1 && !IsFixed(parts[i]) && Reassignable(i, parts, holes, bound);
        var last = Array.LastIndexOf(bound, true);
        // A bound part runs FIRST, as the arrow's argument, and a name left inline is read later,
        // in the body, after whatever that part did. C# had read the name before it: a key whose
        // call reassigns the receiver's variable (`d.TryGetValue(Swap(), out var v)`) looked the key
        // up in the dictionary it had swapped in. So an earlier name is bound too, and only what
        // nothing can reassign stays inline.
        for (var i = 0; i < last; i++)
            bound[i] |= !IsFixed(parts[i]);

        // …and a part left INLINE runs where its hole is, after every bound one — so the inline
        // parts must meet their holes in the order C# evaluates them wherever an effect is on
        // either side of the swap: two effects would run in the other order, and a name would be
        // read on the other side of a call that reassigns it. Two names alone may swap, since
        // reading one cannot change the other. A template that fills its slots out of argument
        // order (a named argument placed in another parameter's hole) binds every part that is
        // not fixed instead.
        var inlineOrder = holes
            .Select(match => int.Parse(match.Groups[1].Value))
            .Where(index => !bound[index] && !IsFixed(parts[index]))
            .ToList();
        var swapped = inlineOrder
            .SelectMany((earlier, at) => inlineOrder.Skip(at + 1).Select(later => (Earlier: earlier, Later: later)))
            .Any(pair => pair.Earlier > pair.Later
                && !(IsInlinable(parts[pair.Earlier]) && IsInlinable(parts[pair.Later])));
        if (swapped)
        {
            for (var i = 0; i < parts.Count; i++) bound[i] |= !IsFixed(parts[i]);
            last = Array.LastIndexOf(bound, true);
        }

        var named = Enumerable.Range(0, parts.Count).Select(i => Binding(i, taken is null ? declared : [.. declared, .. taken])).ToArray();
        var body = new JsWrittenBuilder();
        var from = 0;
        foreach (Match match in holes)
        {
            body.Add(template.Text[from..match.Index]);
            var index = int.Parse(match.Groups[1].Value);
            if (bound[index]) body.Add(named[index]);
            else body.Add(Write(parts[index], PositionOf(template.Text, match), null));
            from = match.Index + match.Length;
        }
        body.Add(template.Text[from..]);
        var kept = Enumerable.Range(0, parts.Count).Where(i => bound[i]).Select(i => (named[i], parts[i])).ToArray();
        var suspends = kept.Length > 0 && Enumerable.Range(0, parts.Count).Any(i => !bound[i] && Suspends(parts[i]));
        return new Filled(body.Done(), kept, suspends);
    }

    /// <summary>
    /// An <paramref name="arrow"/> called where it is written, whose body suspends: async, and awaited by
    /// the code around it, which is the only way a body keeps its place and its order in an expression.
    /// The arrow answers its value in an array, since an async function adopts a Promise it answers: a
    /// <c>Task</c> read from an array would come back as its result, waited for, where C# only reads it.
    /// </summary>
    internal static string Awaited(string arrow, string arguments) => $"(await (async {arrow})({arguments}))[0]";

    /// <summary>
    /// Whether a part suspends the function it is written in: an <c>await</c> of its own, read from what
    /// it writes since a part may hold spliced text. One in a string, or inside a function the part
    /// defines, suspends nothing here.
    /// </summary>
    internal static bool Suspends(JsExpr part)
    {
        var text = Write(part);
        if (!text.Contains("await", StringComparison.Ordinal)) return false;
        var code = Executable(text);
        var awaits = AwaitWord.Matches(code);
        return InsideAFunction(code, awaits).Any(inside => !inside);
    }

    /// <summary>The text with what no engine runs blanked in place: a string, and a template literal but
    /// for the expressions in its <c>${…}</c>, which run where they stand.</summary>
    private static string Executable(string text)
    {
        var kept = text.ToCharArray();
        var braces = 0;
        var holes = new Stack<int>();

        // Blanks a template literal's text from `from`, and answers where it stopped: its closing
        // backtick, or the brace of the next hole it opens.
        int LiteralText(int from)
        {
            var at = from + 1;
            for (; at < text.Length; at++)
            {
                if (text[at] == '\\')
                {
                    at++;
                }
                else if (text[at] == '`')
                {
                    break;
                }
                else if (text[at] == '$' && at + 1 < text.Length && text[at + 1] == '{')
                {
                    at++;
                    holes.Push(braces);
                    break;
                }
            }
            Array.Fill(kept, ' ', from, Math.Min(at, text.Length - 1) - from + 1);
            return at;
        }

        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '\'' or '"':
                    var end = ClosingQuote(text, i);
                    Array.Fill(kept, ' ', i, end - i + 1);
                    i = end;
                    break;
                case '`':
                    i = LiteralText(i);
                    break;
                case '{':
                    braces++;
                    break;
                case '}' when holes.Count > 0 && holes.Peek() == braces:
                    holes.Pop();
                    i = LiteralText(i);
                    break;
                case '}':
                    braces--;
                    break;
            }
        }
        return new string(kept);
    }

    private static readonly Regex AwaitWord = new(@"(?<![\w$.])await\b", RegexOptions.Compiled);

    /// <summary>
    /// The name part <paramref name="index"/> is bound to: <c>$0</c> for the first, unless a function
    /// the template's own text defines declares that name, which would take a hole inside it for its own
    /// and read its parameter where the template meant the part. The text may hold another template's
    /// output, a pattern's constant among them (<c>x is (Level.Low + 1)</c> writes the enum's arithmetic
    /// with an arrow of its own over <c>$0</c>), so the name is chosen against what the text declares:
    /// <c>$$0</c> then, and so on (Copilot's third review of #1157).
    /// </summary>
    private static string Binding(int index, HashSet<string> declared)
    {
        var name = "$" + index;
        while (declared.Contains(name)) name = "$" + name;
        return name;
    }

    /// <summary>Whether something in the template can reassign the plain name of part
    /// <paramref name="name"/> between its first read and its last: a lambda among the parts, which the
    /// template may call anywhere, or a part that runs code (neither a name nor a literal) with a hole
    /// between the two reads. A part whose holes all come after the last read runs after it, and one
    /// bound for its own reasons runs before the first.</summary>
    private static bool Reassignable(int name, IReadOnlyList<JsExpr> parts, MatchCollection holes, bool[] bound)
    {
        var reads = holes.Where(hole => int.Parse(hole.Groups[1].Value) == name).Select(hole => hole.Index).ToArray();
        var (first, last) = (reads.Min(), reads.Max());
        for (var i = 0; i < parts.Count; i++)
        {
            if (i == name || IsInlinable(parts[i]) || bound[i]) continue;
            if (IsFunctionLiteral(parts[i])) return true;
            if (holes.Any(hole => int.Parse(hole.Groups[1].Value) == i && hole.Index > first && hole.Index < last)) return true;
        }
        return false;
    }

    /// <summary>
    /// For each hole, whether it sits inside a function the template itself defines, an arrow's body
    /// or a <c>function</c>'s, where its part runs once per call: <c>Intersect</c> wrote its second
    /// sequence inside the filter's arrow, so a call there ran once per element where C# made it once
    /// (#657). A string is skipped, and a hole is not a brace.
    /// </summary>
    private static bool[] InsideAFunction(string text, MatchCollection holes)
    {
        var inside = new bool[holes.Count];
        var holeAt = new Dictionary<int, int>();
        for (var at = 0; at < holes.Count; at++) holeAt[holes[at].Index] = at;

        // The open brackets, each saying whether it opened a function's block, and the depths at which
        // an arrow whose body is an expression opened: a comma or a semicolon at that depth ends it,
        // and so does a bracket closing below it.
        var brackets = new Stack<bool>();
        var expressionBodies = new List<int>();
        var blockIsABody = false;
        var parametersAt = -1;
        for (var i = 0; i < text.Length; i++)
        {
            if (holeAt.TryGetValue(i, out var hole))
            {
                inside[hole] = expressionBodies.Count > 0 || brackets.Contains(true);
                i += holes[hole].Length - 1;
                continue;
            }

            switch (text[i])
            {
                case '\'' or '"' or '`':
                    i = ClosingQuote(text, i);
                    break;
                case '(' or '[' or '{':
                    brackets.Push(text[i] == '{' && blockIsABody);
                    blockIsABody = false;
                    break;
                case ')' or ']' or '}':
                    if (brackets.Count > 0) brackets.Pop();
                    expressionBodies.RemoveAll(depth => depth > brackets.Count);
                    if (text[i] == ')' && parametersAt == brackets.Count)
                    {
                        parametersAt = -1;
                        blockIsABody = true;
                    }
                    break;
                case ',' or ';':
                    expressionBodies.RemoveAll(depth => depth == brackets.Count);
                    break;
                case '=' when i + 1 < text.Length && text[i + 1] == '>':
                    i++;
                    var next = i + 1;
                    while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
                    if (next < text.Length && text[next] == '{' && !holeAt.ContainsKey(next)) blockIsABody = true;
                    else expressionBodies.Add(brackets.Count);
                    break;
                case 'f' when IsWordAt(text, i, "function"):
                    parametersAt = brackets.Count;
                    i += "function".Length - 1;
                    break;
            }
        }
        return inside;
    }

    private static readonly Regex ParenthesizedParameters = new(@"\(([^()]*)\)\s*=>", RegexOptions.Compiled);
    private static readonly Regex BareParameter = new(@"(?<![\w$.)])([A-Za-z_$][\w$]*)\s*=>", RegexOptions.Compiled);
    private static readonly Regex Declaration = new(@"\b(?:const|let|var)\s+([A-Za-z_$][\w$]*)", RegexOptions.Compiled);
    private static readonly Regex FunctionParameters = new(@"\bfunction\s*\*?\s*[A-Za-z_$]*\s*\(([^()]*)\)", RegexOptions.Compiled);

    /// <summary>The names the template's own text declares: its functions' parameters and its
    /// <c>const</c>, <c>let</c> and <c>var</c>. A part that reads one belongs inside the function that
    /// declares it.</summary>
    private static HashSet<string> DeclaredBy(string text)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match list in ParenthesizedParameters.Matches(text)) AddParameters(list.Groups[1].Value, names);
        foreach (Match list in FunctionParameters.Matches(text)) AddParameters(list.Groups[1].Value, names);
        foreach (Match single in BareParameter.Matches(text)) names.Add(single.Groups[1].Value);
        foreach (Match declaration in Declaration.Matches(text)) names.Add(declaration.Groups[1].Value);
        names.RemoveWhere(name => Hole.IsMatch(name) || name == "async");
        return names;
    }

    private static void AddParameters(string list, HashSet<string> names)
    {
        foreach (var raw in list.Split(','))
        {
            var name = raw.Trim().TrimStart('.');
            var cut = name.IndexOfAny([':', '=']);
            if (cut >= 0) name = name[..cut];
            name = name.Trim();
            if (name.Length > 0 && Regex.IsMatch(name, @"^[A-Za-z_$][\w$]*$")) names.Add(name);
        }
    }

    /// <summary>Whether <paramref name="part"/> reads one of <paramref name="names"/>: one it does not
    /// declare itself. A part holding a template of its own declares that template's names, and its
    /// <c>$x</c> is not the <c>$x</c> of the function around it: <c>Intersect</c>'s second sequence,
    /// <c>Other().DistinctBy(…)</c>, read as reading the filter's element, stayed inside the filter
    /// and called <c>Other()</c> once per element. A name a string quotes is not read either
    /// (<see cref="CodeOf"/>).</summary>
    private static bool Reads(JsExpr part, HashSet<string> names)
    {
        if (names.Count == 0) return false;
        var code = CodeOf(Written(part).Text);
        var own = DeclaredBy(code);
        return names.Any(name => !own.Contains(name) && Regex.IsMatch(code, $@"(?<![\w$]){Regex.Escape(name)}(?![\w$])"));
    }

    /// <summary>
    /// The text with every string's characters blanked, so a name a string quotes is not taken for a
    /// read of it: <c>Other("$x")</c> does not read the filter's <c>$x</c>. A template string's
    /// interpolations are code and stay. A string that does not close (a quote inside a regular
    /// expression literal) leaves the whole text as it is, so a real read is never missed: a part
    /// taken for a reader stays where it was, and only a part taken for a non-reader moves.
    /// </summary>
    internal static string CodeOf(string text)
    {
        var code = text.ToCharArray();
        for (var i = 0; i < code.Length; i++)
        {
            if (code[i] is not ('\'' or '"' or '`')) continue;
            i = BlankString(code, i);
            if (i < 0) return text;
        }
        return new string(code);
    }

    /// <summary>Blanks the string opening at <paramref name="open"/> and answers the index of its closing
    /// quote, or -1 when it does not close. In a template string, <c>${…}</c> is code: it is passed
    /// over to its closing brace, through the braces and strings inside it.</summary>
    private static int BlankString(char[] code, int open)
    {
        var quote = code[open];
        for (var i = open + 1; i < code.Length; i++)
        {
            if (code[i] == quote) return i;
            if (code[i] == '\\')
            {
                code[i] = ' ';
                if (++i < code.Length) code[i] = ' ';
                continue;
            }
            if (quote == '`' && code[i] == '$' && i + 1 < code.Length && code[i + 1] == '{')
            {
                i = ClosingBrace(code, i + 2);
                if (i < 0) return -1;
                continue;
            }
            code[i] = ' ';
        }
        return -1;
    }

    private static int ClosingBrace(char[] code, int from)
    {
        var depth = 0;
        for (var i = from; i < code.Length; i++)
        {
            switch (code[i])
            {
                case '\'' or '"' or '`':
                    i = BlankString(code, i);
                    if (i < 0) return -1;
                    break;
                case '{':
                    depth++;
                    break;
                case '}' when depth == 0:
                    return i;
                case '}':
                    depth--;
                    break;
            }
        }
        return -1;
    }

    /// <summary>The index of the quote that closes the string opening at <paramref name="open"/>,
    /// past every escaped character.</summary>
    private static int ClosingQuote(string text, int open)
    {
        for (var i = open + 1; i < text.Length; i++)
        {
            if (text[i] == '\\') i++;
            else if (text[i] == text[open]) return i;
        }
        return text.Length - 1;
    }

    private static bool IsWordAt(string text, int at, string word) =>
        string.CompareOrdinal(text, at, word, 0, word.Length) == 0
        && (at == 0 || !IsIdentifierChar(text[at - 1]))
        && (at + word.Length >= text.Length || !IsIdentifierChar(text[at + word.Length]));

    private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c is '_' or '$';

    /// <summary>
    /// How tightly the text around a hole binds the part that fills it. Between an opening bracket
    /// or a comma and a closing bracket or a comma, the part is a whole argument or element, which
    /// only a sequence expression could break. Anywhere else an operator or a member access touches
    /// it, and a part that is not already call-shaped is parenthesized: the table's
    /// <c>(({0} * Math.PI) / 180)</c> given <c>c ? a : b</c> once multiplied only <c>b</c>.
    /// </summary>
    private static JsPrecedence PositionOf(string text, Match hole)
    {
        var before = hole.Index - 1;
        while (before >= 0 && char.IsWhiteSpace(text[before])) before--;
        var after = hole.Index + hole.Length;
        while (after < text.Length && char.IsWhiteSpace(text[after])) after++;
        var opens = before >= 0 && text[before] is '(' or ',' or '[';
        var closes = after < text.Length && text[after] is ')' or ',' or ']';
        return opens && closes ? JsPrecedence.Assignment : JsPrecedence.Call;
    }

    /// <summary>A read nobody can observe happening twice: a bare name (locals and parameters
    /// have no getters; <c>this</c> is a keyword) or a literal. A member read is NOT one — a
    /// property getter may count its calls. Internal so a template that must decide WHEN a part is
    /// read (<see cref="Strategies.DictionaryLookup"/>) asks this rule rather than keep a copy.</summary>
    internal static bool IsInlinable(JsExpr part) =>
        part is JsLiteral || part is JsIdentifier { Name: var name } && !name.Contains('.');

    /// <summary>A lambda written where the template uses it: making it again on each call of the
    /// template's function is a closure nobody can tell from the first, and in place it keeps the
    /// parameter types a call around it gives (<c>((x) => x.name)(item)</c>), which an argument passed
    /// from outside would lose to an implicit any.</summary>
    private static bool IsFunctionLiteral(JsExpr part) => part is JsArrow or JsArrowBlock;

    /// <summary>A part whose value nothing else in the template can change: a literal, or
    /// <c>this</c> and <c>super</c>, which are keywords — and <c>super</c> is not a value an arrow
    /// could even be passed — or a lambda written in place, whose making no other part can see or
    /// reorder. A local's name is NOT fixed: a call among the other parts can reassign it.</summary>
    internal static bool IsFixed(JsExpr part) =>
        part is JsLiteral || part is JsIdentifier { Name: "this" or "super" } || IsFunctionLiteral(part);

    /// <summary>A receiver must be at least call-shaped; a bare number additionally needs
    /// parentheses, because <c>1.toString()</c> reads the dot as a decimal point.</summary>
    private static JsWritten Receiver(JsExpr target) =>
        target is JsLiteral { IsNumeric: true } ? Parenthesized(Written(target)) : Write(target, JsPrecedence.Call, null);

    /// <summary>An argument is fenced by its commas; only a sequence expression would need more.</summary>
    private static JsWritten Argument(JsExpr argument) => Write(argument, JsPrecedence.Assignment, null);

    /// <summary>A property of an object literal: its key, and its value fenced as an argument is.</summary>
    private static JsWritten Property(JsProperty property) =>
        new JsWrittenBuilder().Add(property.Key + ": ").Add(Argument(property.Value)).Done();

    /// <summary>What <c>new</c> constructs: a name or a member path, or anything else in parentheses,
    /// since <c>new f()()</c> constructs <c>f</c> and calls the result.</summary>
    private static JsWritten Constructed(JsExpr target) =>
        target is JsIdentifier or JsMember or JsOpaque ? Write(target, JsPrecedence.Call, null) : Parenthesized(Written(target));

    private static JsWritten RenderBinary(JsBinary binary)
    {
        var precedence = binary.Precedence;
        // The side the operator groups AWAY from must bind strictly tighter, or the regrouping is
        // silent: `a - (b - c)` and `a - b - c` are different sums.
        var looser = precedence + 1;
        var (left, right) = JsOperators.IsRightAssociative(binary.Operator)
            ? (looser, precedence)
            : (precedence, looser);

        // A comma is written as a list's: `a, b`, never `a , b`.
        var spaced = binary.Operator == "," ? ", " : $" {binary.Operator} ";
        return new JsWrittenBuilder().Add(Write(binary.Left, left, binary.Operator)).Add(spaced)
            .Add(Write(binary.Right, right, binary.Operator)).Done();
    }

    private static JsWritten RenderUnary(JsUnary unary)
    {
        if (!unary.IsPrefix)
            return new JsWrittenBuilder().Add(Write(unary.Operand, JsPrecedence.Postfix, null)).Add(unary.Operator).Done();

        var operand = Write(unary.Operand, JsPrecedence.Unary, null);

        // `-` in front of something that already starts with `-` would weld into the DECREMENT
        // operator (and `+ +x` into increment), turning a negation into a mutation.
        if (unary.Operator is "-" or "+" && operand.Text.StartsWith(unary.Operator, StringComparison.Ordinal))
            return new JsWrittenBuilder().Add(unary.Operator).Add(Parenthesized(operand)).Done();

        // Word operators (`typeof`, `void`, `delete`) need the space their symbols do not.
        var separator = char.IsLetter(unary.Operator[^1]) ? " " : "";
        return new JsWrittenBuilder().Add(unary.Operator + separator).Add(operand).Done();
    }

    private static JsWritten RenderConditional(JsConditional conditional)
    {
        // A condition must bind tighter than `?:` itself; the branches may be anything down to an
        // assignment, since the `?` and `:` already fence them.
        return new JsWrittenBuilder()
            .Add(Write(conditional.Condition, JsPrecedence.Coalesce, null)).Add(" ? ")
            .Add(Write(conditional.WhenTrue, JsPrecedence.Assignment, null)).Add(" : ")
            .Add(Write(conditional.WhenFalse, JsPrecedence.Assignment, null)).Done();
    }
}
