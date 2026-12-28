using System.Runtime.InteropServices;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// ONE semantic node to UI Automation, for as long as the node lives (#310): the fragment, and every
/// pattern its state gives it. Kept by the node's id in <see cref="UiaTree"/> and told what the node says
/// now at each read, as the macOS bridge keeps its elements (#1111): an element a reader holds still
/// answers after the tree is read again, and answers <see cref="UiaProvider.ElementNotAvailable"/> once its
/// node left.
/// <para>
/// The patterns are this object's own interfaces, and <see cref="PatternProvider"/> hands back the element
/// itself for each pattern its node offers: UI Automation asks every time, so a node that gains a check gains
/// the Toggle pattern on the same element.
/// </para>
/// </summary>
internal sealed unsafe class UiaElement : UiaProvider
{
    private readonly UiaTree _tree;

    public UiaElement(UiaTree tree, SemanticNode node, int serial)
    {
        _tree = tree;
        Node = node;
        Reported = node;
        Serial = serial;
    }

    /// <summary>What the node says now.</summary>
    public SemanticNode Node { get; internal set; }

    /// <summary>What the node said the last time a reader was told of its changes.</summary>
    public SemanticNode Reported { get; internal set; }

    /// <summary>
    /// The element's own number, never reused, which its runtime id carries. Not the node's id: a position that
    /// comes to hold another kind of node is another element, and two elements with one runtime id would be one
    /// element to UI Automation.
    /// </summary>
    public int Serial { get; }

    /// <summary>The node's id, which every action names.</summary>
    public int Id => Node.Id;

    /// <summary>Where the element stands in reading order, as of the last read.</summary>
    public int Index { get; internal set; }

    /// <summary>Whether its node is still in the tree.</summary>
    public bool Alive { get; internal set; } = true;

    /// <summary>Whether COM was ever handed the element, so it is disconnected when its node leaves.</summary>
    public bool Connected { get; internal set; }

    private UiaNode Facts => new(Node);

    /// <summary>Reads the tree if a frame drew since, and refuses when the node has left it.</summary>
    private void Living()
    {
        _tree.Read();
        if (!Alive) throw Error(ElementNotAvailable);
    }

    /// <summary>Whether the element offers <paramref name="pattern"/>: what its node offers, and for a cell's
    /// place, a table or a grid before it to be its grid.</summary>
    public bool Supports(UiaPattern pattern) =>
        Facts.Supports(pattern) && (pattern != UiaPattern.GridItem || _tree.ContainingGrid(this) is not null);

    public override UiaProvider? PatternProvider(UiaPattern pattern)
    {
        Living();
        return Supports(pattern) ? this : null;
    }

    public override UiaValue PropertyValue(UiaProperty property)
    {
        Living();
        return Facts.Property(property, _tree.FocusedId == Id);
    }

    public override IntPtr HostProvider() => IntPtr.Zero;

    public override UiaProvider? Navigate(int direction)
    {
        Living();
        return direction switch
        {
            Parent => _tree.Root,
            NextSibling => _tree.After(this),
            PreviousSibling => _tree.Before(this),
            // The tree is flat, as every bridge's is until #1105: a node has no children.
            _ => null,
        };
    }

    /// <summary><c>[UiaAppendRuntimeId, serial]</c>: UI Automation prefixes the window's own id.</summary>
    public override int[] RuntimeId => [3, Serial];

    public override (double Left, double Top, double Width, double Height) BoundingRectangle
    {
        get
        {
            Living();
            return _tree.Screen.ToScreen(Node.Bounds);
        }
    }

    /// <summary>
    /// Puts the keyboard on the node without running it (<c>PhotonHost.LandOn</c>): Narrator's way into a
    /// field it is reading. A node that takes no keyboard refuses.
    /// </summary>
    public override void SetFocus()
    {
        Living();
        if (Node.Disabled) throw Error(ElementNotEnabled);
        if (!_tree.LandOn(Id)) throw Error(InvalidOperation);
    }

