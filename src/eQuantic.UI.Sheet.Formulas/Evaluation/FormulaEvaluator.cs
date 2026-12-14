namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Evaluates a formula's tree as Excel does (#989): arithmetic on doubles, a result that is no finite number being
/// <c>#NUM!</c> and a division by zero <c>#DIV/0!</c>; text the culture reads as a number taken as one in arithmetic;
/// <c>TRUE</c> as 1; an empty cell as 0 or as nothing; comparison across kinds; the first error an operand holds as the
/// result; a date plus or minus a number a date, and a date minus a date a number. Nothing throws: an error is a value
/// and travels as one. A name that is none is <c>#NAME?</c>, and so is a function the catalog does not hold.
/// </summary>
/// <remarks>A chain of operators of one precedence is evaluated down the tree's left spine in a loop, so a formula of
/// thousands of terms costs no stack; what recurses is nesting (parentheses, calls, signs), which the parser caps at 64.
/// The evaluator reads one document's cells and keeps the cell it evaluates for, so it serves one evaluation at a time.</remarks>
internal sealed class FormulaEvaluator
{
    private readonly SheetDocument _document;
    private readonly FormulaCatalog _catalog;
    private FormulaCoercion _values;
    private CellRef _at;

    public FormulaEvaluator(SheetDocument document, FormulaCatalog catalog)
    {
        _document = document;
        _catalog = catalog;
        _values = new FormulaCoercion(document.Reader);
    }

    /// <summary>The value of <paramref name="formula"/> written at <paramref name="at"/>, which is what its relative
    /// ranges are intersected with. An answer that is nothing is 0, as a formula that points at an empty cell shows it.</summary>
    public SheetValue Evaluate(FormulaNode formula, CellRef at)
    {
        _at = at;
        _values = new FormulaCoercion(_document.Reader);
        var value = Eval(formula).Scalar(_document, at);
        return value.Kind == SheetValueKind.Empty ? SheetValue.FromNumber(0) : value;
    }

    private static FormulaOperand Error(SheetError error) => FormulaOperand.FromError(error);

    private FormulaOperand Eval(FormulaNode node)
    {
        switch (node)
        {
            case FormulaNumber number:
                return FormulaOperand.FromValue(SheetValue.FromNumber(number.Value));
            case FormulaText text:
                return FormulaOperand.FromValue(SheetValue.FromText(text.Value));
            case FormulaBoolean boolean:
                return FormulaOperand.FromValue(SheetValue.FromBoolean(boolean.Value));
            case FormulaError error:
                return Error(error.Error);
            case FormulaCell cell:
                return FormulaOperand.FromArea(new SheetRange(new CellRef(cell.Row, cell.Col)));
            case FormulaRange range:
                return FormulaOperand.FromArea(range.Area);
            case FormulaGroup group:
                return Eval(group.Inner);
            case FormulaMissing:
                return FormulaOperand.FromValue(SheetValue.Empty);
            case FormulaUnary unary:
                return FormulaOperand.FromValue(Sign(unary));
            case FormulaPercent percent:
                return FormulaOperand.FromValue(Percent(percent));
            case FormulaBinary binary:
                return Chain(binary);
            case FormulaCall call:
                return Call(call);
            default:
                return Error(SheetError.Name);
        }
    }

    private SheetValue Scalar(FormulaNode node) => Eval(node).Scalar(_document, _at);

    private SheetValue Sign(FormulaUnary unary)
    {
        var value = Scalar(unary.Operand);
        if (unary.Sign == FormulaOperator.Add) return value;
        if (value.Kind == SheetValueKind.Error) return value;
        var error = _values.ToNumber(value, out var number);
        if (error != SheetError.None) return SheetValue.FromError(error);
        return Finite(-number);
    }

    private SheetValue Percent(FormulaPercent percent)
    {
        var value = Scalar(percent.Operand);
        if (value.Kind == SheetValueKind.Error) return value;
        var error = _values.ToNumber(value, out var number);
        if (error != SheetError.None) return SheetValue.FromError(error);
        return Finite(number / 100);
    }

    /// <summary>A chain of binary operators, its leftmost operand evaluated first and each link applied in turn.</summary>
    private FormulaOperand Chain(FormulaBinary binary)
    {
        var spine = new List<FormulaBinary>();
        FormulaNode current = binary;
        while (current is FormulaBinary link)
        {
            spine.Add(link);
            current = link.Left;
        }
        var result = Eval(current);
        for (var i = spine.Count - 1; i >= 0; i--)
        {
            var link = spine[i];
            var right = Eval(link.Right);
            result = link.Operator == FormulaOperator.Intersect
                ? Intersect(result, right)
                : FormulaOperand.FromValue(Apply(link.Operator, result.Scalar(_document, _at), right.Scalar(_document, _at)));
        }
        return result;
    }

    /// <summary>The cells two references share: <c>#NULL!</c> when there are none, <c>#VALUE!</c> when an operand is
    /// not a reference.</summary>
    private static FormulaOperand Intersect(FormulaOperand left, FormulaOperand right)
    {
        if (!left.IsArea || !right.IsArea) return Error(SheetError.Value);
        var a = left.Area;
        var b = right.Area;
        var top = Math.Max(a.TopRow, b.TopRow);
        var bottom = Math.Min(a.BottomRow, b.BottomRow);
        var leftCol = Math.Max(a.LeftCol, b.LeftCol);
        var rightCol = Math.Min(a.RightCol, b.RightCol);
        if (top > bottom || leftCol > rightCol) return Error(SheetError.Null);
        return FormulaOperand.FromArea(new SheetRange(new CellRef(top, leftCol), new CellRef(bottom, rightCol)));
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
                return SheetValue.FromText(a + b);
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
                return Finite(x * y);
            case FormulaOperator.Divide:
                return y == 0 ? SheetValue.FromError(SheetError.DivideByZero) : Finite(x / y);
            case FormulaOperator.Power:
                // POWER owns the rule, so the operator and the function cannot differ.
                var power = PowerFunction.Of(x, y);
                return power.Kind == SheetValueKind.Number ? Finite(power.Number) : power;
            default:
                return SheetValue.FromError(SheetError.Value);
        }
    }

    /// <summary>The result of arithmetic, or <c>#NUM!</c> when it is no finite number; a negative zero is zero.</summary>
    private static SheetValue Finite(double number)
    {
        if (double.IsNaN(number) || double.IsInfinity(number)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(number == 0 ? 0 : number);
    }

    private static SheetValue Dated(double number, bool isDate)
    {
        var value = Finite(number);
        if (!isDate || value.Kind == SheetValueKind.Error) return value;
        return SheetValue.FromSerial(value.Number);
    }

    private FormulaOperand Call(FormulaCall call)
    {
        var function = _catalog.Find(call.Name);
        if (function is null) return Error(SheetError.Name);
        var operands = new List<FormulaOperand>();
        foreach (var argument in call.Arguments) operands.Add(Eval(argument));
        if (!Accepts(function, operands.Count)) return Error(SheetError.Value);
        var arguments = new FormulaArguments(_values, _document, _at, operands);
        SheetValue result;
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
        // A number a function answers is held to what an operator's is: no finite number is #NUM!, and zero has no sign.
        return FormulaOperand.FromValue(result.Kind == SheetValueKind.Number ? Finite(result.Number) : result);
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
