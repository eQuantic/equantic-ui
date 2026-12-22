namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What reads what, in a sheet (#989): a vertex for each cell that holds a formula or that a formula reads, found by the
/// cell's key when a formula is bound and when a step names a changed cell, and held by object from there on, so a walk
/// follows references and never asks for a key. A step's walk (<see cref="FormulaWalk"/>) takes its cells from here,
/// each told how many of the others it waits for.
/// </summary>
internal sealed class FormulaGraph
{
    private readonly Dictionary<long, FormulaVertex> _vertices = new();
    private readonly FormulaAreaIndex _areas = new();
    private readonly FormulaCycles _cycles;
    private readonly List<FormulaVertex> _volatile = new();
    private List<FormulaVertex> _cyclic = new();
    private int _walk;

    /// <summary>The last walk that loosened a formula.</summary>
    private int _loosened;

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
        vertex.Placed = reads.Placed;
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
        vertex.Placed = false;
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

    /// <summary>Adds to <paramref name="into"/> the formulas that wait for the cell of <paramref name="vertex"/>: those that
    /// name it, those that name a rectangle it lies in, and those this walk found reading it. One the walk loosened waits
    /// only for what it reads, so of those that name the cell it is among them only where <paramref name="named"/>.</summary>
    public void Followers(FormulaVertex vertex, bool named, List<FormulaVertex> into)
    {
        var from = into.Count;
        foreach (var dependent in vertex.Dependents) into.Add(dependent);
        _areas.Readers(vertex.Cell, into);
        if (!named && _loosened == _walk)
        {
            for (var i = into.Count - 1; i >= from; i--)
            {
                if (!IsLoose(into[i])) continue;
                into[i] = into[into.Count - 1];
                into.RemoveAt(into.Count - 1);
            }
        }
        if (vertex.Waiting is not { } waiting) return;
        foreach (var reader in waiting) into.Add(reader);
    }

    /// <summary>The cells of <paramref name="area"/> that are in <paramref name="cone"/>, the walk's, and hold no value of
    /// it yet. It walks whichever is fewer, the area's cells or the cone's.</summary>
    public List<CellRef> Owed(SheetRange area, List<FormulaVertex> cone)
    {
        var owed = new List<CellRef>();
        if ((double)area.RowCount * area.ColCount > cone.Count)
        {
            foreach (var vertex in cone)
                if (!vertex.Settled && area.Contains(vertex.Cell)) owed.Add(vertex.Cell);
            return owed;
        }
        for (var row = area.TopRow; row <= area.BottomRow; row++)
        {
            for (var col = area.LeftCol; col <= area.RightCol; col++)
            {
                var cell = new CellRef(row, col);
                if (Find(cell.Key) is { } vertex && vertex.Mark == _walk && !vertex.Settled) owed.Add(cell);
            }
        }
        return owed;
    }

    /// <summary>
    /// The formulas a step is to settle, each once: every one whose value follows a cell the step changed, through other
    /// formulas too, every one it wrote with no value, every one it moved whose value depends on where it stands, and
    /// every volatile formula with what follows it. Each is told how many of the others it waits for
    /// (<see cref="FormulaVertex.Pending"/>), and none is on a cycle until the walk finds it so.
    /// </summary>
    public List<FormulaVertex> Cone(SheetRecalculation step)
    {
        _walk++;
        var cone = new List<FormulaVertex>();
        var followers = new List<FormulaVertex>();
        foreach (var vertex in _volatile) Reach(vertex, cone);
        foreach (var cell in step.Written)
        {
            followers.Clear();
            var from = Find(cell.Key);
            if (from is not null)
            {
                if (from.Claimed && (step.Owed(cell) || from.Placed)) Reach(from, cone);
                foreach (var dependent in from.Dependents) followers.Add(dependent);
            }
            _areas.Readers(cell, followers);
            foreach (var follower in followers) Reach(follower, cone);
        }
        // The cone grows as it is walked: every edge between its cells is counted, once for the cell it ends at.
        for (var at = 0; at < cone.Count; at++)
        {
            followers.Clear();
            Followers(cone[at], true, followers);
            foreach (var follower in followers)
            {
                Reach(follower, cone);
                follower.Pending++;
            }
        }
        foreach (var vertex in cone) vertex.Cyclic = false;
        return cone;
    }

    /// <summary>Whether this walk let the formula go before the cells it names.</summary>
    public bool IsLoose(FormulaVertex vertex) => vertex.Loosened == _walk;

    /// <summary>Lets the formula go before the cells it names, which wait for it: from here on it waits only for the cells an
    /// evaluation of it reads.</summary>
    public void Loosen(FormulaVertex vertex)
    {
        vertex.Loosened = _walk;
        vertex.Pending = 0;
        _loosened = _walk;
    }

    /// <summary>The cells of <paramref name="cells"/> no ordering reached, grouped with those that name or read each other
    /// (<see cref="FormulaCycles.Groups"/>).</summary>
    public List<FormulaCycleGroup> Groups(List<FormulaVertex> cells, int evaluated) => _cycles.Groups(cells, evaluated);

    /// <summary>Keeps which cells are on a cycle after a walk that found <paramref name="found"/>: those of earlier walks
    /// that this one did not reach are still on theirs, and those it reached are on one only when it found them again,
    /// each kept once.</summary>
    public void Keep(List<FormulaVertex> found)
    {
        var cyclic = new List<FormulaVertex>();
        foreach (var vertex in _cyclic)
            if (vertex.Cyclic && vertex.Mark != _walk) cyclic.Add(vertex);
        foreach (var vertex in found) cyclic.Add(vertex);
        _cyclic = cyclic;
    }

    /// <summary>Marks a cell as one of this walk's, once, and gives it nothing to wait for yet.</summary>
    private void Reach(FormulaVertex vertex, List<FormulaVertex> cone)
    {
        if (vertex.Mark == _walk) return;
        vertex.Mark = _walk;
        vertex.Pending = 0;
        vertex.Settled = false;
        vertex.Evaluated = 0;
        vertex.Held = 0;
        cone.Add(vertex);
    }
}
