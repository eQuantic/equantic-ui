namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What reads what, in a sheet (#989): a vertex for each cell that holds a formula or that a formula reads, found by the
/// cell's key when a formula is bound and when a step names a changed cell, and held by object from there on, so a walk
/// follows references and never asks for a key. The order a step recalculates in is Kahn's, from a queue and a counter
/// of the cells each one still waits for, and no step of it is a recursion: a chain of a hundred thousand cells is a
/// hundred thousand levels, and a browser's stack holds about ten thousand frames.
/// </summary>
internal sealed class FormulaGraph
{
    private readonly Dictionary<long, FormulaVertex> _vertices = new();
    private readonly FormulaAreaIndex _areas = new();
    private readonly FormulaCycles _cycles;
    private readonly List<FormulaVertex> _volatile = new();
    private List<FormulaVertex> _cyclic = new();
    private int _walk;

    public FormulaGraph() => _cycles = new FormulaCycles(this);

    /// <summary>The vertex of the cell with this key, null when no formula is there and none reads it.</summary>
    public FormulaVertex? Find(long key) => _vertices.TryGetValue(key, out var vertex) ? vertex : null;

    /// <summary>
    /// What the cell holds now. What the cell read before is forgotten, a cell that holds no formula is a plain cell, and
    /// a formula is bound once: <paramref name="formula"/> is its tree, null for an input that did not read,
    /// <paramref name="claimed"/> says the cell holds one all the same.
    /// </summary>
    public void Bind(CellRef cell, bool claimed, FormulaNode? formula, FormulaReferences? reads)
    {
        var key = cell.Key;
        var vertex = Find(key);
        if (vertex is not null) Unbind(vertex);
        if (!claimed)
        {
            if (vertex is not null) Release(vertex);
            return;
        }
        vertex ??= Vertex(cell);
        vertex.Claimed = true;
        vertex.Formula = formula;
        if (reads is null) return;
        foreach (var read in reads.Cells) Read(vertex, read);
        foreach (var range in reads.Ranges)
        {
            if (range.IsSingleCell)
            {
                Read(vertex, range.TopLeft);
                continue;
            }
            var area = new FormulaArea(vertex, range);
            vertex.Areas.Add(area);
            _areas.Add(area);
        }
        if (reads.Volatile)
        {
            vertex.Volatile = true;
            _volatile.Add(vertex);
        }
    }

    private FormulaVertex Vertex(CellRef cell)
    {
        var key = cell.Key;
        var vertex = Find(key);
        if (vertex is not null) return vertex;
        vertex = new FormulaVertex(cell);
        _vertices[key] = vertex;
        return vertex;
    }

    private void Read(FormulaVertex reader, CellRef cell)
    {
        var read = Vertex(cell);
        if (read.Dependents.Add(reader)) reader.Reads.Add(read);
    }

    /// <summary>Takes the vertex out of the graph as a formula: it reads nothing, is volatile no more and is on no cycle.
    /// The cells that read it still do.</summary>
    private void Unbind(FormulaVertex vertex)
    {
        foreach (var read in vertex.Reads)
        {
            read.Dependents.Remove(vertex);
            if (!ReferenceEquals(read, vertex)) Release(read);
        }
        vertex.Reads.Clear();
        foreach (var area in vertex.Areas) _areas.Remove(area);
        vertex.Areas.Clear();
        if (vertex.Volatile) _volatile.Remove(vertex);
        vertex.Volatile = false;
        vertex.Cyclic = false;
        vertex.Claimed = false;
        vertex.Formula = null;
    }

    /// <summary>Lets the vertex go when nothing holds it up.</summary>
    private void Release(FormulaVertex vertex)
    {
        if (vertex.Idle) _vertices.Remove(vertex.Key);
    }

    /// <summary>The cells that hold a formula that was read, in no order.</summary>
    public List<FormulaVertex> Formulas()
    {
        var found = new List<FormulaVertex>();
        foreach (var vertex in _vertices.Values)
            if (vertex.Formula is not null) found.Add(vertex);
        return found;
    }

    /// <summary>The cells on a cycle as the walks so far found them, in no order.</summary>
    public List<FormulaVertex> Cyclic()
    {
        var alive = new List<FormulaVertex>();
        foreach (var vertex in _cyclic)
            if (vertex.Cyclic) alive.Add(vertex);
        _cyclic = alive;
        return alive;
    }

    /// <summary>Adds to <paramref name="into"/> the formulas that read the cell of <paramref name="vertex"/>: those that
    /// name it, and those that name a rectangle it lies in.</summary>
    public void Followers(FormulaVertex vertex, List<FormulaVertex> into)
    {
        foreach (var dependent in vertex.Dependents) into.Add(dependent);
        _areas.Readers(vertex.Cell, into);
    }

    /// <summary>
    /// The formulas whose values follow a cell of <paramref name="changed"/>, through other formulas too, each once, after
    /// the formulas it reads, and with every volatile formula and what follows it. A cell on a cycle is not in the answer:
    /// it is found (<see cref="Cyclic"/>), and what follows it is calculated, from the 0 it holds.
    /// </summary>
    public List<FormulaVertex> Order(IReadOnlyList<CellRef> changed)
    {
        _walk++;
        var cone = new List<FormulaVertex>();
        var followers = new List<FormulaVertex>();
        foreach (var vertex in _volatile) Reach(vertex, cone);
        foreach (var cell in changed)
        {
            followers.Clear();
            var from = Find(cell.Key);
            if (from is not null) foreach (var dependent in from.Dependents) followers.Add(dependent);
            _areas.Readers(cell, followers);
            foreach (var follower in followers) Reach(follower, cone);
        }
        // The cone grows as it is walked: every edge between its cells is counted, once for the cell it ends at.
        for (var at = 0; at < cone.Count; at++)
        {
            followers.Clear();
            Followers(cone[at], followers);
            foreach (var follower in followers)
            {
                Reach(follower, cone);
                follower.Pending++;
            }
        }
        foreach (var vertex in cone) vertex.Cyclic = false;

        var ordered = new List<FormulaVertex>(cone.Count);
        foreach (var vertex in cone)
            if (vertex.Pending == 0) ordered.Add(vertex);
        var done = Drain(ordered, 0, followers);
        var found = new List<FormulaVertex>();
        if (ordered.Count < cone.Count)
        {
            found = _cycles.Find(cone);
            foreach (var vertex in found) vertex.Cyclic = true;
            foreach (var vertex in found)
            {
                followers.Clear();
                Followers(vertex, followers);
                foreach (var follower in followers)
                {
                    if (follower.Cyclic || follower.Pending <= 0) continue;
                    follower.Pending--;
                    if (follower.Pending == 0) ordered.Add(follower);
                }
            }
            Drain(ordered, done, followers);
        }
        // The cells on a cycle this walk did not reach are still on it; those it reached are on one when it found them
        // again, and are kept once, from what it found.
        var cyclic = new List<FormulaVertex>();
        foreach (var vertex in _cyclic)
            if (vertex.Cyclic && vertex.Mark != _walk) cyclic.Add(vertex);
        foreach (var vertex in found) cyclic.Add(vertex);
        _cyclic = cyclic;
        return ordered;
    }

    /// <summary>Marks a cell as one of this walk's, once, and gives it nothing to wait for yet.</summary>
    private void Reach(FormulaVertex vertex, List<FormulaVertex> cone)
    {
        if (vertex.Mark == _walk) return;
        vertex.Mark = _walk;
        vertex.Pending = 0;
        cone.Add(vertex);
    }

    /// <summary>Takes the cells that wait for nothing in turn, and lets what waited for each of them go on, from
    /// <paramref name="from"/> in <paramref name="ordered"/>. Answers how far it got.</summary>
    private int Drain(List<FormulaVertex> ordered, int from, List<FormulaVertex> followers)
    {
        var at = from;
        while (at < ordered.Count)
        {
            followers.Clear();
            Followers(ordered[at], followers);
            at++;
            foreach (var follower in followers)
            {
                if (follower.Cyclic) continue;
                follower.Pending--;
                if (follower.Pending == 0) ordered.Add(follower);
            }
        }
        return at;
    }
}
