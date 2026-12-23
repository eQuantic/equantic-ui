namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The values an operator or a function makes for the places of an array, with the characters of their texts counted
/// as they are made: past <see cref="FormulaArray.CharacterLimit"/> no more is written, and the answer is <c>#NUM!</c>.</summary>
internal sealed class FormulaArrayValues
{
    private double _characters;

    /// <summary>The values, in the order of their places.</summary>
    public List<SheetValue> Values { get; } = new();

    /// <summary>Holds <paramref name="value"/> for the next place; false when its text is more than the array may hold.</summary>
    public bool Add(SheetValue value)
    {
        if (value.Kind == SheetValueKind.Text)
        {
            _characters += value.Text.Length;
            if (_characters > FormulaArray.CharacterLimit) return false;
        }
        Values.Add(value);
        return true;
    }
}
