using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The loop of a function that runs and that nothing leaves (#2896), found in C#'s own flow graph: blocks that lead back to
/// each other, and from which no way leads to an end of the function. The graph knows a label, a <c>goto</c>, a <c>switch</c>'s
/// <c>break</c>, what a <c>for</c> starts from and a throw written inside an expression, and a lambda's or a query's code is not
/// in it. Read over it are the things it leaves open: a condition whose answer is known, what a <c>finally</c> goes on to, what
/// a <c>catch</c> takes and what can throw at all, and a throw that only says no value is left.
/// </summary>
internal sealed class EndlessLoop
{
    private readonly ControlFlowGraph _graph;

    /// <summary>What each <c>finally</c> goes on to, by the ways that run and pass through it: the graph names the
    /// <c>finally</c> on the way, and gives its own end nowhere to go.</summary>
    private readonly Dictionary<ControlFlowRegion, HashSet<BasicBlock>> _afterFinally = [];

    private EndlessLoop(ControlFlowGraph graph) => _graph = graph;

    /// <summary>The loop of <paramref name="graph"/> that never ends, or null where each one that runs can be left.</summary>
    public static SyntaxNode? In(ControlFlowGraph graph) => new EndlessLoop(graph).Find();

    private SyntaxNode? Find()
    {
        var next = Running().ToDictionary(block => block, block => Next(block).ToHashSet());
        var before = next.SelectMany(ran => ran.Value.Select(following => (Block: ran.Key, Next: following))).ToLookup(way => way.Next, way => way.Block);
        var ending = From(next.Keys.Where(IsAnEnd), block => before[block]);
        // What never ends, without the blocks that only lead to a throw that is no way out: each one left leads to another.
        var endless = next.Keys.Where(block => !ending.Contains(block)).ToHashSet();
        while (endless.Where(block => !next[block].Overlaps(endless)).ToList() is { Count: > 0 } nowhere) endless.ExceptWith(nowhere);
        if (endless.Count == 0) return null;

        // Followed from the first of them, one comes round.
        var at = endless.MinBy(block => block.Ordinal)!;
        for (var seen = new HashSet<BasicBlock>(); seen.Add(at);) at = next[at].First(endless.Contains);
        var loop = From([at], block => next[block]);
        loop.IntersectWith(From([at], block => before[block]));
        return Written(loop);
    }

    /// <summary>Every block that runs, from the first one on.</summary>
    private HashSet<BasicBlock> Running()
    {
        var running = new HashSet<BasicBlock> { _graph.Blocks[0] };
        var waiting = new Queue<BasicBlock>(running);
        while (waiting.TryDequeue(out var block))
        {
            foreach (var way in Ways(block))
                for (var at = 0; at < way.FinallyRegions.Length; at++)
                {
                    var through = way.FinallyRegions[at];
                    var following = at + 1 < way.FinallyRegions.Length ? FirstOf(way.FinallyRegions[at + 1]) : way.Destination;
                    if (!_afterFinally.TryGetValue(through, out var after)) _afterFinally[through] = after = [];
                    if (following is null || !after.Add(following)) continue;
                    // The end of the finally leads further than it did when it was read.
                    foreach (var end in running.Where(ran => IsTheEndOf(through, ran))) waiting.Enqueue(end);
                }

            foreach (var following in Next(block).Concat(Finallies(block)))
                if (running.Add(following)) waiting.Enqueue(following);
        }

        return running;
    }

    /// <summary>The blocks <paramref name="starts"/> are, and every one they lead to.</summary>
    private static HashSet<BasicBlock> From(IEnumerable<BasicBlock> starts, Func<BasicBlock, IEnumerable<BasicBlock>> next)
    {
        var found = starts.ToHashSet();
        var waiting = new Queue<BasicBlock>(found);
        while (waiting.TryDequeue(out var block))
            foreach (var following in next(block))
                if (found.Add(following)) waiting.Enqueue(following);
        return found;
    }

    /// <summary>The blocks that can run right after <paramref name="block"/>.</summary>
    private IEnumerable<BasicBlock> Next(BasicBlock block)
    {
        foreach (var way in Ways(block))
            if (way.FinallyRegions is [var through, ..]) yield return FirstOf(through);
            else if ((way.Destination ?? Taker(block, way)) is { } next) yield return next;
        foreach (var region in Around(block).Where(region => IsTheEndOf(region, block)))
            foreach (var next in _afterFinally.GetValueOrDefault(region) ?? []) yield return next;
        if (CanThrow(block))
            foreach (var handler in Guards(block).SelectMany(Handlers)) yield return handler;
    }

    /// <summary>Whether the function ends at <paramref name="block"/>: it returns there, or throws what no <c>catch</c> of its
    /// own is sure to take. A throw in a <c>catch</c>'s filter is none, which C# reads as a filter that answers false.</summary>
    private bool IsAnEnd(BasicBlock block) => block.Kind is BasicBlockKind.Exit
        || Ways(block).Any(way => way.Destination is null && way.Semantics switch
        {
            ControlFlowBranchSemantics.StructuredExceptionHandling => false,
            ControlFlowBranchSemantics.Throw or ControlFlowBranchSemantics.Rethrow =>
                !IsInAFilter(block) && !SaysNoValueIsLeft(block.BranchValue) && Taker(block, way) is null,
            _ => true,
        });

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
    /// <c>switch</c>'s <c>case</c>, and a pattern or a type whose answer is known.</summary>
    private static bool? Answer(IOperation? condition) => condition switch
    {
        { ConstantValue: { HasValue: true, Value: bool known } } => known,
        IBinaryOperation
        {
            OperatorKind: BinaryOperatorKind.Equals, OperatorMethod: null,
            LeftOperand.ConstantValue: { HasValue: true, Value: var left },
            RightOperand.ConstantValue: { HasValue: true, Value: var right },
        } => Equals(left, right),
        IIsPatternOperation asked => Matches(asked.Value.ConstantValue, asked.Pattern),
        IIsTypeOperation asked when IsAlways(asked.ValueOperand.Type, asked.TypeOperand) => !asked.IsNegated,
        _ => null,
    };

    /// <summary>Whether a pattern always takes a value, or never does: one every value is of, and a constant asked of another.</summary>
    private static bool? Matches(Optional<object?> value, IPatternOperation pattern)
    {
        switch (pattern)
        {
            case IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: var asked } } when value.HasValue:
                return Equals(value.Value, asked);
            case IRelationalPatternOperation { Value.ConstantValue: { HasValue: true, Value: var asked }, OperatorKind: var kind } when value.HasValue:
                return Compares(value.Value, kind, asked);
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

    /// <summary>What a relational pattern answers of a constant. A null and a NaN are on neither side of any value.</summary>
    private static bool? Compares(object? value, BinaryOperatorKind kind, object? asked)
    {
        if (value is null or double.NaN or float.NaN) return false;
        if (value is not IComparable known || value.GetType() != asked?.GetType()) return null;
        var order = known.CompareTo(asked);
        return kind switch
        {
            BinaryOperatorKind.LessThan => order < 0,
            BinaryOperatorKind.LessThanOrEqual => order <= 0,
            BinaryOperatorKind.GreaterThan => order > 0,
            BinaryOperatorKind.GreaterThanOrEqual => order >= 0,
            _ => null,
        };
    }

    private static bool TakesEveryValue(IPatternOperation pattern) => pattern switch
    {
        IDiscardPatternOperation or IDeclarationPatternOperation { MatchesNull: true } => true,
        IDeclarationPatternOperation { InputType: var asked, MatchedType: var matched } => IsAlways(asked, matched),
        ITypePatternOperation { InputType: var asked, MatchedType: var matched } => IsAlways(asked, matched),
        IRecursivePatternOperation { InputType: var asked, MatchedType: var matched } parts => IsAlways(asked, matched)
            && parts.DeconstructionSubpatterns.All(TakesEveryValue) && parts.PropertySubpatterns.All(part => TakesEveryValue(part.Pattern)),
        _ => false,
    };

    /// <summary>Whether every value of <paramref name="asked"/> is one of <paramref name="matched"/>, a null being of none.</summary>
    private static bool IsAlways(ITypeSymbol? asked, ITypeSymbol? matched) =>
        asked is { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T }
        && SymbolEqualityComparer.Default.Equals(asked, matched);

    /// <summary>
    /// Whether a throw is the arm that closes a <c>switch</c> expression (<c>_ =&gt; throw …</c>), or the one C# writes where no
    /// arm does. It says that no value is left, so a loop whose only way out is that one is refused with a name, where a tab
    /// that hung would say nothing.
    /// </summary>
    private bool SaysNoValueIsLeft(IOperation? thrown) =>
        thrown is IObjectCreationOperation or IInvalidOperation && thrown is { IsImplicit: true, Syntax: SwitchExpressionSyntax }
        || thrown?.Syntax.FirstAncestorOrSelf<SyntaxNode>(node => node is ThrowExpressionSyntax or StatementSyntax)
            is ThrowExpressionSyntax { Parent: SwitchExpressionArmSyntax { WhenClause: null } arm }
        && _graph.OriginalOperation.SemanticModel?.GetOperation(arm) is ISwitchExpressionArmOperation { Pattern: var closing }
        && Matches(default, closing) is true;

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
                thrown = Around(block).FirstOrDefault(region => region.Kind is ControlFlowRegionKind.Catch)?.ExceptionType;
                break;
            default:
                return null;
        }

        return Guards(block).SelectMany(guard => guard.EnclosingRegion!.NestedRegions)
            .FirstOrDefault(handler => handler.Kind is ControlFlowRegionKind.Catch && Takes(handler.ExceptionType, thrown)) is { } taker
            ? FirstOf(taker)
            : null;
    }

    private static bool Takes(ITypeSymbol? taken, ITypeSymbol? thrown)
    {
        if (taken is null || taken.SpecialType is SpecialType.System_Object || ExceptionTypes.IsRoot(taken)) return true;
        for (var at = thrown; at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at, taken)) return true;
        return false;
    }

    /// <summary>Whether something <paramref name="block"/> runs may throw, for a <c>catch</c> around it to take: a method it
    /// calls, whose code is not read, and everything else that is not known to be safe.</summary>
    private static bool CanThrow(BasicBlock block) => Runs(block).SelectMany(run => run.DescendantsAndSelf()).Any(run => !IsSafe(run));

    private static bool IsSafe(IOperation operation) => operation switch
    {
        { ConstantValue.HasValue: true } => true,
        IBinaryOperation { OperatorMethod: null, IsChecked: false, OperatorKind: not (BinaryOperatorKind.Divide or BinaryOperatorKind.Remainder) } asked =>
            IsPlain(asked.LeftOperand.Type) && IsPlain(asked.RightOperand.Type),
        IUnaryOperation { OperatorMethod: null, IsChecked: false, Type: var type } => IsPlain(type),
        IIncrementOrDecrementOperation { OperatorMethod: null, IsChecked: false, Type: var type } => IsPlain(type),
        ICompoundAssignmentOperation { OperatorMethod: null, IsChecked: false, OperatorKind: not (BinaryOperatorKind.Divide or BinaryOperatorKind.Remainder) } asked =>
            IsPlain(asked.Target.Type) && IsPlain(asked.Value.Type),
        IConversionOperation { OperatorMethod: null, IsChecked: false } asked => asked.IsImplicit || (IsPlain(asked.Type) && IsPlain(asked.Operand.Type)),
        IFieldReferenceOperation { Instance: null or IInstanceReferenceOperation } => true,
        // What a `throw` throws is asked of the throw.
        IObjectCreationOperation { Type: { } made } => ExceptionTypes.IsRoot(made) || ExceptionTypes.Is(made),
        ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation or IDefaultValueOperation or IDiscardOperation
            or IFlowCaptureOperation or IFlowCaptureReferenceOperation or IFlowAnonymousFunctionOperation or IDelegateCreationOperation
            or ISimpleAssignmentOperation or IExpressionStatementOperation or IReturnOperation or IIsNullOperation or IIsTypeOperation
            or IArgumentOperation or ITupleOperation => true,
        _ => false,
    };

    /// <summary>Whether what C# does to a value of <paramref name="type"/> cannot throw: a number but a decimal, a bool, a char and
    /// an enum.</summary>
    private static bool IsPlain(ITypeSymbol? type) =>
        type is { TypeKind: TypeKind.Enum } or { SpecialType: >= SpecialType.System_Boolean and <= SpecialType.System_Double and not SpecialType.System_Decimal };

    private static IEnumerable<IOperation> Runs(BasicBlock block) => block.BranchValue is { } value ? block.Operations.Append(value) : block.Operations;

    private static bool IsInAFilter(BasicBlock block) => Around(block).Any(region => region.Kind is ControlFlowRegionKind.Filter);

    /// <summary>The <c>try</c>s a block is in that have a <c>catch</c>, innermost first.</summary>
    private static IEnumerable<ControlFlowRegion> Guards(BasicBlock block) =>
        Around(block).Where(region => region is { Kind: ControlFlowRegionKind.Try, EnclosingRegion.Kind: ControlFlowRegionKind.TryAndCatch });

    /// <summary>Where each <c>catch</c> of a <c>try</c> starts, its filter first.</summary>
    private IEnumerable<BasicBlock> Handlers(ControlFlowRegion guard) => guard.EnclosingRegion!.NestedRegions
        .Where(region => region.Kind is ControlFlowRegionKind.Catch or ControlFlowRegionKind.FilterAndHandler).Select(FirstOf);

    /// <summary>Where the <c>finally</c> of each <c>try</c> a block is in starts, which runs too where the block throws.</summary>
    private IEnumerable<BasicBlock> Finallies(BasicBlock block) => Around(block)
        .Where(region => region is { Kind: ControlFlowRegionKind.Try, EnclosingRegion.Kind: ControlFlowRegionKind.TryAndFinally })
        .Select(region => FirstOf(region.EnclosingRegion!.NestedRegions.Single(nested => nested.Kind is ControlFlowRegionKind.Finally)));

    /// <summary>Whether <paramref name="block"/> is where the <c>finally</c> <paramref name="region"/> ends: the innermost one
    /// around a block that leaves by the graph's own way out of a <c>finally</c>.</summary>
    private static bool IsTheEndOf(ControlFlowRegion region, BasicBlock block) =>
        region.Kind is ControlFlowRegionKind.Finally
        && Ways(block).Any(way => way.Semantics is ControlFlowBranchSemantics.StructuredExceptionHandling)
        && Around(block).First(around => around.Kind is ControlFlowRegionKind.Finally or ControlFlowRegionKind.Filter) == region;

    private BasicBlock FirstOf(ControlFlowRegion region) => _graph.Blocks[region.FirstBlockOrdinal];

    /// <summary>The regions a block is in, innermost first. They stop at the graph's own root: a local function's has the region
    /// that declares it around it, whose blocks are of the graph around.</summary>
    private static IEnumerable<ControlFlowRegion> Around(BasicBlock block)
    {
        for (var region = block.EnclosingRegion; region is { Kind: not ControlFlowRegionKind.Root }; region = region.EnclosingRegion!) yield return region;
    }

    /// <summary>The statement the loop is written as, the one that holds all it runs, or what it runs first where a <c>goto</c>
    /// makes it.</summary>
    private SyntaxNode Written(HashSet<BasicBlock> loop)
    {
        var nodes = loop.OrderBy(block => block.Ordinal).SelectMany(Runs).Select(operation => operation.Syntax).ToList();
        if (nodes is not [var first, ..]) return _graph.OriginalOperation.Syntax;
        return first.Ancestors().FirstOrDefault(node => node is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax
                                                        && nodes.TrueForAll(run => node.Span.Contains(run.Span)))
            ?? first;
    }
}
