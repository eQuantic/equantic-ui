using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Ir;

/// <summary>How statements are laid out.</summary>
public enum JsLayout
{
    /// <summary>Everything on one line, no separators — byte for byte what the string world
    /// produced, so a migrated statement strategy changes nothing until the layout is switched.</summary>
    Compact,

    /// <summary>One statement per line, blocks indented four spaces per level.</summary>
    Pretty,
}

/// <summary>
/// The single writer of JavaScript statements. Block structure, line breaks and indentation are
/// decided here from the tree; a <see cref="JsRawStatement"/> is placed verbatim — its own lines,
/// if it has several, are never re-indented, so a template literal spanning lines keeps its value.
/// </summary>
public static class JsStatementWriter
{
    private const string Unit = "    ";

    /// <summary>The statement at the given depth (a block's contents sit one level deeper).</summary>
    public static string Write(JsStatement statement, JsLayout layout, int depth = 0) => Written(statement, layout, depth).Text;

    /// <summary>
    /// The same text, and into <paramref name="marks"/> where each statement in it that carries an
    /// origin begins, counted from the start of the text (#293). The compact layout puts a whole
    /// body on one line, which no debugger steps through, so it marks nothing.
    /// </summary>
    public static string WriteMarked(JsStatement statement, JsLayout layout, int depth, List<JsLineMark> marks)
    {
        var written = Written(statement, layout, depth);
        marks.AddRange(written.Marks);
        return written.Text;
    }

    /// <summary>The statement written with its marks, which the compact layout never has: what the
    /// expression writer composes an arrow's block from (#384).</summary>
    internal static JsWritten Written(JsStatement statement, JsLayout layout, int depth) =>
        layout == JsLayout.Compact ? JsWritten.Of(Compact(statement)) : Pretty(statement, depth);

    // ── compact: the string world, reproduced ──────────────────────────────────────────────

    private static string Compact(JsStatement statement) => Line(statement)?.Text ?? statement switch
    {
        JsStatements sequence => string.Concat(sequence.Statements.Select(Compact)),
        JsBlock block => "{" + string.Concat(block.Statements.Select(Compact)) + "}",
        JsHeaded headed => $"{headed.Head} {BracedCompact(headed.Body)}",
        JsTry @try => $"try {Compact(@try.Body)}"
                      + (@try.Catch is { } c ? $" catch{(c.Binding.Length == 0 ? "" : " " + c.Binding)} {Compact(c.Block)}" : "")
                      + (@try.Finally is null ? "" : $" finally {Compact(@try.Finally)}"),
        JsSwitch @switch => $"switch ({JsExprWriter.Write(@switch.Subject)}) {{"
                            + string.Concat(@switch.Cases.Select(c =>
                                string.Concat(c.Labels.Select(l => $" {l}:")) + string.Concat(c.Body.Select(b => " " + Compact(b)))))
                            + " }",
        JsIf @if => $"if ({JsExprWriter.Write(@if.Condition)}) {BracedCompact(BeforeItsElse(@if))}"
                    + (@if.Else is null ? "" : $" else {BracedCompact(@if.Else)}"),
        JsWhile @while => $"while ({JsExprWriter.Write(@while.Condition)}) {BracedCompact(@while.Body)}",
        JsDoWhile doWhile => $"do {BracedCompact(doWhile.Body)} while ({JsExprWriter.Write(doWhile.Condition)});",
        _ => throw new InvalidOperationException($"No writer for IR node {statement.GetType().Name}."),
    };

    /// <summary>
    /// A statement that reads the same in either layout, its one line composed with the marks of
    /// the expressions in it; null for one whose shape the layout decides. Each is written here and
    /// only here, so the two layouts cannot drift apart.
    /// </summary>
    private static JsWritten? Line(JsStatement statement) => statement switch
    {
        JsRawStatement raw => JsWritten.Of(raw.Text),
        JsExpressionStatement expression => JsExprWriter.Statement(expression.Expr),
        JsReturn { Value: null } => JsWritten.Of("return;"),
        JsReturn { Value: { } value } => new JsWrittenBuilder().Add("return ").Add(Expr(value)).Add(";").Done(),
        JsThrow @throw => new JsWrittenBuilder().Add("throw ").Add(Expr(@throw.Value)).Add(";").Done(),
        JsLet let => new JsWrittenBuilder().Add($"let {let.Name}{let.Annotation} = ").Add(Expr(let.Initializer)).Add(";").Done(),
        JsConst @const => new JsWrittenBuilder().Add($"const {@const.Name}{@const.Annotation} = ").Add(Expr(@const.Initializer)).Add(";").Done(),
        JsBreak { Label: null } => JsWritten.Of("break;"),
        JsBreak @break => JsWritten.Of($"break {@break.Label};"),
        JsContinue { Label: null } => JsWritten.Of("continue;"),
        JsContinue @continue => JsWritten.Of($"continue {@continue.Label};"),
        JsEmpty => JsWritten.Of(""),
        _ => null,
    };


