namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Evaluates a formula's tree as Excel does (#989): arithmetic on doubles, a result that is no finite number being
/// <c>#NUM!</c> and a division by zero <c>#DIV/0!</c>; text the culture reads as a number taken as one in arithmetic;
/// <c>TRUE</c> as 1; an empty cell as 0 or as nothing; comparison across kinds; the first error an operand holds as the
/// result; a date plus or minus a number a date, and a date minus a date a number. An operator's answer too small to be
/// held with all its digits is 0, and so is a cell's. Nothing throws: an error is a value and travels as one. A name that
/// is none is <c>#NAME?</c>, and so is a function the catalog does not hold.
/// </summary>
/// <remarks>
/// A range read as one value is the cell on the formula's own row or column. Where a function reads many values
/// (<see cref="FormulaReading.Values"/>), an operator or a function of one value over a range is computed place by place,
/// into an array (#2212). A chain of operators of one precedence is evaluated down the tree's left spine in a loop, so a
/// formula of thousands of terms costs no stack; what recurses is nesting (parentheses, calls, signs), which the parser
/// caps at 64. The evaluator reads one document's cells and keeps the cell it evaluates for, so it serves one evaluation
/// at a time.
/// </remarks>
internal sealed class FormulaEvaluator
{
    /// <summary>The smallest number a double holds with all its digits. Excel holds none below it, though a function may
    /// answer one to another: <c>EXP(-745)=0</c> is false, and <c>EXP(-745)</c> in a cell is 0.</summary>
    private const double SmallestNumber = 2.2250738585072014E-308;

    private readonly SheetDocument _document;
    private readonly FormulaCatalog _catalog;
    private FormulaCoercion _values;
    private FormulaGrid? _grid;
    private FormulaStep? _step;
    private CellRef _at;

    public FormulaEvaluator(SheetDocument document, FormulaCatalog catalog)
    {
        _document = document;
        _catalog = catalog;
        _values = new FormulaCoercion(document.Reader);
    }

    /// <summary>The value of <paramref name="formula"/> written at <paramref name="at"/>, which is what its relative
    /// ranges are intersected with, in <paramref name="step"/>. An answer that is nothing is 0, as a formula that points at
    /// an empty cell shows it. It is worth nothing when the step found cells the walk still owes
    /// (<see cref="FormulaStep.Awaited"/>).</summary>
    public SheetValue Evaluate(FormulaNode formula, CellRef at, FormulaStep step)
    {
        step.Begin();
        _at = at;
        _step = step;
        _grid = new FormulaGrid(_document, step);
        _values = new FormulaCoercion(_document.Reader, step.Numbers);
        var value = Operand(formula, false).Scalar(_grid, at);
        if (value.Kind == SheetValueKind.Empty) return SheetValue.FromNumber(0);
        return value.Kind == SheetValueKind.Number ? Held(value.Number) : value;
    }

    /// <summary>What <paramref name="node"/> is, a value, a reference or an array, where <paramref name="many"/> says
    /// whether many values are read there.</summary>
    internal FormulaOperand Operand(FormulaNode node, bool many)
    {
        switch (node)
        {
            case FormulaNumber number:
                return SheetValue.FromNumber(number.Value);
            case FormulaText text:
                return SheetValue.FromText(text.Value);
            case FormulaBoolean boolean:
                return SheetValue.FromBoolean(boolean.Value);
            case FormulaError error:
                return Error(error.Error);
            case FormulaCell cell:
                return FormulaOperand.FromReference(new SheetRange(new CellRef(cell.Row, cell.Col)));
            case FormulaRange range:
                return FormulaOperand.FromReference(range.Area);
            case FormulaGroup group:
                return Operand(group.Inner, many);
            case FormulaMissing:
                return SheetValue.Empty;
            case FormulaUnary unary:
                return EachPlace(Operand(unary.Operand, many), many, unary.Sign == FormulaOperator.Add ? Same : Negate);
            case FormulaPercent percent:
                return EachPlace(Operand(percent.Operand, many), many, Hundredth);
            case FormulaBinary binary:
                return Chain(binary, many);
            case FormulaCall call:
                return Call(call, many);
            default:
                return Error(SheetError.Name);
        }
    }

    private static FormulaOperand Error(SheetError error) => FormulaOperand.FromError(error);

    /// <summary><paramref name="change"/> applied to an operand's one value, or to each place of it where many are read.</summary>
    private FormulaOperand EachPlace(FormulaOperand operand, bool many, Func<SheetValue, SheetValue> change)
    {
        if (!many || !operand.IsMany) return change(operand.Scalar(_grid!, _at));
        if (ArrayOf(operand) is not { } array) return Error(SheetError.Number);
        var held = new List<SheetValue>();
        for (var row = 0; row < array.Rows.Stored; row++)
            for (var col = 0; col < array.Cols.Stored; col++) held.Add(change(array.At(row, col)));
        return FormulaOperand.FromArray(new FormulaArray(array.Rows, array.Cols, held));
    }

