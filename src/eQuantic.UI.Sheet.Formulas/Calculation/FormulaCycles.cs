namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Groups the cells a walk could not order with those they name or read and are named or read by in turn (#989): a cell that
/// reads itself is a ring, and so are cells that read each other. What stays behind an ordering is those rings and what
/// follows them, and only the first may be on a cycle: <c>=A1+1</c> in C1 follows a cycle of A1 and B1 and is calculated as
/// Excel calculates it, from the 0 they hold. Tarjan's strongly connected components, with a stack of its own for the
/// depth-first walk: a ring of a hundred thousand cells is a hundred thousand levels deep, and the browser's stack holds
/// about ten thousand.
/// </summary>
internal sealed class FormulaCycles
{
    private readonly FormulaGraph _graph;
    private readonly List<FormulaVertex> _open = new();
    private readonly List<FormulaVertex> _path = new();
    private readonly List<List<FormulaVertex>> _followers = new();
    private readonly List<int> _next = new();
    private int _order;

    /// <summary>The last number a search or a group was given.</summary>
    private int _numbers;

    /// <summary>The number of the search in hand, which the cells not yet in a group hold.</summary>
    private int _search;

    public FormulaCycles(FormulaGraph graph) => _graph = graph;

    /// <summary>The groups of the cells of <paramref name="cells"/> that still wait for another (their
    /// <see cref="FormulaVertex.Pending"/> is above zero), each before the groups it follows: the last is the one no other
    /// comes before. <paramref name="evaluated"/> is how many evaluations the walk has made.</summary>
    public List<FormulaCycleGroup> Groups(List<FormulaVertex> cells, int evaluated)
    {
        _numbers++;
        _search = _numbers;
        _order = 0;
        foreach (var vertex in cells)
        {
            if (vertex.Pending <= 0) continue;
            vertex.Visit = -1;
            vertex.Group = _search;
        }
        var groups = new List<FormulaCycleGroup>();
        foreach (var start in cells)
        {
            if (!IsIn(start) || start.Visit >= 0) continue;
            Enter(start);
            while (_path.Count > 0) Step(groups, evaluated);
        }
        return groups;
    }

    /// <summary>Whether the search is on the cell and has not put it in a group.</summary>
    private bool IsIn(FormulaVertex vertex) => vertex.Pending > 0 && vertex.Group == _search;

    private void Enter(FormulaVertex vertex)
    {
        vertex.Visit = _order;
        vertex.Low = _order;
        _order++;
        _open.Add(vertex);
        var followers = new List<FormulaVertex>();
        _graph.Followers(vertex, true, followers);
        _path.Add(vertex);
        _followers.Add(followers);
        _next.Add(0);
    }

    /// <summary>Takes the next edge of the vertex the search is at, or leaves the vertex when it has none.</summary>
    private void Step(List<FormulaCycleGroup> groups, int evaluated)
    {
        var top = _path.Count - 1;
        var vertex = _path[top];
        var followers = _followers[top];
        var at = _next[top];
        if (at < followers.Count)
        {
            _next[top] = at + 1;
            var next = followers[at];
            if (!IsIn(next)) return;
            if (next.Visit < 0) Enter(next);
            else vertex.Low = Math.Min(vertex.Low, next.Visit);
            return;
        }
        if (vertex.Low == vertex.Visit) groups.Add(Close(vertex, followers, evaluated));
        _path.RemoveAt(top);
        _followers.RemoveAt(top);
        _next.RemoveAt(top);
        if (_path.Count > 0)
        {
            var parent = _path[_path.Count - 1];
            parent.Low = Math.Min(parent.Low, vertex.Low);
        }
    }

    /// <summary>The cells the search came to from <paramref name="root"/> on and has not grouped are one group, a ring where
    /// they are more than one or the one follows itself.</summary>
    private FormulaCycleGroup Close(FormulaVertex root, List<FormulaVertex> followers, int evaluated)
    {
        _numbers++;
        var cells = new List<FormulaVertex>();
        while (true)
        {
            var member = _open[_open.Count - 1];
            _open.RemoveAt(_open.Count - 1);
            member.Group = _numbers;
            cells.Add(member);
            if (ReferenceEquals(member, root)) break;
        }
        return new FormulaCycleGroup(cells, cells.Count > 1 || followers.Contains(root), evaluated);
    }
}
