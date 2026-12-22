namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One step's recalculation (#989): the cells the step leaves to settle, taken one at a time in Kahn's order, from a
/// queue and a counter of the cells each still waits for, and no step of it a recursion, since a chain of a hundred
/// thousand cells is a hundred thousand levels. A cell is evaluated as the walk reaches it, and only when it holds its
/// value does it release what follows it. When the queue is empty and cells are left, some of them name each other in a
/// ring (<see cref="FormulaCycles"/>). Only what a formula reads makes a cycle, as in Excel, <c>=IF(TRUE,1,B1)</c> being 1
/// in B1, so the cells of a ring are let go and evaluated, each waiting only for the cells it reads. Those that wait for
/// each other still are a cycle: they hold 0, as Excel shows them, and release the others.
/// </summary>
/// <remarks>
/// <para>
/// A volatile formula may read cells it does not name (<c>OFFSET</c>, <c>INDIRECT</c>), which no edge puts before it, and
/// one let go from a ring is evaluated before cells it does name. So while either is evaluated, each cell it reads
/// is asked of the walk first; where the walk still owes it, the answer is
/// dropped, the formula waits for those cells, all of a range at once, as if it had named them, and it is evaluated again
/// when they hold their values. Nothing is guessed: what chose the reference was read before it, from cells that hold
/// their final values, and every cell the step will change is in the walk before the first is evaluated, so a cell that is
/// not owed is not going to change.
/// </para>
/// <para>
/// Which cells are on a cycle does not depend on the order they were typed in, so a ring is looked at only when every cell
/// before it holds its value, and its cells with it: with <c>=C1+B1</c> in C1 and <c>=C1</c> in B1, C1 waits for itself and
/// never comes to read B1, and both are on the cycle, as they are with <c>=B1+C1</c>. A cell whose references are computed
/// names them only when it is evaluated, so one that then waits for a cell of another group holds what follows it for the
/// next round, which sees the larger ring: with <c>=A1</c> in A1, <c>=C1+B1</c> in C1 and <c>=INDIRECT("C1")+A1</c> in B1,
/// A1 is found first and then C1 with B1. The first group of a round has nothing before it, so each round settles a cell.
/// </para>
/// </remarks>
internal sealed class FormulaWalk
{
    private readonly FormulaGraph _graph;
    private readonly FormulaEvaluator _evaluator;
    private readonly SheetRecalculation _step;

    /// <summary>What every evaluation of this walk reads: the clock, the dice and the cells still owed.</summary>
    private readonly FormulaStep _evaluation;

    /// <summary>The cells this walk settles.</summary>
    private readonly List<FormulaVertex> _cone;

    /// <summary>The cells of a range the walk still owes, as the evaluation of a formula asks whose cells are not all
    /// before it.</summary>
    private readonly Func<SheetRange, IReadOnlyList<CellRef>> _owed;

    private readonly List<FormulaVertex> _followers = new();

    /// <summary>The cells that wait for nothing, in the order they are evaluated; one that waited is in it again.</summary>
    private readonly List<FormulaVertex> _ready = new();

    /// <summary>How far the walk got in <see cref="_ready"/>.</summary>
    private int _next;

    /// <summary>How many cells hold no value of this walk yet.</summary>
    private int _left;

    /// <summary>The cells found on a cycle.</summary>
    private readonly List<FormulaVertex> _cyclic = new();

    /// <summary>The groups still to be looked at in this round, the last one first: no other comes before it.</summary>
    private readonly List<FormulaCycleGroup> _groups = new();

    /// <summary>The searches of all the cells left so far.</summary>
    private int _round;

    /// <summary>How many formulas the walk has evaluated, one that waited again each time.</summary>
    private int _evaluated;

    public FormulaWalk(FormulaGraph graph, FormulaEvaluator evaluator, SheetRecalculation step, Func<double> dice)
    {
        _graph = graph;
        _evaluator = evaluator;
        _step = step;
        _evaluation = new FormulaStep(() => step.Now, dice);
        _cone = graph.Cone(step);
        _owed = area => _graph.Owed(area, _cone);
        _left = _cone.Count;
    }

    public void Run()
    {
        foreach (var vertex in _cone)
            if (vertex.Pending == 0) _ready.Add(vertex);
        Drain();

        while (_left > 0)
        {
            _round++;
            Regroup(_cone);
            while (_groups.Count > 0)
            {
                var group = _groups[_groups.Count - 1];
                _groups.RemoveAt(_groups.Count - 1);
                Untie(group);
            }
        }
        _graph.Keep(_cyclic);
    }

