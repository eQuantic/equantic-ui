using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// <c>switch</c> statements. Constant labels only → a native JavaScript <c>switch</c>. Any
/// pattern label (<c>case int n when n > 3:</c>, and <c>case Circle:</c>, which binds as a type pattern) or decimal label → an if/else chain over the subject bound once
/// (<c>const $s = …</c>), because JavaScript's switch has no patterns; the pattern's bindings are
/// hoisted once for the whole chain and assigned inside each arm's condition.
/// </summary>
public class SwitchStatementStrategy : IStatementStrategy
{
    /// <summary>The subject's name, the switch expression's own: a `$` no variable a section
    /// declares can hold (SwitchExpressionStrategy.Subject).</summary>
    private const string Subject = Expressions.SwitchExpressionStrategy.Subject;

    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is SwitchStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var switchStmt = (SwitchStatementSyntax)node;
        // What the governing expression declares lives on after the switch — Roslyn scopes it to
        // the enclosing block, like an if's condition — so it is declared in front, outside the
        // block the if-chain form opens.
        var declared = ExpressionVariableScanner.InFrontOf(switchStmt, switchStmt.Expression, context);
        var expr = context.Converter.ConvertIr(switchStmt.Expression);
        // A DECIMAL label takes the chain too: JavaScript's switch compares by `===`, which never
        // matches the runtime's Decimal, an object (PatternConverter.ConstantMatch).
        // A member or a float a label compares with a value held as object is a box, which `===` never matches.
        var usesPatterns = switchStmt.Sections
            .SelectMany(s => s.Labels)
            .Any(l => l is CasePatternSwitchLabelSyntax
                // `case Circle:` parses as a constant and binds as a type pattern: a test, which a native switch never writes.
                || (l is CaseSwitchLabelSyntax && PatternConverter.TestsAType(l, context))
                || (l is CaseSwitchLabelSyntax && PatternConverter.DecimalConstant(l, context) is not null)
                || (l is CaseSwitchLabelSyntax && Boxing.BoxedConstant(context.SemanticHelper.GetOperation(l) switch
                {
                    Microsoft.CodeAnalysis.Operations.ISingleValueCaseClauseOperation single => single.Value,
                    Microsoft.CodeAnalysis.Operations.IPatternCaseClauseOperation
                        { Pattern: Microsoft.CodeAnalysis.Operations.IConstantPatternOperation pattern } => pattern.Value,
                    _ => null,
                }) is not null));

