namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A cell the graph knows (#989): one that holds a formula, or one a formula reads. It holds what it needs to walk the
/// graph without asking for a key again, so a formula's key is read once, when it is bound: the vertices it reads, the
/// vertices that read it, and the rectangles it listens to. A cell that holds a plain value and is read by no formula
/// has no vertex, and a vertex that no longer holds a formula nor is read by one is let go.
/// </summary>
internal sealed class FormulaVertex
{
    public FormulaVertex(CellRef cell)
    {
        Cell = cell;
        Key = cell.Key;
    }

    public CellRef Cell { get; }

    /// <summary>The cell's key, read once.</summary>
    public long Key { get; }

    /// <summary>The formula bound here, null for a plain cell and for an input that did not read.</summary>
    public FormulaNode? Formula { get; set; }

    /// <summary>Whether the cell holds an input the calculator claims, one that read or not.</summary>
    public bool Claimed { get; set; }

    /// <summary>Whether the formula calls a function that answers something else each time.</summary>
    public bool Volatile { get; set; }

    /// <summary>Whether the formula's value depends on where it stands, as <c>=ROW()</c>'s does: a step that moves the cell
    /// computes it again, though its text is the same.</summary>
    public bool Placed { get; set; }

    /// <summary>Whether the cell is on a cycle, as the last walk that reached it found.</summary>
    public bool Cyclic { get; set; }

    /// <summary>The cells the formula reads one by one, each once, itself included when it reads itself.</summary>
    public List<FormulaVertex> Reads { get; } = new();

    /// <summary>The formulas that read this cell one by one, each once.</summary>
    public HashSet<FormulaVertex> Dependents { get; } = new();

    /// <summary>The rectangles the formula reads, as it listens to them.</summary>
    public List<FormulaArea> Areas { get; } = new();

    /// <summary>Whether nothing holds the vertex up: no formula here, and none reading it.</summary>
    public bool Idle => !Claimed && Dependents.Count == 0;

    /// <summary>The walk that last reached the vertex, which is how a walk knows it has seen it.</summary>
    public int Mark { get; set; }

    /// <summary>How many of the cells a walk is to calculate before this one it has not yet settled.</summary>
    public int Pending { get; set; }

    /// <summary>Whether the walk that last reached the vertex has given it its value.</summary>
    public bool Settled { get; set; }

    /// <summary>The walk that let the formula go before the cells it names, since those cells wait for it: it is evaluated
    /// as one whose references are computed is, and waits only for what it reads.</summary>
    public int Loosened { get; set; }

    /// <summary>The formulas that found, in this walk, that they read this cell, once for each time they
    /// read it: edges of one walk, which it takes away as it releases the cell. Null when there are none.</summary>
    public List<FormulaVertex>? Waiting { get; set; }

    /// <summary>Which of the walk's evaluations was the formula's last, counted from 1, and 0 before the first.</summary>
    public int Evaluated { get; set; }

    /// <summary>The round of the walk in which a cell that still waits was found before this one, which is left for the
    /// next (<see cref="FormulaWalk"/>).</summary>
    public int Held { get; set; }

    /// <summary>The group the last search for cycles put the cell in (<see cref="FormulaCycles"/>), or that search while it
    /// runs.</summary>
    public int Group { get; set; }

    /// <summary>The order the search comes to the cells in (below zero before it does), and the lowest order it reaches from
    /// this one.</summary>
    public int Visit { get; set; }

    public int Low { get; set; }
}
