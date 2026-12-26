using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A helper that takes any value asks the value what it is (#3044): the formatter, an <c>ICollection&lt;T&gt;.Add</c>, the
/// argument guards and a <c>Convert</c> of an <c>object</c> tested it against each class by name, so a page that wrote an
/// <c>int</c> downloaded the dates and the decimal to rule them out. A value held as <c>object</c> is the case where only
/// the value can say, so every kind of one goes through each helper here, and .NET says which answer wins.
/// </summary>
public class AValueAnswersForItselfConformanceTests
{
    private const string Prelude = """
        public enum Tone { Warm, Cool }
        [Flags] public enum Perm { None = 0, Read = 1, Write = 2 }
        public record Money(decimal Amount, DateOnly On);
        """;

    /// <summary>A value of every kind the helpers told apart by its class, and the ones JavaScript has of its own.</summary>
    private const string Values =
        "object[] values = { 1234, 1234.5, 0.1f, 9007199254740993L, 1234.50m, -0.5m, true, 'c', \"text\", "
        + "Tone.Cool, Perm.Read | Perm.Write, new DateTime(2026, 9, 24, 13, 5, 9), new DateOnly(2026, 9, 24), new TimeOnly(13, 5, 9), "
        + "new DateTimeOffset(2026, 9, 24, 13, 5, 9, TimeSpan.FromHours(-3)), new TimeSpan(1, 2, 3, 4, 500), "
        + "new KeyValuePair<string, decimal>(\"k\", 1.50m), new Money(1.50m, new DateOnly(2026, 9, 24)), null }; ";

    public static TheoryData<string, string?> TextCases()
    {
        string[] cases =
        [
            // No format, in the shapes C# writes a value with no format.
            Values + "var text = \"\"; foreach (var value in values) text += $\"{value}|\" + value + \"|\" + string.Format(\"{0}\", value) + \"\\n\"; return text;",
            // An aligned hole, and one that holds nothing.
            Values + "var text = \"\"; foreach (var value in values) text += $\"[{value,24}][{value,-24}]\\n\"; return text;",
            // A format every kind of the row takes, asked of a value typed as an object.
            "object[] numbers = { 1234, 1234.5, 0.1f, 9007199254740993L, 1234.50m, -0.5m }; var text = \"\"; "
                + "foreach (var number in numbers) text += $\"{number:N2}|{number:0.0#}|{number:E3}|{number,12:F1}|\" + string.Format(\"{0:P1}\", number) + \"\\n\"; return text;",
            "object[] days = { new DateTime(2026, 9, 24, 13, 5, 9), new DateOnly(2026, 9, 24), new DateTimeOffset(2026, 9, 24, 13, 5, 9, TimeSpan.FromHours(-3)) }; "
                + "var text = \"\"; foreach (var day in days) text += $\"{day:d}|{day:yyyy/MM/dd ddd}|{day:o}|{day,20:M}\" + \"\\n\"; return text;",
            "object[] times = { new DateTime(2026, 9, 24, 13, 5, 9), new TimeOnly(13, 5, 9), new DateTimeOffset(2026, 9, 24, 13, 5, 9, TimeSpan.FromHours(-3)) }; "
                + "var text = \"\"; foreach (var time in times) text += $\"{time:t}|{time:HH:mm:ss.fff}|{time:T}\" + \"\\n\"; return text;",
            "object span = new TimeSpan(1, 2, 3, 4, 500); return $\"{span:g}|{span:G}|{span:c}|{span:hh\\\\:mm}\";",
            "object tone = Tone.Cool, perm = Perm.Read | Perm.Write; return $\"{tone:D}|{tone:G}|{tone:X}|{perm:D}|{perm:F}|{tone,6:G}\";",
            // A value that takes no format writes its text whatever the format.
            "object flag = true, word = \"text\", pair = new KeyValuePair<int, int>(1, 2); return $\"{flag:N2}|{word:N2}|{pair:N2}|{word,6:d}\";",
            // The invariant culture, asked for one conversion, reaches the value's own answer.
            "object amount = -1234.50m, day = new DateOnly(2026, 9, 24), span = new TimeSpan(0, 1, 2, 3, 500), real = -0.1f; "
                + "return string.Format(System.Globalization.CultureInfo.InvariantCulture, \"{0}|{0:N1}|{1}|{1:D}|{2:g}|{3}\", amount, day, span, real) + \"|\" + $\"{amount}|{day}|{span:g}|{real}\";",
        ];
        var data = new TheoryData<string, string?>();
        foreach (var statements in cases)
            foreach (var culture in new[] { null, "pt-BR", "sv-SE" }) data.Add(statements, culture);
        return data;
    }

    [SkippableTheory]
    [MemberData(nameof(TextCases))]
    public void AValueHeldAsObject_WritesItsOwnText(string statements, string? culture)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Prelude, culture);
    }

    /// <summary>What <c>ICollection&lt;T&gt;.Add</c> does is the collection's to say, whichever stands behind the interface.</summary>
    [SkippableTheory]
    [InlineData("ICollection<int> to = new LinkedList<int>(new[] { 1 }); to.Add(2); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<int> to = new List<int> { 1 }; to.Add(2); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<int> to = new HashSet<int> { 1 }; to.Add(1); to.Add(2); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<int> to = new SortedSet<int> { 5 }; to.Add(1); to.Add(5); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<KeyValuePair<string, int>> to = new Dictionary<string, int> { [\"b\"] = 1 }; to.Add(new KeyValuePair<string, int>(\"a\", 2)); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<KeyValuePair<string, int>> to = new SortedDictionary<string, int> { [\"b\"] = 1 }; to.Add(new KeyValuePair<string, int>(\"a\", 2)); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<KeyValuePair<string, int>> to = new SortedList<string, int> { [\"b\"] = 1 }; to.Add(new KeyValuePair<string, int>(\"a\", 2)); return string.Join(\",\", to) + \"|\" + to.Count;")]
    [InlineData("ICollection<KeyValuePair<string, int>> to = new Dictionary<string, int> { [\"b\"] = 1 }; try { to.Add(new KeyValuePair<string, int>(\"b\", 2)); return \"added\"; } catch (ArgumentException e) { return e.Message; }")]
    [InlineData("ICollection<KeyValuePair<string, int>> to = new SortedList<string, int> { [\"b\"] = 1 }; try { to.Add(new KeyValuePair<string, int>(\"b\", 2)); return \"added\"; } catch (ArgumentException e) { return e.Message; }")]
    public void ACollectionBehindItsInterface_AddsAsItDoes(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    /// <summary>The sign a range guard refuses, of every kind of number that has one. The message's lines end as the host's do in
    /// .NET, <c>\r\n</c> on Windows, and with <c>\n</c> in a browser, so they are compared by what they say.</summary>
    [SkippableTheory]
    [InlineData("-0.10m")]
    [InlineData("0.00m")]
    [InlineData("0.10m")]
    [InlineData("-1L")]
    [InlineData("0L")]
    [InlineData("-1")]
    [InlineData("0")]
    [InlineData("-0.0")]
    [InlineData("double.NaN")]
    [InlineData("-0.5f")]
    public void AGuard_ReadsTheSignOfEveryNumber(string value)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            $"var n = {value}; string Run(Action act) {{ try {{ act(); return \"passed\"; }} catch (ArgumentOutOfRangeException e) {{ return e.ParamName + \"|\" + e.ActualValue + \"|\" + e.Message.Replace(\"\\r\\n\", \"\\n\"); }} }} "
            + "return Run(() => ArgumentOutOfRangeException.ThrowIfNegative(n)) + \"\\n\" + Run(() => ArgumentOutOfRangeException.ThrowIfZero(n)) + \"\\n\" + Run(() => ArgumentOutOfRangeException.ThrowIfNegativeOrZero(n));");
    }

    /// <summary>A <c>Convert</c> and an unboxing of an object read what it holds, and name its type where they refuse it.</summary>
    [SkippableTheory]
    [InlineData("Convert.ToInt32(o)")]
    [InlineData("Convert.ToInt64(o)")]
    [InlineData("Convert.ToDouble(o)")]
    [InlineData("Convert.ToBoolean(o)")]
    [InlineData("Convert.ToChar(o)")]
    [InlineData("Convert.ToDateTime(o)")]
    [InlineData("(decimal)o")]
    [InlineData("(int)o")]
    public void AConversionOfAnObject_AsksTheValueItsType(string conversion)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            "object[] values = { 2.50m, 65m, new DateTime(2026, 9, 24), new DateOnly(2026, 9, 24), new TimeOnly(1, 2), new TimeSpan(1, 2, 3), "
            + "new DateTimeOffset(2026, 9, 24, 0, 0, 0, TimeSpan.Zero) }; var text = \"\"; "
            + $"foreach (var o in values) {{ try {{ text += {conversion} + \"\\n\"; }} catch (InvalidCastException e) {{ text += e.Message + \"\\n\"; }} }} return text;");
    }
}
