namespace eQuantic.UI.Sheet;

/// <summary>
/// What computes the inputs it claims, given to a document: the seam a formula engine plugs into (#989). The document
/// tells it every input it holds (<see cref="Bind"/>), claimed or not, so it parses a formula once and keeps what it
/// reads; after each step (<see cref="SheetDocument.BeginStep"/>) it asks which cells follow the cells the step changed
/// (<see cref="Dependents"/>) and evaluates them in the order it is answered (<see cref="Evaluate"/>). The order, the
/// references and the cycles are the calculator's to answer; the document keeps the inputs and the values. One
/// calculator serves one document, because what it keeps is one sheet's graph.
/// </summary>
public interface ISheetCalculator
{
    /// <summary>The document that holds this calculator, or null while none does. Set by the document, which refuses a
    /// calculator another document holds and clears it when it lets the calculator go.</summary>
    SheetDocument? Holder { get; set; }

    /// <summary>Whether <paramref name="input"/> is one this calculator computes, a formula's <c>=</c> being the usual
    /// sign.</summary>
    bool Claims(string input);

    /// <summary>
    /// The input the document now holds at <paramref name="cell"/>, claimed or not, empty when it holds nothing. A
    /// claimed input is read once and what it reads recorded, and what the calculator held at the cell before is
    /// forgotten, so a formula replaced by a number follows nothing. Every write reaches it, an import's cached value
    /// and an undo included.
    /// </summary>
    void Bind(CellRef cell, string input);

    /// <summary>The value of the formula bound at <paramref name="cell"/>, reading what it reads from
    /// <paramref name="document"/>. It parses nothing.</summary>
    SheetValue Evaluate(CellRef cell, SheetDocument document);

    /// <summary>
    /// The claimed cells whose values follow any of <paramref name="changed"/>, through other cells too, each once, in
    /// an order that puts every cell after the cells it reads: a cell of <paramref name="changed"/> is answered only
    /// when it follows another of them. A cell on a cycle is left out and named by <see cref="Circular"/>. The walk
    /// covers the changed cells together, so a step that wrote a thousand cells asks once.
    /// </summary>
    IReadOnlyList<CellRef> Dependents(IReadOnlyList<CellRef> changed);

    /// <summary>The cells that are on a cycle as the walks so far found them, in the order the sheet reads (the top
    /// left first), none when there is none. A cell leaves the list when a walk that reaches it finds it on none or when
    /// it is bound to something else, so the report stays while the cycle does and goes when it is broken. The document
    /// gives each the value 0, as Excel shows a circular reference, before it evaluates what follows them.</summary>
    IReadOnlyList<CellRef> Circular { get; }

    /// <summary>The calculator moves its formulas with an insert or a delete, and answers every formula whose TEXT
    /// changed, at its new place.</summary>
    IReadOnlyList<SheetCellInput> Shift(SheetShift shift);

    /// <summary><paramref name="input"/> as it reads when copied from <paramref name="from"/> to <paramref name="to"/>
    /// (a fill, a copy, Ctrl+Enter): relative references shift and anchored ones hold.</summary>
    string Relocate(string input, CellRef from, CellRef to);

    /// <summary>The formulas elsewhere that read into <paramref name="source"/> follow it to <paramref name="to"/>,
    /// answered as their new texts.</summary>
    IReadOnlyList<SheetCellInput> Move(SheetRange source, CellRef to);

    /// <summary>
    /// What the cell stores for an entry the person <paramref name="typed"/> in the culture, a claimed one: the input in
    /// the form the calculator stores (a formula's references and names normalised, the culture's punctuation written
    /// as Excel's), or the problem that keeps the entry open when it cannot be read. Only a typed entry passes
    /// through it: an app's own write (<see cref="SheetDocument.SetCell"/>) stores what it is given.
    /// </summary>
    SheetEntryReading Store(string typed);

    /// <summary>
    /// What the cell stores, <paramref name="input"/>, as the person reads it in the culture: a claimed input with the
    /// culture's decimal separator, list separator and words for true and false, and any other input as it is. What
    /// <see cref="Store"/> reads back.
    /// </summary>
    string Display(string input);

    /// <summary>What the entry needs to edit a claimed input, or null for a calculator that offers none.</summary>
    ISheetEntryAssist? Assist { get; }
}