    public override UiaRoot FragmentRoot => _tree.Root;

    public override ComWrappers.ComInterfaceEntry* ComEntries(out int count) => UiaVtables.ElementEntries(out count);

    // ---- The patterns ------------------------------------------------------------------------------

    /// <summary>Runs the node, as VoiceOver's press and TalkBack's double tap do. Every action pattern comes
    /// here: a check, a pick and an open list are all changed by pressing the node.</summary>
    private void Act()
    {
        Living();
        if (Node.Disabled) throw Error(ElementNotEnabled);
        if (!_tree.Activate(Id)) throw Error(InvalidOperation);
    }

    private UiaNode Offering(UiaPattern pattern)
    {
        Living();
        if (!Supports(pattern)) throw Error(InvalidOperation);
        return Facts;
    }

    // Invoke and Toggle.
    public void Invoke()
    {
        Offering(UiaPattern.Invoke);
        Act();
    }

    public void Toggle()
    {
        Offering(UiaPattern.Toggle);
        Act();
    }

    public int ToggleState => Offering(UiaPattern.Toggle).ToggleState;

    // SelectionItem: a single choice. Selecting the picked one does nothing, and nothing unpicks one but
    // picking another, as on the web.
    public void Select()
    {
        if (!Offering(UiaPattern.SelectionItem).IsSelected) Act();
    }

    public void RemoveFromSelection()
    {
        if (Offering(UiaPattern.SelectionItem).IsSelected) throw Error(InvalidOperation);
    }

    public bool IsSelected => Offering(UiaPattern.SelectionItem).IsSelected;

    // ExpandCollapse: pressing the node opens or closes it, so each verb presses only when it changes
    // something.
    public void Expand()
    {
        if (Offering(UiaPattern.ExpandCollapse).Node.Expanded == false) Act();
    }

    public void Collapse()
    {
        if (Offering(UiaPattern.ExpandCollapse).Node.Expanded == true) Act();
    }

    public int ExpandCollapseState => Offering(UiaPattern.ExpandCollapse).ExpandCollapseState;

    // Value.
    public string Value => Offering(UiaPattern.Value).Value;

    public bool ValueIsReadOnly => Offering(UiaPattern.Value).ValueIsReadOnly;

    /// <summary>Setting a field's text through UI Automation is not offered yet: a reader types into the field
    /// once <see cref="SetFocus"/> landed in it.</summary>
    public void SetValue(string value)
    {
        if (Offering(UiaPattern.Value).ValueIsReadOnly) throw Error(ElementNotEnabled);
        throw Error(NotSupported);
    }

    // Text (#2180).

    /// <summary>The field's text, as its text pattern reads it.</summary>
    public string Text => Offering(UiaPattern.Text).Value;

    /// <summary>
    /// The selection as text ranges: one span, the caret's span of nothing when nothing is selected, and none for a
    /// field nobody is editing, which has no caret.
    /// </summary>
    public UiaTextRange[] TextSelection
    {
        get
        {
            var facts = Offering(UiaPattern.Text);
            if (facts.Selection is not { } selection) return [];
            var length = facts.Value.Length;
            return [new UiaTextRange(this, Math.Clamp(selection.Start, 0, length), Math.Clamp(selection.End, 0, length))];
        }
    }

    /// <summary>The whole of the field's text.</summary>
    public UiaTextRange DocumentRange => new(this, 0, Text.Length);

    /// <summary>What shows of the field's text, as near as the node says it: the lines around the caret, which are its
    /// value, out of a longer text, and all of it otherwise.</summary>
    public UiaTextRange VisibleRange
    {
        get
        {
            var node = Offering(UiaPattern.Text).Node;
            var start = FieldReading.ValueStart(node);
            return new UiaTextRange(this, start, start + (node.Value?.Length ?? 0));
        }
    }

