namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The engine that computes a sheet's formulas (#989): what an app gives <see cref="SheetController"/> to make
/// <c>=1+1</c> show <c>2</c>. It claims an input that begins with <c>=</c>, reads it once, when the sheet binds it, by
/// Excel's grammar, keeps what it reads in a graph, and after each step (<see cref="SheetDocument.BeginStep"/>) answers
/// which cells follow what the step changed, each after the cells it reads and none a second time, so the sheet evaluates
/// them in that order and no cell that does not follow is touched. The functions are the catalog's, an app's own among
/// them. A calculator serves one sheet.
/// </summary>
/// <remarks>
/// A cell stores its formula in Excel's own form, <c>=SUM(1.5,2)</c>, whatever the culture; the person types and reads it in
/// the culture's, <c>=SUM(1,5;2)</c> in Brazil (<see cref="Store"/> and <see cref="Display"/>). A cell on a circular
/// reference holds 0, as Excel shows it, and <see cref="Circular"/> names it.
/// </remarks>
public sealed class FormulaCalculator : ISheetCalculator
{
    private readonly FormulaCatalog _catalog;
    private readonly FormulaGraph _graph = new();
    private SheetDocument? _holder;
    private FormulaEvaluator? _evaluator;

    /// <summary>A calculator over <paramref name="catalog"/>, <see cref="FormulaCatalog.Standard"/> when none is given.</summary>
    public FormulaCalculator(FormulaCatalog? catalog = null) => _catalog = catalog ?? FormulaCatalog.Standard;

    /// <inheritdoc />
    public SheetDocument? Holder
    {
        get => _holder;
        set
        {
            _holder = value;
            _evaluator = null;
        }
    }

    /// <inheritdoc />
    public ISheetEntryAssist? Assist => null;

    /// <inheritdoc />
    public bool Claims(string input) => input.Length > 0 && input[0] == '=';

    /// <inheritdoc />
    public void Bind(CellRef cell, string input)
    {
        if (!Claims(input))
        {
            _graph.Bind(cell, false, null, null);
            return;
        }
        var read = new FormulaParser(input, FormulaDialect.Excel).Parse();
        if (read.Root is not { } root)
        {
            _graph.Bind(cell, true, null, null);
            return;
        }
        _graph.Bind(cell, true, root, new FormulaReferences(root, _catalog));
    }

    /// <inheritdoc />
    public SheetValue Evaluate(CellRef cell, SheetDocument document)
    {
        var vertex = _graph.Find(cell.Key);
        if (vertex is null || !vertex.Claimed) return SheetValue.Empty;
        if (vertex.Formula is not { } formula) return SheetValue.FromError(SheetError.Name);
        _evaluator ??= new FormulaEvaluator(document, _catalog);
        return _evaluator.Evaluate(formula, cell);
    }

    /// <inheritdoc />
    public IReadOnlyList<CellRef> Dependents(IReadOnlyList<CellRef> changed)
    {
        var order = _graph.Order(changed);
        var cells = new List<CellRef>(order.Count);
        foreach (var vertex in order) cells.Add(vertex.Cell);
        return cells;
    }

    /// <inheritdoc />
    public IReadOnlyList<CellRef> Circular
    {
        get
        {
            var cells = new List<CellRef>();
            foreach (var vertex in _graph.Cyclic()) cells.Add(vertex.Cell);
            cells.Sort((a, b) => a.Row != b.Row ? a.Row - b.Row : a.Col - b.Col);
            return cells;
        }
    }

    /// <inheritdoc />
    public SheetEntryReading Store(string typed) =>
        new FormulaEntry(FormulaDialect.OfTheCulture(Words())).Store(typed);

    /// <inheritdoc />
    public string Display(string input)
    {
        var read = new FormulaParser(input, FormulaDialect.Excel).Parse();
        return read.Root is { } root ? new FormulaWriter(FormulaDialect.OfTheCulture(Words())).Write(root) : input;
    }

    /// <summary>The words for true and false the sheet reads and writes.</summary>
    private SheetValueReader Words() => _holder is { } holder ? holder.Reader : SheetValueReader.Default;

    /// <inheritdoc />
    public IReadOnlyList<SheetCellInput> Shift(SheetShift shift) =>
        throw new NotImplementedException("References that follow an insert or a delete are slice 7c.");

    /// <inheritdoc />
    public string Relocate(string input, CellRef from, CellRef to) =>
        throw new NotImplementedException("References that follow a fill or a copy are slice 7c.");

    /// <inheritdoc />
    public IReadOnlyList<SheetCellInput> Move(SheetRange source, CellRef to) =>
        throw new NotImplementedException("References that follow a moved range are slice 7c.");
}