    /// <summary>A plus: the value as it is, a text staying a text.</summary>
    private static SheetValue Same(SheetValue value) => value;

    private SheetValue Negate(SheetValue value)
    {
        if (value.Kind == SheetValueKind.Error) return value;
        var error = _values.ToNumber(value, out var number);
        return error != SheetError.None ? SheetValue.FromError(error) : Held(-number);
    }

    private SheetValue Hundredth(SheetValue value)
    {
        if (value.Kind == SheetValueKind.Error) return value;
        var error = _values.ToNumber(value, out var number);
        return error != SheetError.None ? SheetValue.FromError(error) : Held(number / 100);
    }

    /// <summary>A chain of binary operators, its leftmost operand evaluated first and each link applied in turn.</summary>
    private FormulaOperand Chain(FormulaBinary binary, bool many)
    {
        var spine = new List<FormulaBinary>();
        FormulaNode current = binary;
        while (current is FormulaBinary link)
        {
            spine.Add(link);
            current = link.Left;
        }
        var result = Operand(current, many);
        for (var i = spine.Count - 1; i >= 0; i--)
        {
            var link = spine[i];
            var right = Operand(link.Right, many);
            if (link.Operator == FormulaOperator.Intersect) result = Intersect(result, right);
            else if (link.Operator == FormulaOperator.Range) result = Span(result, right);
            else if (many && (result.IsMany || right.IsMany)) result = PlaceByPlace(link.Operator, result, right);
            else result = Apply(link.Operator, result.Scalar(_grid!, _at), right.Scalar(_grid!, _at));
        }
        return result;
    }

    /// <summary>The cells two references share: <c>#NULL!</c> when there are none, <c>#VALUE!</c> when an operand is
    /// not a reference.</summary>
    private static FormulaOperand Intersect(FormulaOperand left, FormulaOperand right)
    {
        if (!left.IsReference || !right.IsReference) return Error(SheetError.Value);
        var a = left.Area;
        var b = right.Area;
        var top = Math.Max(a.TopRow, b.TopRow);
        var bottom = Math.Min(a.BottomRow, b.BottomRow);
        var leftCol = Math.Max(a.LeftCol, b.LeftCol);
        var rightCol = Math.Min(a.RightCol, b.RightCol);
        if (top > bottom || leftCol > rightCol) return Error(SheetError.Null);
        return FormulaOperand.FromReference(new SheetRange(new CellRef(top, leftCol), new CellRef(bottom, rightCol)));
    }

    /// <summary>The range two references span, <c>C1:INDEX(C1:F1,3)</c>: the smallest rectangle that holds both. An operand
    /// that is an error is the answer, and any other that is no reference is <c>#VALUE!</c>.</summary>
    private static FormulaOperand Span(FormulaOperand left, FormulaOperand right)
    {
        if (!left.IsReference) return NoReference(left);
        if (!right.IsReference) return NoReference(right);
        var a = left.Area;
        var b = right.Area;
        return FormulaOperand.FromReference(new SheetRange(
            new CellRef(Math.Min(a.TopRow, b.TopRow), Math.Min(a.LeftCol, b.LeftCol)),
            new CellRef(Math.Max(a.BottomRow, b.BottomRow), Math.Max(a.RightCol, b.RightCol))));
    }

    private static FormulaOperand NoReference(FormulaOperand operand) =>
        !operand.IsList && operand.Value.Kind == SheetValueKind.Error ? operand : Error(SheetError.Value);

    /// <summary>An operator over two operands of which one holds many values, computed for each place.</summary>
    private FormulaOperand PlaceByPlace(FormulaOperator op, FormulaOperand left, FormulaOperand right)
    {
        if (ArrayOf(left) is not { } a || ArrayOf(right) is not { } b) return Error(SheetError.Number);
        var rows = FormulaAxis.Combine(a.Rows, b.Rows);
        var cols = FormulaAxis.Combine(a.Cols, b.Cols);
        if (!FormulaArray.Fits(rows, cols)) return Error(SheetError.Number);
        var held = new FormulaArrayValues();
        for (var row = 0; row < rows.Stored; row++)
            for (var col = 0; col < cols.Stored; col++)
                if (!held.Add(Apply(op, a.At(row, col), b.At(row, col)))) return Error(SheetError.Number);
        return FormulaOperand.FromArray(new FormulaArray(rows, cols, held.Values));
    }

