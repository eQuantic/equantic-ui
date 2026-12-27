using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Sheet;

/// <summary>
/// The formula bar's model: the second view of the sheet's ONE entry, which the formula bar component
/// draws as a code surface. It holds no text of its own. At rest the bar shows the active cell's value; a
/// press in it, or text typed into it, begins editing the active cell in Edit mode from there, and while a
/// cell is edited it shows the entry and, when it holds the caret, the entry's caret and selection. Enter,
/// Tab and Escape do what they do in the cell, and then the grid takes the keyboard back, as Excel's does.
/// <para>
/// The bar's geometry is its own, handed over by the component that draws it on every build
/// (<see cref="Grid"/>); the sheet puts the entry on it whenever the bar holds the caret, so a caret, a band
/// and a press here are read on the bar's face and the cell's editor keeps its own.
/// </para>
/// </summary>
public sealed class SheetFormulaBar : ICodeSurfaceModel
{
    private readonly SheetController _sheet;
    private bool _pressed;

    internal SheetFormulaBar(SheetController sheet)
    {
        _sheet = sheet;
        FocusNode.Changed += KeyboardMoved;
    }

    /// <summary>Where the bar draws the entry, in its own surface's coordinates, measured in its own type.</summary>
    public CodeGrid Grid { get; set; } = CodeGrid.Default;

    /// <summary>Whether the bar holds the entry's caret: a cell is edited, from the bar.</summary>
    public bool HoldsTheCaret => _sheet.Editing && _sheet.EntryView == SheetEntryView.FormulaBar;

    /// <inheritdoc />
    public IReadOnlyList<Rect> Carets
    {
        get
        {
            if (!HoldsTheCaret) return [];
            _sheet.UseView();
            return _sheet.Entry.Carets;
        }
    }

    /// <inheritdoc />
    public int RevealVersion => _sheet.Entry.RevealVersion;

    /// <inheritdoc />
    /// <remarks>The bar's own, and not the entry's: when the caret goes from the bar to the cell the keyboard stays with
    /// the entry both views show.</remarks>
    public FocusNode FocusNode { get; } = new();

    /// <inheritdoc />
    /// <remarks>What the bar shows: the entry while a cell is edited, from the bar or in the cell, and the
    /// active cell's value at rest (#1333).</remarks>
    public TextReading Reading => _sheet.Editing
        ? _sheet.Entry.Reading
        : new TextReading(_sheet.Document.Entered(_sheet.ActiveCell), 0, 0);

    /// <inheritdoc />
    [ServerOnly]
    public WholeReading ReadWhole() => _sheet.Editing ? _sheet.Entry.ReadWhole() : WholeReading.Of(Reading);

    /// <summary>Makes the bar the view that holds the entry's caret, beginning an entry in Edit mode from the
    /// active cell's value when none is open, as a press in Excel's formula bar does. A key keeps a reference being
    /// pointed (<paramref name="keepPoint"/>), so an arrow moves it as it does from the cell (#989).</summary>
    private void Take(bool keepPoint = false)
    {
        if (!_sheet.Editing) _sheet.BeginEdit(_sheet.Document.Entered(_sheet.ActiveCell), SheetEditMode.Edit);
        // The bar is always in Edit mode but while it points: its arrows move the caret, as Excel's do.
        if (!keepPoint || _sheet.EditMode != SheetEditMode.Point) _sheet.EnterEditMode();
        _sheet.HoldEntryIn(SheetEntryView.FormulaBar);
    }

    /// <inheritdoc />
    /// <remarks>The sheet's keymap has no chord of Option and a character, so it reads the key by its character alone.</remarks>
    public bool HandleKey(string key, KeyModifiers modifiers, KeyboardConvention convention, ITextClipboard? clipboard,
        string? unmodified = null)
    {
        // At rest the bar's Tab and Escape are the host's: nothing is being edited from here.
        if (!_sheet.Editing && key is "Tab" or "Escape") return false;
        if (SheetKeymap.IsModifierKey(key)) return false;
        Take(keepPoint: true);
        var claimed = SheetKeymap.Handle(_sheet, key, modifiers, convention, clipboard);
        // The edit ended here (Enter, Tab, Escape, a fill of the selection): the grid takes the keyboard.
        if (!_sheet.Editing) _sheet.FocusNode.RequestFocus();
        return claimed;
    }

    /// <inheritdoc />
    /// <remarks>Only over an edit, which Escape cancels: at rest the bar's Escape is the host's.</remarks>
    public bool ClaimsEscape(KeyboardConvention convention) => _sheet.Editing;

    /// <inheritdoc />
    public bool HandleText(string text)
    {
        if (text.Length == 0) return false;
        Take();
        return _sheet.Entry.HandleText(text);
    }

    /// <inheritdoc />
    public bool SetComposition(string text)
    {
        if (!_sheet.Editing && text.Length == 0) return false;
        Take();
        return _sheet.Entry.SetComposition(text);
    }

    /// <inheritdoc />
    public string CopyText() => _sheet.Editing ? _sheet.CopyText() : "";

    /// <inheritdoc />
    public string Cut() => _sheet.Editing ? _sheet.Cut() : "";

    /// <inheritdoc />
    public bool Paste(string text)
    {
        if (text.Length == 0) return false;
        Take();
        return _sheet.Paste(text);
    }

    /// <inheritdoc />
    public bool HandlePointer(PointerPhase phase, Point position, KeyModifiers modifiers, int clicks)
    {
        switch (phase)
        {
            case PointerPhase.Down:
                Take();
                _pressed = true;
                _sheet.Entry.HandlePointer(phase, position, modifiers, clicks);
                return true;
            case PointerPhase.Move or PointerPhase.Up or PointerPhase.Cancel when _pressed:
                if (phase != PointerPhase.Move) _pressed = false;
                if (!HoldsTheCaret) return false;
                _sheet.UseView();
                return _sheet.Entry.HandlePointer(phase, position, modifiers, clicks);
            default:
                return false;
        }
    }

    /// <summary>The bar's node said the keyboard arrived or left.</summary>
    private void KeyboardMoved()
    {
        if (FocusNode.HasFocus || !HoldsTheCaret) return;
        // Leaving the bar cancels a composition and keeps the entry open, as leaving the grid does, and the entry's blur
        // closes the hint of the call being written, for whatever the keyboard went to. A press on the grid that points a
        // reference into the call asks it again (SheetController.PressBegins).
        _sheet.Entry.KeyboardLeft();
    }

    /// <inheritdoc />
    /// <remarks>The text cursor: the bar follows no link (#1084).</remarks>
    public PointerCursor CursorAt(Point position) => PointerCursor.Text;
}
