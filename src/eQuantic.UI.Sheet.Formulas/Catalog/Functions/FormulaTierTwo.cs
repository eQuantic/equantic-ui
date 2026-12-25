namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The conditional functions, the statistics and <c>SUMPRODUCT</c> of the second tier (#989), each added here as
/// it is written. Like <see cref="FormulaTierOne"/> it builds the list and nothing else.</summary>
internal static class FormulaTierTwo
{
    public static List<FormulaFunction> Functions() =>
    [
        SumIfFunction.Create(),
        SumIfsFunction.Create(),
        CountIfFunction.Create(),
        CountIfsFunction.Create(),
        AverageIfFunction.Create(),
        AverageIfsFunction.Create(),
        MaxIfsFunction.Create(),
        MinIfsFunction.Create(),
        MedianFunction.Create(),
        ModeSnglFunction.Create(),
        StdevSFunction.Create(),
        StdevPFunction.Create(),
        VarSFunction.Create(),
        VarPFunction.Create(),
        LargeFunction.Create(),
        SmallFunction.Create(),
        RankEqFunction.Create(),
        SumProductFunction.Create(),
    ];
}
