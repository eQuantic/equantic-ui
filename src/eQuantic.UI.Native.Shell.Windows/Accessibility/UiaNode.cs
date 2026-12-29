using System.Globalization;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// What ONE semantic node is to UI Automation (#310): its control type, the patterns its state gives it
/// and the value of each property, decided from the node alone, so a test reads every answer on any
/// operating system and the COM layer only writes them.
/// <para>
/// The pattern rules follow Chromium's Windows provider (<c>ax_platform_node_win.cc</c>) and the
/// Accessibility Insights rules it cites: a check is Toggle and never Invoke beside it, and so is a button
/// that toggles, a radio's check and a pick are SelectionItem, a tab carries no Invoke (a TabItem never
/// does), and Invoke is offered only where no other pattern already carries the press, so a reader is never
/// handed two ways to do one thing.
/// </para>
/// </summary>
internal readonly record struct UiaNode(SemanticNode Node)
{
    /// <summary><c>HeadingLevel_None</c>: <c>HeadingLevel1</c> is one more, up to nine.</summary>
    private const int HeadingLevelNone = 80050;

    private NativeRole Native => NativeRole.Of(Node.Role);

    /// <summary>The control type its role names in <see cref="NativeRole"/>.</summary>
    public UiaControlType ControlType => Native.Uia;

    /// <summary>A field the keyboard types into: activating one LANDS in it, and it is never invoked.</summary>
    public bool IsField => Node.Role is SemanticRole.TextField or SemanticRole.CodeField or SemanticRole.EditableComboBox;

    /// <summary>Whether the node is the picked one, for <see cref="UiaPattern.SelectionItem"/>: a radio's check,
    /// as Core-AAM maps <c>aria-checked</c> on a radio, and every other role's pick.</summary>
    public bool IsSelected => Node.Role == SemanticRole.Radio ? Node.Checked == SemanticCheck.On : Node.Selected == true;

    /// <summary>
    /// Whether the node offers <paramref name="pattern"/>. <see cref="UiaPattern.GridItem"/> is asked of the
    /// node alone here; the tree also asks that a table or a grid stand before the cell.
    /// </summary>
    public bool Supports(UiaPattern pattern) => pattern switch
    {
        UiaPattern.Toggle =>
            Node.Role is SemanticRole.Checkbox or SemanticRole.Switch && Node.Checked is not null
            // A button that toggles, as Core-AAM maps aria-pressed (#2624).
            || Node.Role == SemanticRole.Button && Node.Selected is not null,
        UiaPattern.SelectionItem => Node.Role == SemanticRole.Radio
            ? Node.Checked is not null
            : Node.Role is SemanticRole.Tab or SemanticRole.Option or SemanticRole.TreeItem or SemanticRole.GridCell
                or SemanticRole.Cell or SemanticRole.ColumnHeader or SemanticRole.RowHeader
              && Node.Selected is not null,
        UiaPattern.ExpandCollapse => Node.Expanded is not null,
        UiaPattern.Invoke => Native.Activatable && !IsField && Node.Role != SemanticRole.Tab
            && !Supports(UiaPattern.Toggle) && !Supports(UiaPattern.SelectionItem)
            && !Supports(UiaPattern.ExpandCollapse),
        UiaPattern.Value => IsField || Node.Role == SemanticRole.ComboBox
            || Node.Value is not null && Node.Range is null && Node.Checked is null,
        UiaPattern.RangeValue => Node.Range is not null,
        UiaPattern.Grid => Node.Role is SemanticRole.Table or SemanticRole.Grid && Node.Extent is not null,
        UiaPattern.GridItem => Node.Place is not null,
        // A field's text, and where its caret stands in it (#2180): what Narrator reads a caret's move through.
        UiaPattern.Text => IsField && Node.Value is not null,
        _ => false,
    };

    /// <summary>The toggle state, whose three values are <see cref="SemanticCheck"/>'s: its Off, On and Mixed are
    /// UI Automation's Off, On and Indeterminate, 0, 1 and 2 in both. A button that toggles is On while it is
    /// selected.</summary>
    public int ToggleState => (int)(Node.Checked ?? (Node.Selected == true ? SemanticCheck.On : SemanticCheck.Off));

    /// <summary><c>ExpandCollapseState_Expanded</c> or <c>_Collapsed</c>; a node with nothing to open is a
    /// leaf.</summary>
    public int ExpandCollapseState => Node.Expanded switch
    {
        true => 1,
        false => 0,
        null => 3,
    };

    /// <summary>The text <see cref="UiaPattern.Value"/> and <see cref="UiaPattern.Text"/> read: a field's whole text, so a
    /// code field's stays what it is while its caret moves and the lines around it are others (#2262).</summary>
    public string Value => FieldReading.Of(Node).Text;

    /// <summary>Where the selection stands in <see cref="Value"/>, or null for a field nobody is editing.</summary>
    public TextSelection? Selection => FieldReading.Of(Node).Selection;

    /// <summary>
    /// Whether <see cref="UiaPattern.Value"/> is read-only: what a person cannot type into. A field is
    /// written unless it is disabled, and Narrator would announce "read only" on one it called so; a
    /// combobox's value is its pick, chosen and never typed. Setting a field's text THROUGH UI Automation is
    /// a separate question, and not offered yet (<c>SetValue</c> answers that it is not supported): a reader
    /// types into a field as a person does, through the keyboard, once <c>SetFocus</c> has landed in it.
    /// </summary>
    public bool ValueIsReadOnly => !IsField || Node.Disabled || Node.ReadOnly;

    // UI Automation's help text is where an edit control's placeholder goes, the words before what the user types
    // (#3010); what describes the field follows it.
    private string Help => string.Join(", ", new[] { FieldReading.ShownPlaceholder(Node), Node.Description }
        .Where(words => words is { Length: > 0 }));

    /// <summary>Whether <see cref="UiaPattern.RangeValue"/> refuses a new value: a range nothing adjusts (a
    /// progress bar), or one that is disabled.</summary>
    public bool RangeIsReadOnly => !Native.Adjustable || Node.Disabled;

    /// <summary>The error a new value of <see cref="UiaPattern.RangeValue"/> is refused with, or null when it is
    /// taken: a disabled slider is not enabled, and a range nothing adjusts (a progress bar) is enabled and
    /// read-only, which no reader may hear as disabled.</summary>
    public int? RangeRefusal => Node.Disabled
        ? UiaProvider.ElementNotEnabled
        : !Native.Adjustable ? UiaProvider.InvalidOperation : null;

    /// <summary>The answer to <paramref name="property"/>, with whether the node holds the keyboard.</summary>
    public UiaValue Property(UiaProperty property, bool hasFocus) => property switch
    {
        UiaProperty.ControlType => UiaValue.Of((int)ControlType),
        UiaProperty.Name => UiaValue.Of(Node.Label),
        UiaProperty.AutomationId => UiaValue.Of(Node.Id.ToString(CultureInfo.InvariantCulture)),
        UiaProperty.IsEnabled => UiaValue.Of(!Node.Disabled),
        // What Tab reaches: a disabled control is skipped, as it is by the keyboard.
        UiaProperty.IsKeyboardFocusable => UiaValue.Of((Native.Activatable || Native.Adjustable) && !Node.Disabled),
        UiaProperty.HasKeyboardFocus => UiaValue.Of(hasFocus),
        // What a reader hears after the name and the state, as aria-describedby says it on the web (#1916).
        UiaProperty.HelpText => Help is { Length: > 0 } words ? UiaValue.Of(words) : UiaValue.Empty,
        UiaProperty.HeadingLevel => Node.HeadingLevel > 0
            ? UiaValue.Of(HeadingLevelNone + Math.Min(Node.HeadingLevel, 9))
            : UiaValue.Empty,
        UiaProperty.IsDialog => Node.Role is SemanticRole.Dialog or SemanticRole.AlertDialog
            ? UiaValue.Of(true)
            : UiaValue.Empty,
        // LiveSetting's Polite and Assertive are 1 and 2; Off, the default, is no answer.
        UiaProperty.LiveSetting => Node.Live is { } urgency
            ? UiaValue.Of(urgency == LiveRegionUrgency.Assertive ? 2 : 1)
            : UiaValue.Empty,
        // aria-invalid, as Chromium answers it: a field whose value fails says so, any other says nothing.
        UiaProperty.IsDataValidForForm => Node.Invalid ? UiaValue.Of(false) : UiaValue.Empty,
        // A password's field, as Chromium answers type="password" (#2256): Narrator names it so and does not echo what
        // is typed. Any other node says nothing, which UI Automation reads as false.
        UiaProperty.IsPassword => Node.Obscured ? UiaValue.Of(true) : UiaValue.Empty,
        // Where the user IS: UI Automation has no property of its own for aria-current, and Chromium and
        // Narrator carry it in the ARIA properties' own words.
        UiaProperty.AriaProperties => Node.Current ? UiaValue.Of("current=page") : UiaValue.Empty,
        UiaProperty.Level => Node.TreePlace is { } level ? UiaValue.Of(level.Level) : UiaValue.Empty,
        UiaProperty.PositionInSet => Node.TreePlace is { } place ? UiaValue.Of(place.PositionInSet) : UiaValue.Empty,
        UiaProperty.SizeOfSet => Node.TreePlace is { } set ? UiaValue.Of(set.SizeOfSet) : UiaValue.Empty,
        UiaProperty.ToggleState => Supports(UiaPattern.Toggle) ? UiaValue.Of(ToggleState) : UiaValue.Empty,
        UiaProperty.ExpandCollapseState => Supports(UiaPattern.ExpandCollapse)
            ? UiaValue.Of(ExpandCollapseState)
            : UiaValue.Empty,
        UiaProperty.SelectionItemIsSelected => Supports(UiaPattern.SelectionItem)
            ? UiaValue.Of(IsSelected)
            : UiaValue.Empty,
        UiaProperty.ValueValue => Supports(UiaPattern.Value) ? UiaValue.Of(Value) : UiaValue.Empty,
        UiaProperty.RangeValueValue => Node.Range is { } range ? UiaValue.Of((double)range.Now) : UiaValue.Empty,
        _ => UiaValue.Empty,
    };

    /// <summary>
    /// The properties whose change a reader is told of after a frame: the name, and each pattern's state,
    /// which is how Narrator says "checked" after a Space, "expanded" after an Enter, or a slider's new
    /// value.
    /// </summary>
    public static readonly UiaProperty[] Watched =
    [
        UiaProperty.Name,
        UiaProperty.ValueValue,
        UiaProperty.RangeValueValue,
        UiaProperty.ToggleState,
        UiaProperty.ExpandCollapseState,
        UiaProperty.SelectionItemIsSelected,
        // A field whose dots are shown and hidden again (#2256): Narrator stops echoing as it becomes a password's.
        UiaProperty.IsPassword,
    ];

    /// <summary>
    /// Whether <paramref name="other"/>, a later node at the same position, is still the same KIND of node: the
    /// same role, a heading or not, and the same state each pattern is decided by (a check, a pick, an
    /// open-or-closed state, a range, a cell's place, a grid's size, an outline row's level). A reader reads a
    /// control type and the patterns an element offers once and keeps them, so a position that comes to hold
    /// another kind of node is another element, as it is on the Mac (#1111).
    /// </summary>
    public bool SameKind(SemanticNode other) =>
        Node.Role == other.Role
        && Node.HeadingLevel > 0 == other.HeadingLevel > 0
        && Node.Checked is not null == other.Checked is not null
        && Node.Selected is not null == other.Selected is not null
        && Node.Expanded is not null == other.Expanded is not null
        && Node.Range is not null == other.Range is not null
        && Node.Place is not null == other.Place is not null
        && Node.Extent is not null == other.Extent is not null
        && Node.TreePlace is not null == other.TreePlace is not null;

    /// <summary>Whether the node's bounds hold the point, in client dp.</summary>
    public bool Holds(float x, float y) =>
        x >= Node.Bounds.X && y >= Node.Bounds.Y
        && x < Node.Bounds.X + Node.Bounds.Width && y < Node.Bounds.Y + Node.Bounds.Height;
}
