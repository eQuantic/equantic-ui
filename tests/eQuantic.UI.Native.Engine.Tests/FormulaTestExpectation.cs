using eQuantic.UI.Sheet;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The value an expectation written in an attribute stands for: a number, a boolean, an error's code or a text.</summary>
internal static class FormulaTestExpectation
{
    public static SheetValue Is(object expected) => expected switch
    {
        double number => SheetValue.FromNumber(number),
        int number => SheetValue.FromNumber(number),
        bool truth => SheetValue.FromBoolean(truth),
        string code when SheetValue.ErrorOf(code) != SheetError.None => SheetValue.FromError(SheetValue.ErrorOf(code)),
        string text => SheetValue.FromText(text),
        _ => throw new ArgumentException("An expectation is a number, a boolean, an error or a text."),
    };
}
