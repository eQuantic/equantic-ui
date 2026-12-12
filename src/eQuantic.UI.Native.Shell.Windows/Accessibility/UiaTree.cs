using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The host's semantics tree as UI Automation elements (#310): the window's root, and one
/// <see cref="UiaElement"/> per node, KEPT by the node's id from one read to the next, as the macOS bridge
/// keeps its elements (#1111), so a reader that holds an element keeps reading the node it stands for.
/// <para>
/// Flat, as every bridge's tree is until #1105: the root's children are the nodes in reading order. Read
/// once per frame, on the first question after one drew (<see cref="FrameDrawn"/>), because a reader asks a
/// dozen properties of each of a hundred elements and <see cref="PhotonHost.Semantics"/> walks the frame.
/// </para>
/// <para>
/// Nothing here calls Windows: the bridge hands COM what this decides, and a test reads it on any operating
/// system over a real host.
/// </para>
/// </summary>
internal sealed class UiaTree
{
    private readonly PhotonHost _host;
    private readonly Func<UiaScreen> _screen;
    private readonly Action? _acted;

    /// <summary>The element of each living node, by the node's id.</summary>
    private readonly Dictionary<int, UiaElement> _byId = new();

    /// <summary>Elements whose node left the tree since the bridge last asked, which COM had been handed.</summary>
    private readonly List<UiaElement> _departed = new();

    /// <summary>The text events <see cref="TakeChanges"/> found, for <see cref="TakeTextEvents"/> (#2180).</summary>
    private readonly List<(UiaElement Element, int Event)> _textEvents = new();

    private List<UiaElement> _elements = new();
    private int _serial;
    private bool _stale = true;
    private bool _restructured;
    private int? _reportedFocus;

    /// <param name="host">The host whose frames the tree reads.</param>
    /// <param name="screen">Where the window's client area stands on the screen now, and at what scale.</param>
    /// <param name="acted">Told after a reader ran, stepped or focused a node, so the window draws the frame
    /// that shows it.</param>
    public UiaTree(PhotonHost host, Func<UiaScreen> screen, Action? acted = null)
    {
        _host = host;
        _screen = screen;
        _acted = acted;
        Root = new UiaRoot(this);
    }

    /// <summary>The window.</summary>
    public UiaRoot Root { get; }

    /// <summary>Where the client area stands on the screen now.</summary>
    public UiaScreen Screen => _screen();

    /// <summary>The id of the node that holds the keyboard, or null.</summary>
    public int? FocusedId => _host.FocusedId;

    /// <summary>The elements in reading order, as of the last read.</summary>
    public IReadOnlyList<UiaElement> Elements
    {
        get
        {
            Read();
            return _elements;
        }
    }

    public UiaElement? First => _elements.Count > 0 ? _elements[0] : null;

    public UiaElement? Last => _elements.Count > 0 ? _elements[^1] : null;

    /// <summary>A frame drew: the next question reads the tree again.</summary>
    public void FrameDrawn() => _stale = true;

    /// <summary>
    /// Reads the tree when a frame drew since the last read: each node finds the element its id already has,
    /// unless the position now holds another kind of node (<see cref="UiaNode.SameKind"/>), which is a new
    /// element; an element whose node is gone is marked so, and remembered for the bridge to disconnect.
    /// </summary>
    public void Read()
    {
        if (!_stale) return;
        _stale = false;

        var nodes = _host.Semantics();
        var next = new List<UiaElement>(nodes.Count);
        var living = new HashSet<int>();
        foreach (var node in nodes)
        {
            UiaElement element;
            if (!living.Add(node.Id))
            {
                // Two nodes never share a position; if they ever did, the second is an element of its own for
                // this read, and the first keeps the one a reader may be on, as on the Mac.
                element = new UiaElement(this, node, ++_serial);
            }
            else if (_byId.TryGetValue(node.Id, out var kept) && new UiaNode(kept.Node).SameKind(node))
            {
                kept.Node = node;
                element = kept;
            }
            else
            {
                if (kept is not null) Depart(kept);
                element = new UiaElement(this, node, ++_serial);
                _byId[node.Id] = element;
            }
            element.Index = next.Count;
            next.Add(element);
        }

        foreach (var gone in _byId.Where(entry => !living.Contains(entry.Key)).ToList())
        {
            _byId.Remove(gone.Key);
            Depart(gone.Value);
        }
        // A duplicate's element of the read before is not kept by id, and leaves with that read.
        foreach (var before in _elements)
            if (before.Alive && !ReferenceEquals(_byId.GetValueOrDefault(before.Id), before)) Depart(before);

        if (!_restructured && !SameOrder(_elements, next)) _restructured = true;
        _elements = next;
    }