    /// <summary>
    /// A SUBSTATEMENT — the body of a loop, the branch of an <c>if</c> — written so that several
    /// statements standing where C# needed only one still belong to the construct.
    /// <para>
    /// C# lets a body go without braces, and a pattern variable hoists a declaration in front of
    /// the statement it belongs to. Put together, the body became two statements and only the
    /// first one stayed in the loop: <c>foreach (var o in xs) items.Add(o.Flag is { Length: > 0 }
    /// flag ? … : …);</c> emitted the loop over a lone <c>let flag;</c> and left the Add behind it,
    /// which is not the same program and does not even parse (a lone `let` may not be a body).
    /// Braces here rather than at each strategy: every construct with a substatement needs the
    /// same rule, and a strategy that forgets it produces code that runs and is wrong.
    /// </para>
    /// </summary>
    private static string BracedCompact(JsStatement statement) =>
        NeedsBraces(statement) ? Compact(JsStatement.Block(((JsStatements)statement).Statements)) : Compact(statement);

    /// <remarks>The braces keep the sequence's origin: a body C# wrote without braces, braced here
    /// because a declaration it hoists stands in front of it, handed both of its lines to the
    /// construct around it (found in review, #384).</remarks>
    private static JsWritten BracedPretty(JsStatement statement, int depth, SyntaxNode? enclosing) =>
        NeedsBraces(statement)
            ? Pretty(JsStatement.Block(((JsStatements)statement).Statements) with { Origin = statement.Origin }, depth, enclosing)
            : Pretty(statement, depth, enclosing);

    /// <summary>A sequence of two or more is the only shape that leaks; one or none reads the same
    /// either way, and a block already carries its own braces.</summary>
    private static bool NeedsBraces(JsStatement statement) =>
        statement is JsStatements sequence && sequence.Statements.Count > 1;

    /// <summary>
    /// The first branch of an <c>if</c>, in a block of its own where it ends in an <c>if</c> with no <c>else</c> and this one has an
    /// <c>else</c>, which JavaScript would give to the inner one. C# has no such branch, but the lowering of one statement may be an
    /// <c>if</c>: the <c>yield return</c> of an async iterator is (<c>if (one) yield return 1; else yield return 2;</c>, #2889).
    /// </summary>
    private static JsStatement BeforeItsElse(JsIf @if) =>
        @if.Else is not null && EndsInAnOpenIf(@if.Then) ? JsStatement.Block([@if.Then]) with { Origin = @if.Then.Origin } : @if.Then;

    private static bool EndsInAnOpenIf(JsStatement statement) => statement switch
    {
        JsIf { Else: null } => true,
        JsIf { Else: { } otherwise } => EndsInAnOpenIf(otherwise),
        JsHeaded headed => EndsInAnOpenIf(headed.Body),
        JsWhile @while => EndsInAnOpenIf(@while.Body),
        JsStatements { Statements: [var only] } => EndsInAnOpenIf(only),
        _ => false,
    };

    // ── pretty: one statement per line, blocks indented ────────────────────────────────────

    private static string Indent(int depth) => string.Concat(Enumerable.Repeat(Unit, depth));

