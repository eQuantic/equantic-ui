namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One step's recalculation (#989): the cells the step leaves to settle, taken one at a time in Kahn's order, from a
/// queue and a counter of the cells each still waits for, and no step of it a recursion, since a chain of a hundred
/// thousand cells is a hundred thousand levels. A cell is evaluated as the walk reaches it, and only when it holds its
/// value does it release what follows it. When the queue is empty and cells are left, they are on a cycle or behind
/// one: those on a cycle hold 0, as Excel shows them, and release the others.
/// </summary>
internal sealed class FormulaWalk
{
    private readonly FormulaGraph _graph;
    private readonly FormulaEvaluator _evaluator;
    private readonly SheetRecalculation _step;

    /// <summary>What every evaluation of this walk reads: the clock, the dice and the cells still owed.</summary>
    private readonly FormulaStep _evaluation;

    private readonly List<FormulaVertex> _followers = new();

    /// <summary>The cells that wait for nothing, in the order they are settled.</summary>
    private readonly List<FormulaVertex> _ready = new();

    /// <summary>How far the walk got in <see cref="_ready"/>.</summary>
    private int _settled;

    public FormulaWalk(FormulaGraph graph, FormulaEvaluator evaluator, SheetRecalculation step, Func<double> dice)
    {
        _graph = graph;
        _evaluator = evaluator;
        _step = step;
        _evaluation = new FormulaStep(() => step.Now, dice);
    }

    public void Run()
    {
        var cone = _graph.Cone(_step);
        foreach (var vertex in cone)
            if (vertex.Pending == 0) _ready.Add(vertex);
        Drain();

        var cyclic = new List<FormulaVertex>();
        if (_ready.Count < cone.Count)
        {
            cyclic = _graph.CyclesOf(cone);
            foreach (var vertex in cyclic)
            {
                vertex.Cyclic = true;
                _step.Hold(vertex.Cell, SheetValue.FromNumber(0));
            }
            foreach (var vertex in cyclic) Release(vertex);
            Drain();
        }
        _graph.Keep(cyclic);
    }

    private void Drain()
    {
        while (_settled < _ready.Count)
        {
            var vertex = _ready[_settled];
            _settled++;
            Settle(vertex);
            Release(vertex);
        }
    }

    /// <summary>Evaluates the formula of <paramref name="vertex"/> and holds its value: the one place a cell is
    /// computed. An input that did not read is <c>#NAME?</c>.</summary>
    private void Settle(FormulaVertex vertex)
    {
        _evaluation.Begin();
        _step.Hold(vertex.Cell, vertex.Formula is { } formula
            ? _evaluator.Evaluate(formula, vertex.Cell)
            : SheetValue.FromError(SheetError.Name));
    }

    /// <summary>Lets what waited for <paramref name="vertex"/> go on, once it holds its value.</summary>
    private void Release(FormulaVertex vertex)
    {
        _followers.Clear();
        _graph.Followers(vertex, _followers);
        foreach (var follower in _followers)
        {
            if (follower.Cyclic || follower.Pending <= 0) continue;
            follower.Pending--;
            if (follower.Pending == 0) _ready.Add(follower);
        }
    }
}
