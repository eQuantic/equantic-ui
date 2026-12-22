namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One step's recalculation (#989): the cells the step leaves to settle, taken one at a time in Kahn's order, from a
/// queue and a counter of the cells each still waits for, and no step of it a recursion, since a chain of a hundred
/// thousand cells is a hundred thousand levels. A cell is evaluated as the walk reaches it, and only when it holds its
/// value does it release what follows it. When the queue is empty and cells are left, they are on a cycle or behind
/// one: those on a cycle hold 0, as Excel shows them, and release the others.
/// </summary>
/// <remarks>
/// A volatile formula may read cells it does not name (<c>OFFSET</c>, <c>INDIRECT</c>), which no edge puts before it. So
/// while one is evaluated, each cell it reads is asked of the walk first; where the walk still owes it, the answer is
/// dropped, the formula waits for those cells, all of a range at once, as if it had named them, and it is evaluated again
/// when they hold their values. Nothing is guessed: what chose the reference was read before it, from cells that hold
/// their final values, and every cell the step will change is in the walk before the first is evaluated, so a cell that is
/// not owed is not going to change.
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

    /// <summary>The cells of a range the walk still owes, as the evaluation of a volatile formula asks.</summary>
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

        // What a cycle releases may find, through a reference it computes, that it is on another one, so a cycle with
        // such a cell before it is left for the next round.
        while (_left > 0)
        {
            var found = _graph.CyclesOf(_cone);
            foreach (var vertex in found)
            {
                vertex.Pending = 0;
                Settle(vertex, Circular(vertex));
            }
            foreach (var vertex in found) Release(vertex);
            Drain();
        }
        _graph.Keep(_cyclic);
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
        _evaluation.Owed = vertex.Volatile ? _owed : null;
        var value = _evaluator.Evaluate(formula, vertex.Cell, _evaluation);
        if (_evaluation.Awaited.Count == 0) return value;
        // A cell that waits for itself alone is on a cycle already, and what it would read next is asked of nobody, so
        // there is nothing to wait for.
        if (_evaluation.Awaited.Count == 1 && _evaluation.Awaited[0].Key == vertex.Key) return Circular(vertex);
        foreach (var cell in _evaluation.Awaited)
        {
            var owed = _graph.Find(cell.Key)!;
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
        _graph.Followers(vertex, _followers);
        vertex.Waiting = null;
        foreach (var follower in _followers)
        {
            if (follower.Pending <= 0) continue;
            follower.Pending--;
            if (follower.Pending == 0) _ready.Add(follower);
        }
    }
}
