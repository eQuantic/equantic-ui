namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The logic, the text and the numbers of the second tier (#989). Like <see cref="FormulaTierOne"/> it builds the
/// list and nothing else.</summary>
internal static class FormulaTierTwoText
{
    public static List<FormulaFunction> Functions() =>
    [
        IfsFunction.Create(),
        SwitchFunction.Create(),
        XorFunction.Create(),
        FindFunction.Create(),
        SearchFunction.Create(),
        SubstituteFunction.Create(),
        ReplaceFunction.Create(),
        ReptFunction.Create(),
        ExactFunction.Create(),
        ValueFunction.Create(),
        TextJoinFunction.Create(),
        ProperFunction.Create(),
        CeilingMathFunction.Create(),
        FloorMathFunction.Create(),
        ExpFunction.Create(),
        LnFunction.Create(),
        LogFunction.Create(),
        Log10Function.Create(),
        RandFunction.Create(),
        RandBetweenFunction.Create(),
    ];
}
