using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether a loop runs and nothing leaves it (#2896). C#'s own flow analysis answers for its end, for a <c>break</c>, a
/// <c>return</c>, a <c>goto</c> and a labelled jump: it binds each to its loop and folds a constant condition. What it says
/// nothing of is read here: whether an exit it lists can run, and a <c>throw</c>, which goes out of the loop where no
/// <c>catch</c> inside it is sure to take it.
/// <para>
/// A <c>throw</c> of what the loop does once, a <c>for</c>'s initializer, is no way out of it. Nor is one that closes a
/// <c>switch</c> expression (<c>_ =&gt; throw …</c>): it says that no value is left, so a loop whose only way out is that arm
/// is refused with a name, where a tab that hung would say nothing.
/// </para>
/// </summary>
internal sealed class EndlessLoop(StatementSyntax loop, SemanticHelper semantics)
{
    /// <summary>Whether nothing leaves the loop. False where no model can be asked.</summary>
    public bool IsEndless =>
        semantics.FlowOf(loop) is { StartPointIsReachable: true, EndPointIsReachable: false } flow
        && !flow.ExitPoints.OfType<StatementSyntax>().Any(Runs)
        && !Repeated().SelectMany(node => node.OwnNodes()).Any(ThrowsOut);

    /// <summary>What the loop does each time round.</summary>
    private IEnumerable<SyntaxNode> Repeated() => loop switch
    {
        WhileStatementSyntax repeated => [repeated.Condition, repeated.Statement],
        DoStatementSyntax repeated => [repeated.Statement, repeated.Condition],
        ForStatementSyntax { Condition: { } condition } repeated => [condition, repeated.Statement, .. repeated.Incrementors],
        ForStatementSyntax repeated => [repeated.Statement, .. repeated.Incrementors],
        _ => [],
    };

    private bool Runs(StatementSyntax statement) => semantics.FlowOf(statement) is not { StartPointIsReachable: false };

    private bool ThrowsOut(SyntaxNode node) => node switch
    {
        ThrowStatementSyntax thrown => Runs(thrown) && !IsTaken(thrown, thrown.Expression),
        ThrowExpressionSyntax { Parent: SwitchExpressionArmSyntax { Pattern: DiscardPatternSyntax, WhenClause: null } } => false,
        ThrowExpressionSyntax thrown => Runs(thrown.FirstAncestorOrSelf<StatementSyntax>()!) && !IsPassedOver(thrown)
            && !IsTaken(thrown, thrown.Expression),
        _ => false,
    };

    /// <summary>Whether a constant keeps an expression from running: the arm of a <c>?:</c> whose condition is one, the
    /// right of a <c>??</c> over one that is no null, and of an <c>&amp;&amp;</c> or a <c>||</c> its left decides.</summary>
    private bool IsPassedOver(ExpressionSyntax expression)
    {
        for (SyntaxNode at = expression; at.Parent is { } parent and not StatementSyntax; at = parent)
        {
            var isSkipped = parent switch
            {
                ConditionalExpressionSyntax choice => at == choice.WhenTrue && Is(choice.Condition, false)
                                                      || at == choice.WhenFalse && Is(choice.Condition, true),
                BinaryExpressionSyntax binary when at == binary.Right => binary.Kind() switch
                {
                    SyntaxKind.CoalesceExpression => semantics.TryGetConstantValue(binary.Left, out _),
                    SyntaxKind.LogicalAndExpression => Is(binary.Left, false),
                    SyntaxKind.LogicalOrExpression => Is(binary.Left, true),
                    _ => false,
                },
                _ => false,
            };
            if (isSkipped) return true;
        }

        return false;
    }

    private bool Is(ExpressionSyntax condition, bool value) =>
        semantics.TryGetConstantValue(condition, out var constant) && constant is bool known && known == value;

    /// <summary>Whether a <c>catch</c> inside the loop is sure to take what <paramref name="thrower"/> throws, so the loop goes
    /// on after it: one with no filter, of the thrown type or of a base of it.</summary>
    private bool IsTaken(SyntaxNode thrower, ExpressionSyntax? thrown)
    {
        var type = thrown is not null
            ? semantics.GetType(thrown)
            // `throw;` throws again what the `catch` around it took.
            : thrower.FirstAncestorOrSelf<CatchClauseSyntax>()?.Declaration is { } taken ? semantics.GetType(taken.Type) : null;
        return thrower.Ancestors().TakeWhile(ancestor => ancestor != loop).OfType<TryStatementSyntax>()
            .Where(guarded => guarded.Block.Span.Contains(thrower.Span))
            .SelectMany(guarded => guarded.Catches)
            .Any(clause => clause.Filter is null && Takes(clause.Declaration, type));
    }

    private bool Takes(CatchDeclarationSyntax? declared, ITypeSymbol? thrown)
    {
        if (declared is null || semantics.GetType(declared.Type) is not { } taken) return declared is null;
        if (taken.ToDisplayString() == "System.Exception") return true;
        for (var at = thrown; at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at, taken)) return true;
        return false;
    }
}