    /// <summary>The operand's values place by place, null when they are more than an array holds.</summary>
    internal FormulaArray? ArrayOf(FormulaOperand operand)
    {
        if (operand.Array is { } array) return array;
        var one = new FormulaAxis(1, 1);
        if (!operand.IsReference) return new FormulaArray(one, one, new List<SheetValue> { operand.Value });
        var area = operand.Area;
        var cells = _grid!.Places(area);
        var lastRow = -1;
        var lastCol = -1;
        foreach (var cell in cells)
        {
            lastRow = Math.Max(lastRow, cell.Row);
            lastCol = Math.Max(lastCol, cell.Col);
        }
        // The line past the last one held stands for every empty one after it.
        var rows = new FormulaAxis(area.RowCount, Math.Min(area.RowCount, lastRow + 2));
        var cols = new FormulaAxis(area.ColCount, Math.Min(area.ColCount, lastCol + 2));
        if (!FormulaArray.Fits(rows, cols)) return null;
        var held = new List<SheetValue>();
        for (var i = 0; i < rows.Stored * cols.Stored; i++) held.Add(SheetValue.Empty);
        foreach (var cell in cells) held[cell.Row * cols.Stored + cell.Col] = cell.Value;
        return new FormulaArray(rows, cols, held);
    }

    private SheetValue Apply(FormulaOperator op, SheetValue left, SheetValue right)
    {
        if (left.Kind == SheetValueKind.Error) return left;
        // The left operand is read first: an arithmetic operator reads it as a number before it looks at the right one,
        // so "x"+NA() is #VALUE!, where a comparison or a join has no reading that can fail and the right error is its answer.
        if (IsArithmetic(op)) return Arithmetic(op, left, right);
        if (right.Kind == SheetValueKind.Error) return right;
        switch (op)
        {
            case FormulaOperator.Concat:
            {
                var error = _values.ToText(left, out var a);
                if (error != SheetError.None) return SheetValue.FromError(error);
                error = _values.ToText(right, out var b);
                if (error != SheetError.None) return SheetValue.FromError(error);
                return SheetValue.FromText(FormulaCoercion.Cut(a + b));
            }
            case FormulaOperator.Equal:
                return SheetValue.FromBoolean(_values.Compare(left, right) == 0);
            case FormulaOperator.NotEqual:
                return SheetValue.FromBoolean(_values.Compare(left, right) != 0);
            case FormulaOperator.Less:
                return SheetValue.FromBoolean(_values.Compare(left, right) < 0);
            case FormulaOperator.Greater:
                return SheetValue.FromBoolean(_values.Compare(left, right) > 0);
            case FormulaOperator.LessOrEqual:
                return SheetValue.FromBoolean(_values.Compare(left, right) <= 0);
            case FormulaOperator.GreaterOrEqual:
                return SheetValue.FromBoolean(_values.Compare(left, right) >= 0);
            default:
                return SheetValue.FromError(SheetError.Value);
        }
    }

    private static bool IsArithmetic(FormulaOperator op) =>
        op == FormulaOperator.Add || op == FormulaOperator.Subtract || op == FormulaOperator.Multiply
        || op == FormulaOperator.Divide || op == FormulaOperator.Power;

    /// <summary>An arithmetic operator's answer: its left operand's error, or its failed reading as a number, before the right
    /// operand's own, which is Excel's order (<c>"x"+NA()</c> is <c>#VALUE!</c>, <c>NA()+"x"</c> is <c>#N/A</c>).</summary>
    private SheetValue Arithmetic(FormulaOperator op, SheetValue left, SheetValue right)
    {
        var error = _values.ToNumber(left, out var x);
        if (error != SheetError.None) return SheetValue.FromError(error);
        error = _values.ToNumber(right, out var y);
        if (error != SheetError.None) return SheetValue.FromError(error);
        switch (op)
        {
            case FormulaOperator.Add:
                return Dated(x + y, left.Kind == SheetValueKind.Date || right.Kind == SheetValueKind.Date);
            case FormulaOperator.Subtract:
                // A date less a date is the days between them; a date less a number is a date.
                return Dated(x - y, left.Kind == SheetValueKind.Date && right.Kind != SheetValueKind.Date);
            case FormulaOperator.Multiply:
                return Held(x * y);
            case FormulaOperator.Divide:
                return y == 0 ? SheetValue.FromError(SheetError.DivideByZero) : Held(x / y);
            case FormulaOperator.Power:
                // POWER owns the rule, so the operator and the function cannot differ.
                var power = PowerFunction.Of(x, y);
                return power.Kind == SheetValueKind.Number ? Held(power.Number) : power;
            default:
                return SheetValue.FromError(SheetError.Value);
        }
    }

