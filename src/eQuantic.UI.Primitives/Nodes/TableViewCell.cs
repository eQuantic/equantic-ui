namespace eQuantic.UI.Primitives;

/// <summary>
/// A cell of a <see cref="TableViewport"/>: whatever its <see cref="SingleChildNode.Child"/> draws,
/// laid out over the rows and columns it covers, from <see cref="Row"/> and <see cref="Column"/>. Its
/// key is its position, so a cell that stays in view keeps its element while the window moves: the
/// element tree matches a list by key, as Flutter's two-dimensional viewport matches its children by
/// their vicinity.
/// <para>
/// A <see cref="Mark"/> is drawn above every cell instead, over the range it covers, and takes no press:
/// a selection's outline, a copied range's ants, a fill's preview. Marks carry no key of their own,
/// because two of them can start at one cell; a mark that should glide is given one
/// (<see cref="Glide"/>).
/// </para>
/// </summary>
public sealed class TableViewCell : SingleChildNode
{
    public override string NodeKind => "tableViewCell";

    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2145).</summary>
    public TableViewCell(int row, int column, VisualNode child, bool mark = false, int rows = 1, int columns = 1,
        TableCellRole role = TableCellRole.Cell, bool selected = false, bool current = false, MotionSpec? glide = null)
        : base(child)
    {
        Row = row;
        Column = column;
        Mark = mark;
        Rows = rows;
        Columns = columns;
        Role = role;
        Selected = selected;
        Current = current;
        Glide = glide;
        if (!mark) Key = row + ":" + column;
    }

    /// <summary>The first row it covers.</summary>
    public int Row { get; }

    /// <summary>The first column it covers.</summary>
    public int Column { get; }

    /// <summary>How many rows it covers, from <see cref="Row"/>.</summary>
    public int Rows { get; }

    /// <summary>How many columns it covers, from <see cref="Column"/>.</summary>
    public int Columns { get; }

    /// <summary>Drawn above the cells, over its range, and never pressed.</summary>
    public bool Mark { get; }

    /// <summary>
    /// How a mark moves when a later build places the mark of its key (<see cref="VisualNode.Key"/>) over
    /// another range: from the rectangle it stood over to the new one, over the motion's duration and along
    /// its curve (#984), laid out at each rectangle on the way as Flutter's <c>AnimatedPositioned</c> lays out
    /// its child, so an outline keeps its thickness. Null draws it where it stands at once, as does a mark the
    /// previous build did not hold, and every mark under the platform's reduced-motion setting; a glide turned
    /// on or off leaves it where it stands. The glide follows the cells, never the scroll: a grid that scrolls
    /// carries the mark with it at once.
    /// </summary>
    public MotionSpec? Glide { get; }

    /// <summary>
    /// What the cell is in a table or a grid (<see cref="TableViewport.Role"/>, #1081): a cell named by what
    /// it holds, the header of its column or of its row, or nothing a reader reaches. A group's cells and a
    /// mark say nothing whatever this says.
    /// </summary>
    public TableCellRole Role { get; }

    /// <summary>In a grid, whether the cell is in the selection.</summary>
    public bool Selected { get; }

    /// <summary>In a grid, whether the cell is the current one, where the user's next key acts.</summary>
    public bool Current { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
