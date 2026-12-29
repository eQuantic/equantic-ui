using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// `governing switch { pattern [when …] => result, … }` → an IIFE that binds the value once and returns
/// the first matching arm's result. Pattern conditions and the variables each arm binds are produced by
/// the shared <see cref="PatternConverter"/> (so switch expressions, switch statements and `is` patterns
/// stay consistent); a bound arm declares its variables before the when-clause and result.
/// </summary>
public class SwitchExpressionStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is SwitchExpressionSyntax;
    }

    /// <summary>The name the governing value is bound to: a `$`, which no C# identifier holds, so no
    /// variable an arm declares can land on it. `_s` could: an arm's `out var _s` was a second
    /// declaration of it in the same arrow, and a module that did not parse (#397).</summary>
    internal const string Subject = "$s";

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var switchExpr = (SwitchExpressionSyntax)node;
        var governingExpr = context.Converter.ConvertExpression(switchExpr.GoverningExpression);

        // The arms run in the function, each where C# runs it, so where one awaits the function is async, and awaited (#3279).
        var waits = InPlace.Waits(switchExpr, context);
        string Answer(ExpressionSyntax arm) => InPlace.Answer(context.Converter.ConvertExpression(arm), waits);

        // The arms are ONE pattern-matching operation: a Deconstruct the app wrote is called once for the
        // value, however many arms read its parts, a member whose getter may be the app's is read once, and
        // what is held is held where the arrow declares it (MatchParts), fresh each time the switch runs, an
        // initializer's included.
        var (arms, held) = context.MatchParts.In(switchExpr.SpanStart, () =>
        {
            var built = new StringBuilder();
            foreach (var arm in switchExpr.Arms)
            {
                if (arm.Pattern is DiscardPatternSyntax && arm.WhenClause == null)
                {
                    built.Append($" return {Answer(arm.Expression)};");
                    break; // discard matches everything
                }

                var condition = PatternConverter.BuildCondition(arm.Pattern, Subject, context);
                var bindings = new List<(string Name, string Access)>();
                PatternConverter.CollectBindings(arm.Pattern, Subject, context, bindings);
                var armResult = Answer(arm.Expression);

                if (bindings.Count > 0)
                {
                    // C# lets the arm and its guard write what a pattern binds, as it does any local.
                    var declare = string.Concat(bindings.Select(b => $"let {b.Name} = {b.Access}; "));
                    var inner = $"return {armResult};";
                    if (arm.WhenClause != null)
                        inner = $"if ({context.Converter.ConvertExpression(arm.WhenClause.Condition)}) return {armResult};";
                    built.Append($" if ({condition}) {{ {declare}{inner} }}");
                }
                else
                {
                    if (arm.WhenClause != null)
                        condition = $"({condition}) && ({context.Converter.ConvertExpression(arm.WhenClause.Condition)})";
                    built.Append($" if ({condition}) return {armResult};");
                }
            }
            return built.ToString();
        });

        var sb = new StringBuilder("() => {");
        // Variables declared inside an ARM'S OWN expression or guard (`… => Maybe(v) is { } bound ? …`,
        // `… when int.TryParse(s, out var n) => n`) are ASSIGNED by the converted code and were never
        // declared, so the arm threw ReferenceError the moment it matched — in a module, which is
        // strict mode. The IIFE this strategy already emits is the scope they belong to, declared
        // ONCE: every arm is its own C# scope, so two arms may bind the same name, and declaring it
        // per arm was two `let`s of one name in one function.
        sb.Append(ExpressionVariableScanner.Declarations(switchExpr.Arms
            .SelectMany(arm => ExpressionVariableScanner.Names(arm.Expression)
                .Concat(ExpressionVariableScanner.Names(arm.WhenClause?.Condition)))
            .Concat(held),
            switchExpr.Arms.SelectMany(arm => new[] { arm.Expression, arm.WhenClause?.Condition }),
            context));
        sb.Append($" const {Subject} = {governingExpr};");
        sb.Append(arms);

        if (!switchExpr.Arms.Any(a => a.Pattern is DiscardPatternSyntax && a.WhenClause == null))
            sb.Append($" return {InPlace.Answer("null", waits)};");

        return InPlace.Called(sb.Append(" }").ToString(), "", waits);
    }

    public int Priority => 0;
}