    /// <summary>The number, or <c>#NUM!</c> when it is no finite one; a negative zero is zero.</summary>
    private static SheetValue Finite(double number)
    {
        if (double.IsNaN(number) || double.IsInfinity(number)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(number == 0 ? 0 : number);
    }

    /// <summary>What an operator or a cell holds of a number: one below <see cref="SmallestNumber"/> in size is
    /// zero.</summary>
    private static SheetValue Held(double number) => Finite(Math.Abs(number) < SmallestNumber ? 0 : number);

    private static SheetValue Dated(double number, bool isDate)
    {
        var value = Held(number);
        if (!isDate || value.Kind == SheetValueKind.Error) return value;
        return SheetValue.FromSerial(value.Number);
    }

    private FormulaOperand Call(FormulaCall call, bool many)
    {
        var function = _catalog.Find(call.Name);
        if (function is null) return Error(SheetError.Name);
        if (!Accepts(function, call.Arguments.Count)) return Error(SheetError.Value);
        var operands = new FormulaOperands(this, call, function, many);
        var arguments = new FormulaArguments(_values, _grid!, _at, _step!, operands);
        var result = Invoke(function, operands, arguments);
        return arguments.ReadsPlaceByPlace ? Lifted(function, operands) : result;
    }

    /// <summary>One call of the function over its arguments, and what its answer is worth: the first error an argument it
    /// read held, a number held to what an operator's is, and a reference only where something recalculates it.</summary>
    private FormulaOperand Invoke(FormulaFunction function, FormulaOperands operands, FormulaArguments arguments)
    {
        FormulaOperand result;
        try
        {
            result = function.Evaluate(arguments);
        }
        catch (Exception)
        {
            // An app's own function that fails answers #VALUE!, as a failing user-defined function does in Excel: an
            // error is a value of the sheet, and a throw would leave the step, and the edit, half done.
            return Error(SheetError.Value);
        }
        if (arguments.Error != SheetError.None) return Error(arguments.Error);
        if (result.IsReference)
            return function.Volatile || operands.Holds(result.Area) ? result : Error(SheetError.Reference);
        if (result.Array is not null) return result;
        // No finite number is #NUM!, and zero has no sign.
        return result.Value.Kind == SheetValueKind.Number ? Finite(result.Value.Number) : result;
    }

    /// <summary>
    /// A function of one value called where many are read, over an argument that holds many: it is called for each place,
    /// each argument that reads one value and holds many answering its value there. Which those are is what the function's
    /// own parameters say.
    /// </summary>
    private FormulaOperand Lifted(FormulaFunction function, FormulaOperands operands)
    {
        var arrays = new List<FormulaArray?>();
        var rows = new FormulaAxis(1, 1);
        var cols = new FormulaAxis(1, 1);
        for (var i = 0; i < operands.Count; i++)
        {
            FormulaArray? array = null;
            if (operands.Reading(i) == FormulaReading.Value && operands.Get(i).IsMany)
            {
                array = ArrayOf(operands.Get(i));
                if (array is null) return Error(SheetError.Number);
                rows = FormulaAxis.Combine(rows, array.Rows);
                cols = FormulaAxis.Combine(cols, array.Cols);
            }
            arrays.Add(array);
        }
        if (!FormulaArray.Fits(rows, cols)) return Error(SheetError.Number);

        var held = new FormulaArrayValues();
        for (var row = 0; row < rows.Stored; row++)
        {
            for (var col = 0; col < cols.Stored; col++)
            {
                var place = new List<FormulaOperand?>();
                foreach (var array in arrays)
                {
                    if (array is null) place.Add(null);
                    else place.Add(array.At(row, col));
                }
                var arguments = new FormulaArguments(_values, _grid!, _at, _step!, operands, place);
                var answer = Invoke(function, operands, arguments);
                // A place holds one value: a reference of one cell is read, and of more is #VALUE!.
                var value = !answer.IsReference ? answer.Scalar(_grid!, _at)
                    : answer.Area.IsSingleCell ? _grid!.Read(answer.Area.TopLeft)
                    : SheetValue.FromError(SheetError.Value);
                if (!held.Add(value)) return Error(SheetError.Number);
            }
        }
        return FormulaOperand.FromArray(new FormulaArray(rows, cols, held.Values));
    }

    /// <summary>Whether a call of <paramref name="count"/> arguments has what the function asks: every parameter that is
    /// not optional, and no more than it names unless one repeats.</summary>
    private static bool Accepts(FormulaFunction function, int count)
    {
        var required = 0;
        var repeats = false;
        foreach (var parameter in function.Parameters)
        {
            if (!parameter.Optional) required++;
            if (parameter.Repeating) repeats = true;
        }
        return count >= required && (repeats || count <= function.Parameters.Count);
    }
}
