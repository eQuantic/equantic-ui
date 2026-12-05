using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A culture's date and time separators read in the browser answer what .NET answers (#1969): <c>DateSeparator</c> and
/// <c>TimeSeparator</c> of a <c>DateTimeFormatInfo</c>, by both doors (<c>DateTimeFormatInfo.CurrentInfo</c> and
/// <c>CultureInfo.CurrentCulture.DateTimeFormat</c>), held in a variable and handed to a method, and the invariant
/// culture's on any page. The cultures write <c>/</c> and <c>:</c> (en-US, pt-BR), <c>.</c> and <c>:</c> (de-DE),
/// and <c>.</c> for both (fi-FI). The mask engine reads them where a mask writes <c>/</c> and <c>:</c>, as .NET's
/// <c>MaskedTextProvider</c> does, and each read failed the build (EQ2004).
/// </summary>
public class CultureSeparatorsConformanceTests
{
    public static readonly string?[] Cultures = [null, "en-US", "de-DE", "fi-FI", "pt-BR"];

    private static readonly string[] Cases =
    [
        // The page's culture, read inline through CultureInfo.
        """
        return System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.DateSeparator + "|"
            + System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.TimeSeparator;
        """,
        // Through CurrentInfo, held in a variable.
        """
        var f = System.Globalization.DateTimeFormatInfo.CurrentInfo;
        return f.TimeSeparator + "|" + f.DateSeparator + "|" + f.DateSeparator.Length;
        """,
        // The invariant culture's, on any page, by both doors.
        """
        return System.Globalization.DateTimeFormatInfo.InvariantInfo.DateSeparator + "|"
            + System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.TimeSeparator;
        """,
        // Handed to a method that takes one, and a decision made on it.
        """
        string Clock(System.Globalization.DateTimeFormatInfo format) => format.TimeSeparator == "." ? "point" : format.TimeSeparator;
        return Clock(System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat) + "|" + Clock(System.Globalization.DateTimeFormatInfo.InvariantInfo);
        """,
    ];

    public static IEnumerable<object?[]> CasesInEveryCulture() =>
        Cases.SelectMany(statements => Cultures.Select(culture => new object?[] { statements, culture }));

    [SkippableTheory]
    [MemberData(nameof(CasesInEveryCulture))]
    public void ACulturesSeparators_ReadAsDotNets(string statements, string? culture)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, culture: culture);
    }

    /// <summary>A separator is the culture's, and the page writes none: the format every formatter reads is not
    /// changed from a page.</summary>
    [Fact]
    public void ASeparatorWritten_IsRefusedByTheBuild() =>
        ConformanceRunner.AssertStatementsRefusedByTheBuild(
            "System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.DateSeparator = \"-\"; return 0;", "EQ2004");
}