    /// <summary>
    /// A statement written, with the marks of the statements in it that carry an origin, one for
    /// this statement first when it has one and writes anything. The statements of an arrow's block
    /// in one of its expressions are among them, where the expression writer placed them (#384).
    /// <para>
    /// A statement with no origin of its own belongs to the nearest one around it that has one. A
    /// strategy's LOWERING — the dispose in a <c>using</c>'s finally, the <c>const</c> a pattern
    /// switch binds its subject to — is no C# statement, but it is code one produced, and left
    /// unmarked, a frame on its line read through the map as whatever statement was written above
    /// it. A block or a sequence is no line to stop on: it takes no mark, and hands its origin to
    /// the statements in it, the first of which begins where it does.
    /// </para>
    /// </summary>
    private static JsWritten Pretty(JsStatement statement, int depth, SyntaxNode? enclosing = null)
    {
        var owner = statement.Origin ?? enclosing;
        var written = Line(statement) ?? statement switch
        {
            JsStatements sequence => Lines(sequence.Statements, depth, owner),
            JsBlock block => PrettyBlock(block, depth, owner),
            JsIf @if => new JsWrittenBuilder().Add("if (").Add(Expr(@if.Condition)).Add(") ").Add(BracedPretty(BeforeItsElse(@if), depth, owner))
                .AddIf(@if.Else is not null, () => new JsWrittenBuilder().Add(" else ").Add(BracedPretty(@if.Else!, depth, owner)).Done()).Done(),
            JsHeaded headed => new JsWrittenBuilder().Add($"{headed.Head} ").Add(BracedPretty(headed.Body, depth, owner)).Done(),
            JsTry @try => PrettyTry(@try, depth, owner),
            JsSwitch @switch => PrettySwitch(@switch, depth, owner),
            JsWhile @while => new JsWrittenBuilder().Add("while (").Add(Expr(@while.Condition)).Add(") ").Add(BracedPretty(@while.Body, depth, owner)).Done(),
            // The condition runs on the loop's LAST line, which is a line of its own to stop on:
            // it maps to the C# condition, not to the `do` the loop's first line maps to.
            JsDoWhile doWhile => new JsWrittenBuilder().Add("do ").Add(BracedPretty(doWhile.Body, depth, owner)).Add(" ")
                .Add(new JsWrittenBuilder().Add("while (").Add(Expr(doWhile.Condition)).Add(");").Done()
                    .MarkedAt(owner is DoStatementSyntax @do ? @do.Condition : owner)).Done(),
            _ => throw new InvalidOperationException($"No writer for IR node {statement.GetType().Name}."),
        };
        return written.Text.Length > 0 && statement is not (JsBlock or JsStatements) ? written.MarkedAt(owner) : written;
    }

    /// <summary>An expression as the statement places it, with the marks of any arrow's block in it.</summary>
    private static JsWritten Expr(JsExpr expression) => JsExprWriter.Written(expression);

    private static JsWritten PrettyTry(JsTry @try, int depth, SyntaxNode? enclosing)
    {
        var text = new JsWrittenBuilder().Add("try ").Add(Pretty(@try.Body, depth, enclosing));
        if (@try.Catch is { } @catch)
            text.Add($" catch{(@catch.Binding.Length == 0 ? "" : " " + @catch.Binding)} ").Add(Pretty(@catch.Block, depth, enclosing));
        if (@try.Finally is not null) text.Add(" finally ").Add(Pretty(@try.Finally, depth, enclosing));
        return text.Done();
    }

    /// <summary>Statements each on their own line at this depth; an empty one takes no line.</summary>
    private static JsWritten Lines(IReadOnlyList<JsStatement> statements, int depth, SyntaxNode? enclosing) =>
        new JsWrittenBuilder().AddJoined("\n" + Indent(depth),
            statements.Select(s => Pretty(s, depth, enclosing)).Where(written => written.Text.Length > 0)).Done();

    /// <summary>Labels one level in, their statements one level further.</summary>
    private static JsWritten PrettySwitch(JsSwitch @switch, int depth, SyntaxNode? enclosing)
    {
        var text = new JsWrittenBuilder().Add("switch (").Add(Expr(@switch.Subject)).Add(") {");
        foreach (var @case in @switch.Cases)
        {
            foreach (var label in @case.Labels)
                text.Add("\n" + Indent(depth + 1) + label + ":");
            var body = Lines(@case.Body, depth + 2, enclosing);
            if (body.Text.Length > 0) text.Add("\n" + Indent(depth + 2)).Add(body);
        }
        return text.Add("\n" + Indent(depth) + "}").Done();
    }

    private static JsWritten PrettyBlock(JsBlock block, int depth, SyntaxNode? enclosing)
    {
        var inside = Lines(block.Statements, depth + 1, enclosing);
        if (inside.Text.Length == 0) return JsWritten.Of("{}");
        return new JsWrittenBuilder().Add("{\n" + Indent(depth + 1)).Add(inside).Add("\n" + Indent(depth) + "}").Done();
    }
}
