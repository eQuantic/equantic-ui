namespace eQuantic.UI.Primitives;

/// <summary>
/// An EDITABLE SPREADSHEET surface: the grid its child draws, plus Excel's keyboard, pointer, text input
/// and clipboard. The child is whatever renders the visible cells (the shared Spreadsheet component, in
/// practice), and it draws the selection band, the active-cell ring and the cell's editor too, so this
/// node adds nothing to the picture but the entry's carets, which the realizer paints and blinks. Everything a key or a press MEANS belongs to the <see cref="Model"/>,
/// which both targets share: a realizer hands it the platform's events (<see cref="ISheetSurfaceModel"/>).
/// <para>
/// The model is a live object the composing component owns, surviving the rebuild every keystroke
/// causes, which is exactly why the surface carries it rather than a copy of its state. Where the
/// window's first cell is, and which cell that is, is the model's too: the component hands it over as
/// it builds.
/// </para>
/// </summary>
public sealed class SheetSurface : SingleChildNode
{
    public override string NodeKind => "sheetSurface";

    public SheetSurface(VisualNode child, ISheetSurfaceModel model)
        : base(child)
    {
        Model = model;
    }

    /// <summary>The document, the selection, and every command that changes either, as much of it
    /// as a realizer is allowed to see.</summary>
    public ISheetSurfaceModel Model { get; init; }

    /// <summary>Raised after any input that changed the document or the selection: the composing
    /// component's cue to SetState, because the model mutates outside the tree.</summary>
    public Action? OnChanged { get; init; }

    /// <summary>Accessible name of the field that takes the sheet's keys.</summary>
    public string? Label { get; init; }

    /// <summary>
    /// What the grid says now that the active cell moved or the active range grew (#1081): the cell's
    /// address and what it holds, or the range's address and size. Both realizers publish it as a polite
    /// announcement each time it changes, without moving the reader's focus; empty says nothing. It is the
    /// surface's own speech, as <see cref="Label"/> is its own name.
    /// </summary>
    public string Announcement { get; init; } = "";

    /// <summary>
    /// The entry's caret ink, carried HERE as a code surface carries its own: the realizer paints the
    /// carets over what the child drew, and only the component knows the ink the cell's text is in. Null
    /// falls back to the theme's <c>TextPrimary</c>.
    /// </summary>
    public ColorToken? CaretColor { get; init; }

    /// <summary>
    /// What the surface OFFERS at the entry's caret, a completion list (#989): drawn over the grid and the caret at
    /// <see cref="OptionsOrigin"/>, in the surface's own coordinates (the ones the model's rectangles are in), so it
    /// moves with the grid as the grid scrolls. The surface owns it, rather than a node beside it, because its door is
    /// what assistive technology asks: on the web the door says it completes from a list and, while options show, names
    /// it and points at <see cref="HighlightedOption"/>, and a press on the list is the list's, never the grid's.
    /// <see cref="CodeSurface.Options"/>'s meaning, lowered by the same code. Null offers nothing.
    /// </summary>
    public VisualNode? Options { get; init; }

    /// <summary>Where <see cref="Options"/> stands: its top left, in the surface's coordinates.</summary>
    public Point OptionsOrigin { get; init; }

    /// <summary>
    /// Which option the keyboard is on, counted in tree order over the pressables inside <see cref="Options"/> whose
    /// role is <see cref="PressableRole.Option"/>, or -1. The web lowers it as the door's <c>aria-activedescendant</c>,
    /// and Photon announces that row selected.
    /// </summary>
    public int HighlightedOption { get; init; } = -1;

    /// <summary>
    /// What the surface EXPLAINS over its grid: the hint of the call being typed. Each note stands at its
    /// <see cref="Positioned.Start"/> and <see cref="Positioned.Top"/> in the surface's own coordinates, at the size it
    /// asks for, and is drawn over the grid and the entry's carets. A note takes the pointer: a press on one is the
    /// note's, never the grid's under it. <see cref="CodeSurface.Notes"/>' meaning, lowered by the same code. None by
    /// default.
    /// </summary>
    public IReadOnlyList<Positioned> Notes { get; init; } = [];

    /// <summary>Told how much room the surface has for its options and its notes: <see cref="CodeSurface.OnRoomChanged"/>'s
    /// meaning, told by the same code.</summary>
    public Action<SurfaceRoom>? OnRoomChanged { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
