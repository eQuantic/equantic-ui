using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A function a formula may call (#989): its name, its parameters and what computes it from its arguments. A record of
/// a delegate, so an app's own function is one expression in C# that crosses to the browser as it is, the built-ins being
/// a table of the same records. <see cref="Evaluate"/> reads its arguments through <see cref="FormulaArguments"/>, which
/// answers the first error an argument holds as the function's result. It answers a value, which converts, or a reference
/// (<see cref="FormulaOperand.FromReference"/>). A number it answers that is no finite number is
/// <c>#NUM!</c>, as it is for an operator. A function that is <see cref="Volatile"/> (<c>NOW</c>, <c>RAND</c>) answers
/// something else each time it is asked, so every cell that calls it is calculated in every step.
/// </summary>
/// <param name="Name">The name a formula calls it by, in any case; the catalogue holds it upper-cased.</param>
/// <param name="Parameters">What the call must hold: every parameter that is not optional, and no more than are named
/// unless one repeats.</param>
/// <param name="Evaluate">The value or the reference a call answers, from its arguments.</param>
/// <param name="Category">The family the function is listed in.</param>
/// <param name="Volatile">Whether its value can change with nothing it reads having changed, as <c>NOW</c> and
/// <c>RAND</c> do: a volatile function's cell is calculated in every step. A function that answers cells none of its
/// arguments reads says it is one, or its cell holds <c>#REF!</c>: an argument read as a <see cref="FormulaReading.Reference"/>
/// names cells and reads none of them.</param>
public sealed record FormulaFunction(string Name, IReadOnlyList<FormulaParameter> Parameters,
    Func<FormulaArguments, FormulaOperand> Evaluate, FormulaCategory Category = FormulaCategory.Custom, bool Volatile = false)
{
    /// <summary>The function's name in the language of the interface, for a built-in; an app's function keeps its own.</summary>
    internal Func<string>? LocalName { get; init; }

    /// <summary>Whether its value depends on where the formula stands, as <c>ROW()</c>'s does: a step that moves the cell
    /// computes it again.</summary>
    internal bool Placed { get; init; }

    /// <summary>The argument that is read in the shape of the first one, from its own first cell, as <c>SUMIF</c>'s sum
    /// range is: cells the formula does not name, which the graph follows all the same.</summary>
    internal int? ShapedLikeFirst { get; init; }

    /// <summary>Whether an argument read as a <see cref="FormulaReading.Reference"/> may be the values an operator or a
    /// function makes of a range, place by place, as the ones whose rows <c>ROWS</c> counts are.</summary>
    internal bool MeasuresArrays { get; init; }

    /// <summary>Where the parameters that repeat together at the end begin: the last one when only it repeats.</summary>
    internal int RepeatingFrom
    {
        get
        {
            var first = Parameters.Count - 1;
            while (first > 0 && Parameters[first - 1].Repeating) first--;
            return first;
        }
    }

    /// <summary>How the argument at <paramref name="index"/> is read: its parameter's way, and past the parameters that of
    /// the ones repeating at the end, in turn.</summary>
    internal FormulaReading ReadingOf(int index)
    {
        var count = Parameters.Count;
        if (count == 0) return FormulaReading.Value;
        if (index < count) return Parameters[index].Reading;
        var first = RepeatingFrom;
        return Parameters[first + (index - first) % (count - first)].Reading;
    }
}