    /// <summary>
    /// Selects a span of the field, from <paramref name="start"/>, the anchor, to <paramref name="end"/>, the caret: the
    /// keyboard is put on the field first when it is elsewhere. A code surface keeps its own selection and refuses.
    /// </summary>
    public void SelectText(int start, int end)
    {
        _ = Offering(UiaPattern.Text);
        if (Node.Disabled) throw Error(ElementNotEnabled);
        // Refused before the keyboard moves: landing on a code surface would take the keyboard from where it was, for
        // a selection it never takes.
        if (Node.Role == SemanticRole.CodeField || !_tree.SelectText(Id, start, end)) throw Error(InvalidOperation);
    }

    // RangeValue.
    private RangeValue Range => Offering(UiaPattern.RangeValue).Node.Range!.Value;

    public double RangeNow => Range.Now;

    public double RangeMin => Range.Min;

    public double RangeMax => Range.Max;

    public bool RangeIsReadOnly => Offering(UiaPattern.RangeValue).RangeIsReadOnly;

    /// <summary>
    /// Steps the range ONCE toward <paramref name="value"/>, through the node's own Adjustable, as VoiceOver's
    /// swipe does. The step is the Adjustable's, which the tree does not know: that is why the small and large
    /// changes are NaN, which UI Automation allows, and why a value further than one step is reached by asking
    /// again, as a reader stepping a slider does.
    /// </summary>
    public void SetRange(double value)
    {
        var facts = Offering(UiaPattern.RangeValue);
        if (facts.RangeRefusal is { } refused) throw Error(refused);
        var direction = Math.Sign(value - facts.Node.Range!.Value.Now);
        if (direction != 0 && !_tree.Adjust(Id, direction)) throw Error(InvalidOperation);
    }

    // Transform2 (#1663).

    /// <summary>Whether it zooms, as every element that offers the pattern does.</summary>
    public bool CanZoom => Offering(UiaPattern.Transform2).Node.Zoom is not null;

    /// <summary>Whether it is moved, resized or turned by itself: no node of a tree is.</summary>
    public bool CanTransform
    {
        get
        {
            Offering(UiaPattern.Transform2);
            return false;
        }
    }

    /// <summary>How large it is drawn, in percent: the app's own to know, and NaN says so.</summary>
    public double ZoomLevel => CanZoom ? double.NaN : 1;

    /// <summary>One step of the zoom, larger or smaller: a large change and a small one are the same step.</summary>
    /// <param name="unit"><c>ZoomUnit</c>: 0 nothing, 1 and 2 smaller, 3 and 4 larger.</param>
    public void ZoomByUnit(int unit)
    {
        Offering(UiaPattern.Transform2);
        if (unit != 0 && !_tree.Adjust(Id, unit > 2 ? 1 : -1)) throw Error(InvalidOperation);
    }

    /// <summary>To a level of its own, or to be moved, resized or turned by itself: none is offered.</summary>
    public void Transform()
    {
        Offering(UiaPattern.Transform2);
        throw Error(NotSupported);
    }

    // Grid and GridItem.
    public int RowCount => Offering(UiaPattern.Grid).Node.Extent!.Value.Rows;

    public int ColumnCount => Offering(UiaPattern.Grid).Node.Extent!.Value.Columns;

    /// <summary>The cell the frame built at that place, or null: a grid of a million rows builds forty.</summary>
    public UiaElement? Item(int row, int column)
    {
        Offering(UiaPattern.Grid);
        return _tree.CellAt(this, row, column);
    }

    private TableRange Place => Offering(UiaPattern.GridItem).Node.Place!.Value;

    public int Row => Place.Row;

    public int Column => Place.Column;

    public int RowSpan => Place.Rows;

    public int ColumnSpan => Place.Columns;

    public UiaElement? ContainingGrid
    {
        get
        {
            Offering(UiaPattern.GridItem);
            return _tree.ContainingGrid(this);
        }
    }
}
