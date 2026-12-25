using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The loop of a function that runs and that nothing leaves (#2896), found in C#'s own flow graph: blocks that lead back to
/// each other, with no way from one of them to anywhere else. The graph knows a label, a <c>goto</c>, a <c>switch</c>'s
/// <c>break</c>, what a <c>for</c> starts from and a throw written inside an expression, and a lambda's or a query's code is not
/// in it. Read over it are the three things it leaves open: a condition whose answer is known, what a <c>catch</c> takes, and a
/// throw that only says no value is left.
/// </summary>
internal sealed class EndlessLoop
{
    private readonly ControlFlowGraph _graph;

    /// <summary>The blocks that only lead to a throw that is no way out.</summary>
    private readonly HashSet<BasicBlock> _nowhere = [];

    private EndlessLoop(ControlFlowGraph graph)
    {
        _graph = graph;
        while (graph.Blocks.FirstOrDefault(block => !_nowhere.Contains(block) && Ways(block).ToList() is { Count: > 0 } ways
                                                    && ways.All(way => GoesNowhere(block, way))) is { } found)
            _nowhere.Add(found);
    }

    /// <summary>The loop of <paramref name="graph"/> that never ends, or null where each one that runs can be left.</summary>
    public static SyntaxNode? In(ControlFlowGraph graph) => new EndlessLoop(graph).Find();

    private SyntaxNode? Find()
    {
        var running = After(_graph.Blocks[0], block => [.. Next(block), .. Finallies(block)]);
        var after = running.ToDictionary(block => block, block => After(block, Next));
        foreach (var block in _graph.Blocks.Where(running.Contains))
        {
            var loop = after[block].Where(other => after[other].Contains(block)).ToHashSet();
            if (loop.Count > 0 && !loop.Any(inside => IsLeftFrom(inside, loop))) return Written(loop);
        }

        return null;
    }

    /// <summary>Every block that can run after <paramref name="start"/>, which is one of them where it is in a loop.</summary>
    private static HashSet<BasicBlock> After(BasicBlock start, Func<BasicBlock, IEnumerable<BasicBlock>> next)
    {
        var found = new HashSet<BasicBlock>();
        var waiting = new Queue<BasicBlock>([start]);
        while (waiting.TryDequeue(out var block))
            foreach (var following in next(block))
                if (found.Add(following)) waiting.Enqueue(following);
        return found;
    }

    private IEnumerable<BasicBlock> Next(BasicBlock block) =>
        [.. Ways(block).Select(way => way.Destination).OfType<BasicBlock>(), .. Guards(block).SelectMany(Handlers)];

    /// <summary>The ways out of a block that can be taken: one where its condition's answer is known.</summary>
    private static IEnumerable<ControlFlowBranch> Ways(BasicBlock block)
    {
        var answer = block.ConditionKind is ControlFlowConditionKind.None ? null : Answer(block.BranchValue);
        var jumps = block.ConditionKind is ControlFlowConditionKind.WhenTrue;
        if (block.ConditionalSuccessor is { } jump && answer != !jumps) yield return jump;
        if (block.FallThroughSuccessor is { } through && (block.ConditionKind is ControlFlowConditionKind.None || answer != jumps))
            yield return through;
    }

    /// <summary>What a condition always answers: a constant, one compared with another, which is how the graph writes a
    /// <c>switch</c>'s <c>case</c>, and a pattern whose answer is known.</summary>
    private static bool? Answer(IOperation? condition) => condition switch
    {
        { ConstantValue: { HasValue: true, Value: bool known } } => known,
        IBinaryOperation
        {
            OperatorKind: BinaryOperatorKind.Equals,
            LeftOperand.ConstantValue: { HasValue: true, Value: var left },
            RightOperand.ConstantValue: { HasValue: true, Value: var right },
        } => Equals(left, right),
        IIsPatternOperation asked => Matches(asked.Value.ConstantValue, asked.Pattern),
        _ => null,
    };

    /// <summary>Whether a pattern always takes a value, or never does: one every value is of, and a constant asked of another.</summary>
    private static bool? Matches(Optional<object?> value, IPatternOperation pattern)
    {
        switch (pattern)
        {
            case IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: var asked } } when value.HasValue:
                return Equals(value.Value, asked);
            case INegatedPatternOperation { Pattern: var negated }:
                return !Matches(value, negated);
            case IBinaryPatternOperation { LeftPattern: var left, RightPattern: var right, OperatorKind: var kind }:
                var settles = kind is BinaryOperatorKind.Or;
                var (first, second) = (Matches(value, left), Matches(value, right));
                return first == settles || second == settles ? settles : first is null || second is null ? null : !settles;
            default:
                return TakesEveryValue(pattern) ? true : null;
        }
    }

    private static bool TakesEveryValue(IPatternOperation pattern) => pattern switch
    {
        IDiscardPatternOperation or IDeclarationPatternOperation { MatchesNull: true } => true,
        IRecursivePatternOperation { DeconstructionSubpatterns.IsEmpty: true, PropertySubpatterns.IsEmpty: true, InputType: var asked } recursive =>
            asked is { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T }
            && SymbolEqualityComparer.Default.Equals(asked, recursive.MatchedType),
        _ => false,
    };

    /// <summary>Whether <paramref name="block"/>, one of <paramref name="loop"/>'s, can be the last of them to run.</summary>
    private bool IsLeftFrom(BasicBlock block, HashSet<BasicBlock> loop) =>
        Ways(block).Any(way => !GoesNowhere(block, way) && ((way.Destination ?? Taker(block, way)) is not { } next || !loop.Contains(next)))
        || Guards(block).Where(guard => IsInside(guard, loop)).SelectMany(Handlers)
            .Any(handler => !loop.Contains(handler) && !_nowhere.Contains(handler));

    /// <summary>Whether the loop runs a <c>try</c> each time round. What a method it calls throws is not known, so a
    /// <c>catch</c> of its own that leaves is a way out, and one written around the whole loop is none.</summary>
    private static bool IsInside(ControlFlowRegion guard, HashSet<BasicBlock> loop) =>
        loop.Any(block => block.Ordinal < guard.FirstBlockOrdinal || block.Ordinal > guard.LastBlockOrdinal
                          || Ways(block).Any(way => way.Destination is { } next && loop.Contains(next) && way.LeavingRegions.Contains(guard)));

    /// <summary>Whether a way with no block at its end leads out of nothing: a throw that says no value is left, one of a
    /// <c>catch</c>'s filter, which C# reads as a filter that answers false, and that answer.</summary>
    private bool GoesNowhere(BasicBlock block, ControlFlowBranch way) => way.Destination is { } next
        ? _nowhere.Contains(next)
        : way.Semantics switch
        {
            ControlFlowBranchSemantics.StructuredExceptionHandling => IsInAFilter(block),
            ControlFlowBranchSemantics.Throw => IsInAFilter(block) || SaysNoValueIsLeft(block.BranchValue!),
            _ => false,
        };

    /// <summary>
    /// Whether a throw is the arm that closes a <c>switch</c> expression (<c>_ =&gt; throw …</c>), or the one C# writes where no
    /// arm does. It says that no value is left, so a loop whose only way out is that one is refused with a name, where a tab
    /// that hung would say nothing.
    /// </summary>
    private bool SaysNoValueIsLeft(IOperation thrown) =>
        thrown is { IsImplicit: true, Syntax: SwitchExpressionSyntax }
        || thrown.Syntax.FirstAncestorOrSelf<SyntaxNode>(node => node is ThrowExpressionSyntax or StatementSyntax)
            is ThrowExpressionSyntax { Parent: SwitchExpressionArmSyntax { WhenClause: null } arm }
        && _graph.OriginalOperation.SemanticModel?.GetOperation(arm) is ISwitchExpressionArmOperation { Pattern: var closing } && TakesEveryValue(closing);

    /// <summary>What runs after a block that throws, where a <c>catch</c> is sure to take it: one with no filter, of the thrown
    /// type or of a base of it.</summary>
    private BasicBlock? Taker(BasicBlock block, ControlFlowBranch way)
    {
        ITypeSymbol? thrown;
        switch (way.Semantics)
        {
            case ControlFlowBranchSemantics.Throw:
                thrown = block.BranchValue is IConversionOperation { IsImplicit: true, Operand: var made } ? made.Type : block.BranchValue?.Type;
                break;
            // `throw;` throws again what the `catch` around it took.
            case ControlFlowBranchSemantics.Rethrow:
                thrown = Around(block).First(region => region.Kind is ControlFlowRegionKind.Catch).ExceptionType;
                break;
            default:
                return null;
        }

        return Guards(block).SelectMany(guard => guard.EnclosingRegion!.NestedRegions)
            .FirstOrDefault(handler => handler.Kind is ControlFlowRegionKind.Catch && Takes(handler.ExceptionType, thrown)) is { } taker
            ? _graph.Blocks[taker.FirstBlockOrdinal]
            : null;
    }

    private static bool Takes(ITypeSymbol? taken, ITypeSymbol? thrown)
    {
        if (taken is null || taken.SpecialType is SpecialType.System_Object || ExceptionTypes.IsRoot(taken)) return true;
        for (var at = thrown; at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at, taken)) return true;
        return false;
    }

    private static bool IsInAFilter(BasicBlock block) => Around(block).Any(region => region.Kind is ControlFlowRegionKind.Filter);

    /// <summary>The <c>try</c>s a block is in that have a <c>catch</c>, innermost first.</summary>
    private static IEnumerable<ControlFlowRegion> Guards(BasicBlock block) =>
        Around(block).Where(region => region is { Kind: ControlFlowRegionKind.Try, EnclosingRegion.Kind: ControlFlowRegionKind.TryAndCatch });

    /// <summary>Where each <c>catch</c> of a <c>try</c> starts, its filter first.</summary>
    private IEnumerable<BasicBlock> Handlers(ControlFlowRegion guard) => guard.EnclosingRegion!.NestedRegions
        .Where(region => region.Kind is ControlFlowRegionKind.Catch or ControlFlowRegionKind.FilterAndHandler)
        .Select(region => _graph.Blocks[region.FirstBlockOrdinal]);

    /// <summary>Where the <c>finally</c> of each <c>try</c> a block is in starts, which runs and goes back to nothing the graph
    /// names.</summary>
    private IEnumerable<BasicBlock> Finallies(BasicBlock block) => Around(block)
        .Where(region => region.Kind is ControlFlowRegionKind.TryAndFinally)
        .SelectMany(region => region.NestedRegions).Where(region => region.Kind is ControlFlowRegionKind.Finally)
        .Select(region => _graph.Blocks[region.FirstBlockOrdinal]);

    private static IEnumerable<ControlFlowRegion> Around(BasicBlock block)
    {
        for (var region = block.EnclosingRegion; region is not null; region = region.EnclosingRegion) yield return region;
    }

    /// <summary>The statement the loop is written as, the one that holds all it runs, or what it runs first where a <c>goto</c>
    /// makes it.</summary>
    private SyntaxNode Written(HashSet<BasicBlock> loop)
    {
        var nodes = loop.OrderBy(block => block.Ordinal)
            .SelectMany(block => block.BranchValue is { } value ? block.Operations.Append(value) : block.Operations)
            .Select(operation => operation.Syntax).ToList();
        if (nodes is not [var first, ..]) return _graph.OriginalOperation.Syntax;
        return first.Ancestors().FirstOrDefault(node => node is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax
                                                        && nodes.TrueForAll(run => node.Span.Contains(run.Span)))
            ?? first;
    }
}
