namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The arguments of one call as operands (#2212), each evaluated the first time something reads it and kept: a branch a
/// function does not take is never evaluated, so it costs nothing, reads nothing and waits for nothing.
/// </summary>
internal sealed class FormulaOperands
{
    private readonly FormulaEvaluator _evaluator;
    private readonly FormulaCall _call;
    private readonly FormulaFunction _function;
    private readonly List<FormulaOperand?> _read = new();

    /// <param name="evaluator">The evaluation the call is part of.</param>
    /// <param name="call">The call.</param>
    /// <param name="function">The function it calls, whose parameters say how each argument is read.</param>
    /// <param name="many">Whether the call stands where many values are read.</param>
    public FormulaOperands(FormulaEvaluator evaluator, FormulaCall call, FormulaFunction function, bool many)
    {
        _evaluator = evaluator;
        _call = call;
        _function = function;
        Many = many;
        for (var i = 0; i < call.Arguments.Count; i++) _read.Add(null);
    }

    public int Count => _call.Arguments.Count;

    /// <summary>An operand's values place by place, null when they are more than an array holds.</summary>
    public FormulaArray? ArrayOf(FormulaOperand operand) => _evaluator.ArrayOf(operand);

    /// <summary>Whether the call stands where many values are read.</summary>
    public bool Many { get; }

    /// <summary>How the function reads the argument at <paramref name="index"/>.</summary>
    public FormulaReading Reading(int index) => _function.ReadingOf(index);

    /// <summary>Whether the call leaves the argument out, <c>=OFFSET(C1,,1)</c>.</summary>
    public bool IsMissing(int index) => index < 0 || index >= Count || _call.Arguments[index] is FormulaMissing;

    /// <summary>The argument: as many values where its parameter reads many or its function measures them, as a reference
    /// where it reads one, and as the call stands where it reads one value.</summary>
    public FormulaOperand Get(int index)
    {
        if (_read[index] is { } read) return read;
        var reading = Reading(index);
        var many = reading == FormulaReading.Values || (reading == FormulaReading.Value && Many)
            || (reading == FormulaReading.Reference && _function.MeasuresArrays);
        var operand = _evaluator.Operand(_call.Arguments[index], many);
        _read[index] = operand;
        return operand;
    }

    /// <summary>Whether <paramref name="cells"/> lie inside a reference one of the arguments read holds, one whose cells
    /// are read: a <see cref="FormulaReading.Reference"/> argument makes no edge, so it does not count.</summary>
    public bool Holds(SheetRange cells)
    {
        var last = new CellRef(cells.BottomRow, cells.RightCol);
        for (var i = 0; i < Count; i++)
        {
            if (_read[i] is not { } operand || !operand.IsReference || Reading(i) == FormulaReading.Reference) continue;
            if (operand.Area.Contains(cells.TopLeft) && operand.Area.Contains(last)) return true;
        }
        return false;
    }
}
