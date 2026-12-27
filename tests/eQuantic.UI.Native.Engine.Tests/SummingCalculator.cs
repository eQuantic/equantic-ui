using System.Globalization;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A calculator written to prove the seam, never to be one: it claims an input that begins with <c>=</c> and reads
/// it as terms joined by <c>+</c>, each a product of numbers, cells (<c>A1</c>) and ranges (<c>A1:A9</c>, summed),
/// with <c>SUM(…)</c> around the whole as a plain bracket. It parses once, at <see cref="Bind"/>, computes at each
/// <see cref="Recalculate"/> in an order that puts every cell after the cells it reads and names the cells of a cycle,
/// and records what the document asked of it, so a test can count how often a cell was evaluated and how often the
/// walk was asked for.
/// </summary>
internal sealed class SummingCalculator : ISheetCalculator
{
    private readonly Dictionary<long, List<List<Factor>>> _formulas = new();

    /// <summary>Each cell computed, in order.</summary>
    public List<CellRef> Evaluated { get; } = new();

    /// <summary>The cells each step wrote, moved or took out, as it was handed them.</summary>
    public List<IReadOnlyList<CellRef>> Asked { get; } = new();

    /// <summary>Of those, the cells each step left owing a value.</summary>
    public List<IReadOnlyList<CellRef>> Owed { get; } = new();

    /// <summary>What a test does with a step before it is computed.</summary>
    public Action<SheetRecalculation>? Stepping { get; set; }

    /// <summary>Each <see cref="Bind"/> call, in order.</summary>
    public List<(CellRef Cell, string Input)> Bound { get; } = new();

    /// <summary>The cells that hold a claimed input now.</summary>
    public IEnumerable<CellRef> Formulas => _formulas.Keys.Select(CellRef.FromKey).OrderBy(cell => cell);

    public SheetDocument? Holder { get; set; }

    public IReadOnlyList<CellRef> Circular { get; private set; } = [];

    public ISheetEntryAssist? Assist => null;

    /// <summary>What an entry typed into a cell is stored as: as it was typed, until a test hands it a reading.</summary>
    public Func<string, SheetEntryReading> Reading { get; set; } = typed => new(typed, SheetEntryProblem.None);

    public SheetEntryReading Store(string typed) => Reading(typed);

    public string Display(string input) => input;

    public bool Claims(string input) => input.StartsWith('=');

    public void Bind(CellRef cell, string input)
    {
        Bound.Add((cell, input));
        _formulas.Remove(cell.Key);
        if (Claims(input)) _formulas[cell.Key] = Parse(input);
    }

    public void Recalculate(SheetRecalculation step)
    {
        Asked.Add(step.Written.ToList());
        Owed.Add(step.Written.Where(step.Owed).ToList());
        Stepping?.Invoke(step);

        var follows = Following(step.Written);
        var ordered = follows.Concat(Circular).Select(cell => cell.Key).ToHashSet();
        // A cell on a cycle holds 0 before anything is computed, and what the step wrote and no written cell reaches
        // reads only cells that are settled already.
        foreach (var cell in Circular) step.Hold(cell, SheetValue.FromNumber(0));
        foreach (var cell in step.Written)
            if (step.Owed(cell) && !ordered.Contains(cell.Key)) Compute(step, cell);
        foreach (var cell in follows) Compute(step, cell);
    }

    private void Compute(SheetRecalculation step, CellRef cell)
    {
        Evaluated.Add(cell);
        step.Hold(cell, Evaluate(cell, step.Document));
    }

    private SheetValue Evaluate(CellRef cell, SheetDocument document)
    {
        var total = 0.0;
        foreach (var term in _formulas[cell.Key])
        {
            var product = 1.0;
            foreach (var factor in term)
            {
                if (factor.Range is not { } range)
                {
                    product *= factor.Number;
                    continue;
                }
                var sum = 0.0;
                for (var row = range.TopRow; row <= range.BottomRow; row++)
                {
                    for (var col = range.LeftCol; col <= range.RightCol; col++)
                    {
                        var value = document.GetValue(new CellRef(row, col));
                        if (value.Kind == SheetValueKind.Error) return value;
                        if (value.Kind == SheetValueKind.Empty) continue;
                        if (value.Kind != SheetValueKind.Number) return SheetValue.FromError(SheetError.Value);
                        sum += value.Number;
                    }
                }
                product *= sum;
            }
            total += product;
        }
        return SheetValue.FromNumber(total);
    }

    /// <summary>The cells that follow a changed one, each after what it reads; the cells of a cycle are named.</summary>
    private List<CellRef> Following(IReadOnlyList<CellRef> changed)
    {
        // Everything that follows a changed cell, through other cells too.
        var following = new HashSet<long>();
        var frontier = new Queue<CellRef>(changed);
        while (frontier.Count > 0)
        {
            var read = frontier.Dequeue();
            foreach (var key in _formulas.Keys)
                if (Reads(key, read) && following.Add(key)) frontier.Enqueue(CellRef.FromKey(key));
        }

        // A cell on a cycle reaches itself through the following cells.
        var cyclic = new HashSet<long>();
        foreach (var start in following)
        {
            var seen = new HashSet<long>();
            var walk = new Queue<long>();
            walk.Enqueue(start);
            while (walk.Count > 0 && !cyclic.Contains(start))
            {
                var at = walk.Dequeue();
                foreach (var key in following)
                {
                    if (!Reads(key, CellRef.FromKey(at)) || !seen.Add(key)) continue;
                    if (key == start) cyclic.Add(start);
                    walk.Enqueue(key);
                }
            }
        }
        Circular = cyclic.Select(CellRef.FromKey).OrderBy(cell => cell).ToList();

        // The rest, each after the cells it reads.
        var order = new List<CellRef>();
        var pending = following.Where(key => !cyclic.Contains(key)).ToList();
        while (pending.Count > 0)
        {
            var ready = pending.Where(key => !pending.Any(other => other != key && Reads(key, CellRef.FromKey(other)))).ToList();
            if (ready.Count == 0) break;
            foreach (var key in ready.OrderBy(key => key))
            {
                order.Add(CellRef.FromKey(key));
                pending.Remove(key);
            }
        }
        return order;
    }

    public IReadOnlyList<SheetCellInput> Shift(SheetShift shift) => [];

    public string Relocate(string input, CellRef from, CellRef to) => input;

    public IReadOnlyList<SheetCellInput> Move(SheetRange source, CellRef to) => [];

    private bool Reads(long formula, CellRef cell) =>
        _formulas[formula].Any(term => term.Any(factor => factor.Range is { } range && range.Contains(cell)));

    private static List<List<Factor>> Parse(string input)
    {
        var text = input[1..].Trim();
        if (text.StartsWith("SUM(", StringComparison.Ordinal) && text.EndsWith(')')) text = text[4..^1];
        var terms = new List<List<Factor>>();
        foreach (var term in text.Split('+'))
        {
            var factors = new List<Factor>();
            foreach (var piece in term.Split('*').Select(factor => factor.Trim()))
            {
                if (double.TryParse(piece, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                {
                    factors.Add(new Factor(number, null));
                    continue;
                }
                var ends = piece.Split(':');
                var first = CellRef.ParseA1(ends[0]) ?? throw new FormatException(input);
                var last = ends.Length > 1 ? CellRef.ParseA1(ends[1]) ?? throw new FormatException(input) : first;
                factors.Add(new Factor(0, new SheetRange(first, last)));
            }
            terms.Add(factors);
        }
        return terms;
    }

    /// <summary>A number written in a formula, or the range it reads.</summary>
    private sealed record Factor(double Number, SheetRange? Range);
}