    private void Depart(UiaElement element)
    {
        if (!element.Alive) return;
        element.Alive = false;
        _restructured = true;
        if (element.Connected) _departed.Add(element);
    }

    private static bool SameOrder(List<UiaElement> before, List<UiaElement> now)
    {
        if (before.Count != now.Count) return false;
        for (var i = 0; i < now.Count; i++)
            if (!ReferenceEquals(before[i], now[i])) return false;
        return true;
    }

    /// <summary>The living element of the node with <paramref name="id"/>, or null.</summary>
    public UiaElement? Find(int id)
    {
        Read();
        return _byId.GetValueOrDefault(id);
    }

    /// <summary>The element after <paramref name="element"/> in reading order, or null.</summary>
    public UiaElement? After(UiaElement element)
    {
        Read();
        var index = element.Index + 1;
        return element.Alive && index < _elements.Count ? _elements[index] : null;
    }

    /// <summary>The element before <paramref name="element"/> in reading order, or null.</summary>
    public UiaElement? Before(UiaElement element)
    {
        Read();
        var index = element.Index - 1;
        return element.Alive && index >= 0 ? _elements[index] : null;
    }

    /// <summary>
    /// The element under a point in client dp, or null: the SMALLEST node whose bounds hold it, the last in
    /// reading order among equals, which is the one drawn on top. A card's node holds its button's point too,
    /// and the reader's finger is on the button.
    /// </summary>
    public UiaElement? At(float x, float y)
    {
        Read();
        UiaElement? found = null;
        var smallest = float.MaxValue;
        foreach (var element in _elements)
        {
            if (!new UiaNode(element.Node).Holds(x, y)) continue;
            var area = element.Node.Bounds.Width * element.Node.Bounds.Height;
            if (area > smallest) continue;
            smallest = area;
            found = element;
        }
        return found;
    }

    /// <summary>
    /// The table or grid <paramref name="cell"/> stands in: the nearest one before it in reading order, which
    /// is where the semantics walk puts a table, before its cells. Null when none is, or when the cell is gone.
    /// </summary>
    public UiaElement? ContainingGrid(UiaElement cell)
    {
        Read();
        if (!cell.Alive) return null;
        for (var i = cell.Index - 1; i >= 0; i--)
            if (_elements[i].Node.Role is SemanticRole.Table or SemanticRole.Grid && _elements[i].Node.Extent is not null)
                return _elements[i];
        return null;
    }

    /// <summary>The cell of <paramref name="grid"/> whose place covers the row and the column, or null: a grid
    /// builds only the cells in view, and a cell spanning two columns is found at either.</summary>
    public UiaElement? CellAt(UiaElement grid, int row, int column)
    {
        Read();
        if (!grid.Alive) return null;
        for (var i = grid.Index + 1; i < _elements.Count; i++)
        {
            var node = _elements[i].Node;
            // The next table or grid starts cells of its own.
            if (node.Role is SemanticRole.Table or SemanticRole.Grid && node.Extent is not null) break;
            if (node.Place is not { } place) continue;
            if (row >= place.Row && row < place.Row + place.Rows
                && column >= place.Column && column < place.Column + place.Columns)
                return _elements[i];
        }
        return null;
    }

    /// <summary>Runs the node, as a reader's activate does.</summary>
    public bool Activate(int id) => Acted(_host.Activate(id));

    /// <summary>Steps the node's range once, up or down.</summary>
    public bool Adjust(int id, int direction) => Acted(_host.Adjust(id, direction));

