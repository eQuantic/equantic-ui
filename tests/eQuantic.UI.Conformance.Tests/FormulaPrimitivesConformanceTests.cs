using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a formula engine leans on, measured before the engine was written so that nothing in it works around a
/// gap (#2208, 7b of #989): a double written with fifteen significant digits (Excel's precision, and what its
/// <c>ROUND</c> and its General format read), rounding away from zero, and a comparison of two texts that ignores
/// case cross to the browser and answer what .NET answers, in the invariant culture and in the cultures the
/// formula engine is pinned in. The fourth, the culture's list separator (what <c>=SUM(1,5;2)</c> is typed with in
/// pt-BR), does NOT cross yet: the build refuses it (<see cref="TheListSeparator_IsRefusedByTheBuildUntilTheCultureDataCarriesIt"/>).
/// </summary>
public class FormulaPrimitivesConformanceTests
{
    public static readonly string?[] Cultures = [null, "en-US", "pt-BR", "de-DE", "fr-FR"];

    private static readonly string[] Cases =
    [
        // A double with fifteen significant digits, in the invariant culture, whatever the page's.
        """
        double[] values = { 0.1 + 0.2, 1.0 / 3.0, 2.675, 1.005, 0.1, 100, 1234.5678, 123456789012345.6, 0.000123, 5, -2.5, 1e14 };
        var text = "";
        foreach (var value in values) text += value.ToString("G15", System.Globalization.CultureInfo.InvariantCulture) + ";";
        return text;
        """,
        // Where G15 turns to an exponent, and where it stays whole.
        """
        double[] values = { 1e15, 1e21, 1e-7, 123456789012345678.0, 1.5e300, 5e-324, 0.0001, 0.00001, 999999999999999.0, 99999999999999.9 };
        var text = "";
        foreach (var value in values) text += value.ToString("G15", System.Globalization.CultureInfo.InvariantCulture) + ";";
        return text;
        """,
        // Halves that fifteen digits settle, and zero.
        """
        double[] values = { 100000000000000.5, 0.0, -0.0, 0.5, 1e15 + 1, 4.35, 0.45, 8.345 };
        var text = "";
        foreach (var value in values) text += value.ToString("G15", System.Globalization.CultureInfo.InvariantCulture) + ";";
        return text;
        """,
        // The number read back from its text, as ROUND reads it.
        """
        var text = (2.675).ToString("G15", System.Globalization.CultureInfo.InvariantCulture);
        return double.Parse(text, System.Globalization.CultureInfo.InvariantCulture) == 2.675 ? "same" : "differs";
        """,
        // The fifteen digits, rounded away from zero as decimal digits: Excel's ROUND.
        """
        double[] values = { 2.675, 1.005, 2.5, -2.5, 0.285, 1234.5678, -1.005 };
        int[] digits = { 2, 2, 0, 0, 2, 1, 2 };
        var text = "";
        for (var i = 0; i < values.Length; i++)
        {
            var read = decimal.Parse(values[i].ToString("G15", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);
            text += Math.Round(read, digits[i], MidpointRounding.AwayFromZero).ToString(System.Globalization.CultureInfo.InvariantCulture) + ";";
        }
        return text;
        """,

        // Rounding away from zero, a double, whole and to digits.
        """
        double[] values = { 2.5, -2.5, 0.5, 1.5, -1.5, 2.4, -2.6, 0.0 };
        var text = "";
        foreach (var value in values) text += Math.Round(value, MidpointRounding.AwayFromZero) + ";";
        return text;
        """,
        """
        double[] values = { 2.675, 1.005, 2.345, -2.345, 1234.5678, 0.125 };
        int[] digits = { 2, 2, 2, 2, 3, 2 };
        var text = "";
        for (var i = 0; i < values.Length; i++) text += Math.Round(values[i], digits[i], MidpointRounding.AwayFromZero).ToString("G15", System.Globalization.CultureInfo.InvariantCulture) + ";";
        return text;
        """,
        // Rounding away from zero, a decimal.
        """
        decimal[] values = { 2.675m, 1.005m, -2.675m, 0.125m, 1234.5678m };
        var text = "";
        foreach (var value in values) text += Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString(System.Globalization.CultureInfo.InvariantCulture) + ";";
        return text;
        """,

        // Two texts compared without case: the sign, and equality.
        """
        string[][] pairs = { new[] { "A", "a" }, new[] { "a", "B" }, new[] { "abc", "ABD" }, new[] { "", "a" }, new[] { "a", "" }, new[] { "Zeta", "alpha" }, new[] { "same", "SAME" }, new[] { "a1", "A10" } };
        var text = "";
        foreach (var pair in pairs) text += Math.Sign(string.Compare(pair[0], pair[1], StringComparison.OrdinalIgnoreCase)) + ";";
        return text;
        """,
        // Accented and cased beyond ASCII: what OrdinalIgnoreCase folds is what the browser folds.
        """
        string[][] pairs = { new[] { "é", "É" }, new[] { "é", "e" }, new[] { "straße", "STRASSE" }, new[] { "ǆ", "ǅ" }, new[] { "ı", "I" }, new[] { "i", "İ" }, new[] { "ж", "Ж" }, new[] { "ω", "Ω" } };
        var text = "";
        foreach (var pair in pairs) text += Math.Sign(string.Compare(pair[0], pair[1], StringComparison.OrdinalIgnoreCase)) + ";";
        return text;
        """,
        // The same comparison as a sort key: a list ordered by it.
        """
        var words = new List<string> { "banana", "Apple", "cherry", "apple", "Banana", "AVOCADO" };
        words.Sort((a, b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase));
        return string.Join(",", words.Select(word => word.ToLowerInvariant()));
        """,
    ];

    public static IEnumerable<object?[]> CasesInEveryCulture() =>
        Cases.SelectMany(statements => Cultures.Select(culture => new object?[] { statements, culture }));

    [SkippableTheory]
    [MemberData(nameof(CasesInEveryCulture))]
    public void AFormulaEnginesPrimitives_AnswerAsDotNet(string statements, string? culture)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, culture: culture);
    }

    /// <summary>
    /// <c>CultureInfo.CurrentCulture.TextInfo.ListSeparator</c> has no translation (EQ2004): the member is not one the
    /// browser reads by its own name (<c>PlatformMemberRead</c>), and the culture data a page boots with
    /// (<c>CultureFormatBridge</c>, <c>utils/culture.ts</c>) carries no <c>TextInfo</c>. The formula engine needs it
    /// to show and read the culture's argument separator, so the gap is the transpiler's to close, never the
    /// engine's to work around (a separator guessed from the decimal one is wrong for a culture that differs). When
    /// the translation lands this test fails: move these statements into <see cref="Cases"/>, which then prove
    /// the browser answers as .NET does in every culture.
    /// </summary>
    [Theory]
    [InlineData("return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ListSeparator;")]
    [InlineData("return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ListSeparator;")]
    public void TheListSeparator_IsRefusedByTheBuildUntilTheCultureDataCarriesIt(string statements) =>
        ConformanceRunner.AssertStatementsRefusedByTheBuild(statements, "EQ2004");
}