    /// <summary>Puts the groups of those of <paramref name="cells"/> that still wait before the ones to be looked at.</summary>
    private void Regroup(List<FormulaVertex> cells)
    {
        foreach (var group in _graph.Groups(cells, _evaluated)) _groups.Add(group);
    }

    /// <summary>Settles the cells of a group that wait for each other, once each has been evaluated with what comes before
    /// the group in place, and until then lets them go and looks at them again.</summary>
    private void Untie(FormulaCycleGroup group)
    {
        var left = new List<FormulaVertex>();
        var held = !group.IsRing;
        var changed = false;
        foreach (var vertex in group.Cells)
        {
            if (vertex.Pending <= 0) continue;
            left.Add(vertex);
            if (vertex.Held == _round) held = true;
            if (vertex.Evaluated > group.Evaluated) changed = true;
        }
        if (held)
        {
            foreach (var vertex in left) Hold(vertex);
            return;
        }
        foreach (var vertex in left)
        {
            if (_graph.IsLoose(vertex)) continue;
            _graph.Loosen(vertex);
            _ready.Add(vertex);
            changed = true;
        }
        if (changed)
        {
            Drain();
            Regroup(left);
            return;
        }
        foreach (var vertex in left)
        {
            vertex.Pending = 0;
            Settle(vertex, Circular(vertex));
        }
        foreach (var vertex in left) Release(vertex);
        Drain();
    }

    /// <summary>Leaves the cells that follow <paramref name="vertex"/>, which still waits, for the next round.</summary>
    private void Hold(FormulaVertex vertex)
    {
        _followers.Clear();
        _graph.Followers(vertex, true, _followers);
        foreach (var follower in _followers) follower.Held = _round;
    }

    /// <summary>What a cell on a cycle holds, 0, once it is kept as one.</summary>
    private SheetValue Circular(FormulaVertex vertex)
    {
        vertex.Cyclic = true;
        _cyclic.Add(vertex);
        return SheetValue.FromNumber(0);
    }

    private void Drain()
    {
        while (_next < _ready.Count)
        {
            var vertex = _ready[_next];
            _next++;
            if (Evaluate(vertex) is not { } value) continue;
            Settle(vertex, value);
            Release(vertex);
        }
    }

    /// <summary>What the formula of <paramref name="vertex"/> answers, or null when it read cells the walk still owes,
    /// which it then waits for: the one place a cell is computed. An input that did not read is <c>#NAME?</c>.</summary>
    private SheetValue? Evaluate(FormulaVertex vertex)
    {
        if (vertex.Formula is not { } formula) return SheetValue.FromError(SheetError.Name);
        _evaluated++;
        vertex.Evaluated = _evaluated;
        _evaluation.Owed = vertex.Volatile || _graph.IsLoose(vertex) ? _owed : null;
        var value = _evaluator.Evaluate(formula, vertex.Cell, _evaluation);
        if (_evaluation.Awaited.Count == 0) return value;
        // A cell that waits for itself alone, and for no cell it names, is on a cycle already, and what it would read next
        // is asked of nobody, so there is nothing to wait for. One let go from a ring may have others of it on the cycle.
        if (_evaluation.Awaited.Count == 1 && _evaluation.Awaited[0].Key == vertex.Key && !_graph.IsLoose(vertex)) return Circular(vertex);
        foreach (var cell in _evaluation.Awaited)
        {
            var owed = _graph.Find(cell.Key)!;
            if (owed.Group != vertex.Group) vertex.Held = _round;
            owed.Waiting ??= new List<FormulaVertex>();
            owed.Waiting.Add(vertex);
            vertex.Pending++;
        }
        return null;
    }

    private void Settle(FormulaVertex vertex, SheetValue value)
    {
        vertex.Settled = true;
        _left--;
        _step.Hold(vertex.Cell, value);
    }

    /// <summary>Lets what waited for <paramref name="vertex"/> go on, once it holds its value.</summary>
    private void Release(FormulaVertex vertex)
    {
        _followers.Clear();
        _graph.Followers(vertex, false, _followers);
        vertex.Waiting = null;
        foreach (var follower in _followers)
        {
            if (follower.Pending <= 0) continue;
            follower.Pending--;
            if (follower.Pending == 0) _ready.Add(follower);
        }
    }
}
