namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One axis of an array (#2212): how long it is, and how many of its lines are held. The last line held stands for every
/// line from there to the end, which are all alike, so an array over a whole column costs what the column holds and not its
/// million rows.
/// </summary>
internal readonly record struct FormulaAxis(int Length, int Stored)
{
    /// <summary>Whether there is a line at <paramref name="index"/>: a single line repeats along any length.</summary>
    public bool Has(int index) => Length == 1 || index < Length;

    /// <summary>The line held for the one at <paramref name="index"/>.</summary>
    public int At(int index) => Math.Min(index, Stored - 1);

    /// <summary>How many lines the one held at <paramref name="held"/> stands for.</summary>
    public int Times(int held) => held < Stored - 1 ? 1 : Length - Stored + 1;

    /// <summary>
    /// The axis of two arrays read place by place: a single line repeats along the other, and otherwise it is as long as the
    /// longer, a place past the shorter holding <c>#N/A</c>. It holds the lines up to the one from which both stay alike.
    /// </summary>
    public static FormulaAxis Combine(FormulaAxis a, FormulaAxis b)
    {
        var length = a.Length == 1 ? b.Length : b.Length == 1 ? a.Length : Math.Max(a.Length, b.Length);
        var from = Math.Max(a.AlikeFrom(length), b.AlikeFrom(length));
        return new FormulaAxis(length, Math.Min(length, from + 1));
    }

    /// <summary>The first line from which this axis answers the same, read along <paramref name="length"/> lines.</summary>
    private int AlikeFrom(int length) => Length == 1 ? 0 : Length < length ? Length : Stored - 1;
}