    /// <summary>Puts the keyboard on the node without running it.</summary>
    public bool LandOn(int id) => Acted(_host.LandOn(id));

    /// <summary>
    /// Selects a span of a text field, the keyboard put on it first when it is elsewhere (#2180): what the field holds
    /// stays, and the selection moves, as a phone keyboard moves it (<see cref="PhotonHost.UpdateEditingValue"/>). A
    /// code surface or a sheet has no editing value, and refuses.
    /// </summary>
    public bool SelectText(int id, int anchor, int focus)
    {
        if (_host.FocusedId != id && !_host.LandOn(id)) return false;
        if (_host.EditingValue is not { } value) return false;
        var length = value.Text.Length;
        return Acted(_host.UpdateEditingValue(
            new TextEditingValue(value.Text, Math.Clamp(anchor, 0, length), Math.Clamp(focus, 0, length))));
    }

    private bool Acted(bool done)
    {
        if (done) _acted?.Invoke();
        return done;
    }

    // ---- What a reader is told after a frame -------------------------------------------------------

    /// <summary>
    /// What changed on the elements COM was handed since the last time this was asked: for each, every
    /// <see cref="UiaNode.Watched"/> property whose answer changed, with the old answer and the new one. An
    /// element nobody was handed has no reader to tell, and starts from what its node says when it is.
    /// </summary>
    public IReadOnlyList<UiaChange> TakeChanges()
    {
        Read();
        var changes = new List<UiaChange>();
        foreach (var element in _elements)
        {
            if (!element.Connected)
            {
                element.Reported = element.Node;
                continue;
            }
            if (element.Reported == element.Node) continue;
            var before = new UiaNode(element.Reported);
            var now = new UiaNode(element.Node);
            foreach (var property in UiaNode.Watched)
            {
                var old = before.Property(property, false);
                var current = now.Property(property, false);
                if (old != current) changes.Add(new UiaChange(element, property, old, current));
            }
            // A field's text and its caret are events of the text pattern, not properties (#2180): a caret that
            // moved changes no property, and Narrator reads the move from the selection-changed event alone.
            if (now.Supports(UiaPattern.Text))
            {
                if (element.Reported.Value != element.Node.Value) _textEvents.Add((element, UiaCore.TextChangedEvent));
                if (element.Reported.Selection != element.Node.Selection)
                    _textEvents.Add((element, UiaCore.TextSelectionChangedEvent));
            }
            element.Reported = element.Node;
        }
        return changes;
    }

    /// <summary>The text events the last <see cref="TakeChanges"/> found: a field whose text changed, and one whose
    /// selection or caret moved (#2180).</summary>
    public IReadOnlyList<(UiaElement Element, int Event)> TakeTextEvents()
    {
        if (_textEvents.Count == 0) return Array.Empty<(UiaElement, int)>();
        var events = _textEvents.ToArray();
        _textEvents.Clear();
        return events;
    }

    /// <summary>The element the keyboard moved to since this was last asked, or null when it did not move, or
    /// moved to no node.</summary>
    public UiaElement? TakeFocusMove()
    {
        Read();
        var now = FocusedId;
        if (now == _reportedFocus) return null;
        _reportedFocus = now;
        return now is { } id ? _byId.GetValueOrDefault(id) : null;
    }

    /// <summary>Whether elements came, went or moved since this was last asked.</summary>
    public bool TakeRestructured()
    {
        Read();
        var restructured = _restructured;
        _restructured = false;
        return restructured;
    }

    /// <summary>
    /// The elements COM was handed whose node the reads since this was last asked found gone: the bridge
    /// disconnects each, so a reader holding one hears it is gone and UI Automation lets it go. It reads nothing
    /// itself, so a window nobody listens to lets them go without reading its frames.
    /// </summary>
    public IReadOnlyList<UiaElement> TakeDeparted()
    {
        if (_departed.Count == 0) return Array.Empty<UiaElement>();
        var departed = _departed.ToArray();
        _departed.Clear();
        return departed;
    }
}