        JsStatement Converted(JsExpr value) => usesPatterns
            ? ConvertAsIfChain(switchStmt, value, context)
            : ConvertAsNativeSwitch(switchStmt, context, value);
        // The value is read outside of the block, where a name the block declares is another variable, an outer one that a
        // local function or a lambda hides: `switch (a) { case 1: int a = 0; … }`. Read inside, it was in its dead zone.
        return JsStatement.Hoisted(declared, SwitchBlock.HidesWhatIsRead(switchStmt, context)
            ? JsStatement.Block([JsStatement.Const(Read, expr), Deeper(context, 1, () => Converted(JsExpr.Identifier(Read)))])
            : Converted(expr));
    }

    /// <summary>The value the switch reads, where it is read ahead of the block.</summary>
    private const string Read = "$read";

    private static JsStatement ConvertAsNativeSwitch(SwitchStatementSyntax switchStmt, ConversionContext context, JsExpr expr)
    {
        // The switch block's own declarations, in a block that is the switch's scope and no wider.
        var declarations = SwitchBlock.Declarations(switchStmt,
            ExpressionVariableScanner.Declarations(SwitchBlock.Names(switchStmt), SwitchBlock.Declaring(switchStmt), context).TrimEnd(), context);
        // A section's statements sit two levels in, one more inside that block: converted there, so
        // what they lay out (a lambda's block) indents as they do (found in review, #384).
        var cases = Deeper(context, declarations.Count == 0 ? 2 : 3, () => switchStmt.Sections.Select(section => new JsCase(
            section.Labels.Select(label => label switch
            {
                CaseSwitchLabelSyntax caseLabel => $"case {context.Converter.ConvertExpression(caseLabel.Value)}",
                _ => "default",
            }).ToList(),
            SwitchBlock.Written(section).Select(context.Converter.ConvertStatementIr).ToList())).ToList());
        var switchStatement = JsStatement.Switch(expr, cases);
        return declarations.Count == 0 ? switchStatement : JsStatement.Block([.. declarations, switchStatement]);
    }

    /// <summary><paramref name="convert"/> run <paramref name="levels"/> levels deeper than the switch.</summary>
    private static T Deeper<T>(ConversionContext context, int levels, Func<T> convert)
    {
        context.Depth += levels;
        try
        {
            return convert();
        }
        finally
        {
            context.Depth -= levels;
        }
    }

    private static JsStatement ConvertAsIfChain(SwitchStatementSyntax switchStmt, JsExpr expr, ConversionContext context)
    {
        var arms = new List<(JsStatement Body, SwitchSectionSyntax Section)>();
        var hoist = new List<string>();   // distinct bound names, hoisted once for the whole chain
        var seen = new HashSet<string>();
        var bound = new HashSet<string>(StringComparer.Ordinal);   // what a pattern binds, which no out var types
        // What the sections' statements declare belongs to the switch block too (SwitchBlock).
        foreach (var name in SwitchBlock.Names(switchStmt))
            if (seen.Add(name)) hoist.Add(name);
        SwitchSectionSyntax? defaultSection = null;

        // The chain is ONE pattern-matching operation: a Deconstruct the app wrote is called once for the
        // value, however many labels read its parts, a member whose getter may be the app's is read once, and
        // what is held is held where the chain's block declares it (MatchParts), fresh each time the switch runs.
        // Its patterns read in the arms' conditions alone, one for each arm.
        var (conditions, held) = context.MatchParts.In(switchStmt.SpanStart, () =>
        {
            var written = new List<string>();
            foreach (var section in switchStmt.Sections)
            {
                if (section.Labels.Any(l => l is DefaultSwitchLabelSyntax))
                {
                    defaultSection = section;
                    continue;
                }

                var labelConditions = new List<string>();
                foreach (var label in section.Labels)
                {
                    switch (label)
                    {
                        case CaseSwitchLabelSyntax typed when PatternConverter.TestsAType(typed, context):
                            labelConditions.Add(PatternConverter.TypeCheck(typed.Value, Subject, context));
                            break;

                        case CaseSwitchLabelSyntax constant:
                            labelConditions.Add(PatternConverter.ConstantMatch(constant, constant.Value, Subject, context));
                            break;

                        case CasePatternSwitchLabelSyntax pat:
                            var cond = PatternConverter.BuildCondition(pat.Pattern, Subject, context);
                            var bindings = new List<(string Name, string Access)>();
                            PatternConverter.CollectBindings(pat.Pattern, Subject, context, bindings);
                            foreach (var b in bindings)
                            {
                                bound.Add(b.Name);
                                if (seen.Add(b.Name)) hoist.Add(b.Name);
                            }

                            // Assign the pattern's bindings AND evaluate the when-clause inside the condition (a
                            // comma sequence, guarded by `&&` so it only runs when the pattern matched): this
                            // puts the bound variables in scope for `when`, and a failing `when` makes the whole
                            // condition false so control falls to the next arm — exactly the C# semantics.
                            var whenExpr = pat.WhenClause != null
                                ? context.Converter.ConvertExpression(pat.WhenClause.Condition)
                                : null;
                            // What the guard itself declares (`when int.TryParse(s, out var n)`) belongs
                            // to the section, and the chain's one declaration covers every section.
                            foreach (var name in ExpressionVariableScanner.Names(pat.WhenClause?.Condition))
                                if (seen.Add(name)) hoist.Add(name);
                            if (bindings.Count > 0 || whenExpr != null)
                            {
                                var assigns = string.Concat(bindings.Select(b => $"{b.Name} = {b.Access}, "));
                                cond = $"({cond} && ({assigns}{whenExpr ?? "true"}))";
                            }
                            labelConditions.Add(cond);
                            break;
                    }
                }

                written.Add(string.Join(" || ", labelConditions));
                arms.Add((ConvertSectionBody(section, context), section));
            }
            return written;
        });
        foreach (var name in held)
            if (seen.Add(name)) hoist.Add(name);

        // The chain, innermost first: the default is the last else, each arm an `else if` above it.
        // An arm's test is its section's labels, so its line maps to them (#293): the switch's own
        // line would answer for every arm, and a `when` that throws names the case it guards.
        JsStatement? chain = defaultSection is null ? null : ConvertSectionBody(defaultSection, context);
        for (var i = arms.Count - 1; i >= 0; i--)
            chain = JsStatement.If(JsExpr.Opaque(conditions[i]), arms[i].Body, chain) with { Origin = context.Converter.Source(arms[i].Section) };

        // Annotated in TypeScript, as every declaration the scanner writes is: a section's `out var`
        // may be assigned inside an arrow (a dictionary's TryGetValue), which TypeScript cannot follow.
        var statements = SwitchBlock.Declarations(switchStmt, hoist.Count == 0 ? ""
            : $"let {ExpressionVariableScanner.List(hoist, SwitchBlock.Declaring(switchStmt), context, bound.Concat(held))};", context);
        statements.Add(JsStatement.Const(Subject, expr));
        if (chain is not null) statements.Add(chain);
        return JsStatement.Block(statements);
    }

    /// <summary>A section's statements as a block — minus the `break` that only C# needs — converted
    /// where they sit, two levels in: the block of the chain, then the branch's own.</summary>
    private static JsStatement ConvertSectionBody(SwitchSectionSyntax section, ConversionContext context) =>
        JsStatement.Block(Deeper(context, 2, () => SwitchBlock.Written(section)
            .Where(stmt => stmt is not BreakStatementSyntax)
            .Select(context.Converter.ConvertStatementIr)
            .ToList()));

    public int Priority => 0;
}
