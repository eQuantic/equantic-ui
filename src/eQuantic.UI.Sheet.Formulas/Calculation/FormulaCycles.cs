namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Finds the cells that are on a cycle among the cells a walk could not order (#989): a cell that reads itself, or is read
/// by what it reads. What stays behind an ordering is those cells and what follows them, and only the first are on a
/// cycle: <c>=A1+1</c> in C1 follows a cycle of A1 and B1 and is calculated as Excel calculates it, from the 0 they hold.
/// Tarjan's strongly connected components, with a stack of its own for the depth-first walk: a ring of a hundred
/// thousand cells is a hundred thousand levels deep, and the browser's stack holds about ten thousand.
/// </summary>
/// <remarks>
/// A cell whose references are computed names them only when it is evaluated, so while one waits behind a cycle its own
/// edges are not known, and a cycle that reads it may be larger than it looks. A cycle is found only when no such cell
/// is before it, and the walk asks again once those have been evaluated: with <c>=A1</c> in A1, <c>=C1+B1</c> in C1 and
/// <c>=INDIRECT("C1")+A1</c> in B1, A1 is found first and C1 with B1, whichever was typed before. The first cycle there
/// is has no such cell before it, so each asking finds one at least.
/// </remarks>
internal sealed class FormulaCycles
{
    private readonly FormulaGraph _graph;
    private readonly List<FormulaVertex> _open = new();
    private readonly List<FormulaVertex> _path = new();
    private readonly List<List<FormulaVertex>> _followers = new();
    private readonly List<int> _next = new();

    /// <summary>The cells on no cycle whose references are computed, then every cell that follows one of them.</summary>
    private readonly List<FormulaVertex> _behind = new();

    private int _order;

    /// <summary>The <see cref="FormulaVertex.Visit"/> of a cell that is in <see cref="_behind"/>.</summary>
    private const int Behind = -2;

    public FormulaCycles(FormulaGraph graph) => _graph = graph;

    /// <summary>The cells of <paramref name="cone"/> that are on a cycle no computed reference may still change, given that
    /// those whose <see cref="FormulaVertex.Pending"/> is above zero are the ones no ordering reached.</summary>
    public List<FormulaVertex> Find(List<FormulaVertex> cone)
    {
        var found = new List<FormulaVertex>();
        foreach (var vertex in cone) vertex.Visit = -1;
        _behind.Clear();
        _order = 0;
        foreach (var start in cone)
        {
            if (start.Pending <= 0 || start.Visit >= 0) continue;
            Enter(start);
            while (_path.Count > 0) Step(found);
        }
        if (_behind.Count == 0) return found;
        Follow();
        var certain = new List<FormulaVertex>();
        foreach (var vertex in found)
            if (vertex.Visit != Behind) certain.Add(vertex);
        return certain;
    }

    /// <summary>Adds to <see cref="_behind"/> every cell that follows one in it.</summary>
    private void Follow()
    {
        var followers = new List<FormulaVertex>();
        foreach (var vertex in _behind) vertex.Visit = Behind;
        for (var at = 0; at < _behind.Count; at++)
        {
            followers.Clear();
            _graph.Followers(_behind[at], followers);
            foreach (var follower in followers)
            {
                if (follower.Pending <= 0 || follower.Visit == Behind) continue;
                follower.Visit = Behind;
                _behind.Add(follower);
            }
        }
    }

    private void Enter(FormulaVertex vertex)
    {
        vertex.Visit = _order;
        vertex.Low = _order;
        _order++;
        vertex.OnStack = true;
        _open.Add(vertex);
        var followers = new List<FormulaVertex>();
        _graph.Followers(vertex, followers);
        _path.Add(vertex);
        _followers.Add(followers);
        _next.Add(0);
    }

    /// <summary>Takes the next edge of the vertex the walk is at, or leaves the vertex when it has none.</summary>
    private void Step(List<FormulaVertex> found)
    {
        var top = _path.Count - 1;
        var vertex = _path[top];
        var followers = _followers[top];
        var at = _next[top];
        if (at < followers.Count)
        {
            _next[top] = at + 1;
            var next = followers[at];
            if (next.Pending <= 0) return;
            if (next.Visit < 0) Enter(next);
            else if (next.OnStack) vertex.Low = Math.Min(vertex.Low, next.Visit);
            return;
        }
        if (vertex.Low == vertex.Visit) Close(vertex, followers, found);
        _path.RemoveAt(top);
        _followers.RemoveAt(top);
        _next.RemoveAt(top);
        if (_path.Count > 0)
        {
            var parent = _path[_path.Count - 1];
            parent.Low = Math.Min(parent.Low, vertex.Low);
        }
    }

    /// <summary>The cells above <paramref name="root"/> on the stack are its component: more than one, or one that reads
    /// itself, is a cycle.</summary>
    private void Close(FormulaVertex root, List<FormulaVertex> followers, List<FormulaVertex> found)
    {
        var component = new List<FormulaVertex>();
        while (true)
        {
            var member = _open[_open.Count - 1];
            _open.RemoveAt(_open.Count - 1);
            member.OnStack = false;
            component.Add(member);
            if (ReferenceEquals(member, root)) break;
        }
        if (component.Count == 1 && !followers.Contains(root))
        {
            if (root.Volatile) _behind.Add(root);
            return;
        }
        foreach (var member in component) found.Add(member);
    }
}
