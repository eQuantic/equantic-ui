namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The functions of the catalogue's first tier (#989), the ones whose answer Excel decides without a locale or a clock:
/// math, statistics, logic, text and information, in the order the spec lists them. It builds the list and nothing else,
/// and knows nothing of the catalogue that holds it, so a module of the browser bundle never loops back to it.
/// </summary>
internal static class FormulaTierOne
{
    public static List<FormulaFunction> Functions() =>
    [
            SumFunction.Create(),
            ProductFunction.Create(),
            AbsFunction.Create(),
            RoundFunction.Create(),
            RoundUpFunction.Create(),
            RoundDownFunction.Create(),
            IntFunction.Create(),
            TruncFunction.Create(),
            ModFunction.Create(),
            PowerFunction.Create(),
            SqrtFunction.Create(),
            SignFunction.Create(),
            PiFunction.Create(),
            AverageFunction.Create(),
            CountFunction.Create(),
            CountAFunction.Create(),
            CountBlankFunction.Create(),
            MinFunction.Create(),
            MaxFunction.Create(),
            IfFunction.Create(),
            AndFunction.Create(),
            OrFunction.Create(),
            NotFunction.Create(),
            IfErrorFunction.Create(),
            IfNaFunction.Create(),
            TrueFunction.Create(),
            FalseFunction.Create(),
            LenFunction.Create(),
            LeftFunction.Create(),
            RightFunction.Create(),
            MidFunction.Create(),
            UpperFunction.Create(),
            LowerFunction.Create(),
            TrimFunction.Create(),
            ConcatFunction.Create(),
            ConcatenateFunction.Create(),
            IsBlankFunction.Create(),
            IsNumberFunction.Create(),
            IsTextFunction.Create(),
            IsErrorFunction.Create(),
            IsNaFunction.Create(),
            NaFunction.Create(),
    ];
}
