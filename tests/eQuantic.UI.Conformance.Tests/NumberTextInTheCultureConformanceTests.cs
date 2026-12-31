using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A number's text with no specifier is the culture's, wherever C# writes it: a concatenation, a plain
/// or an aligned interpolation hole, <c>ToString()</c>, <c>Convert.ToString</c>,
/// <c>string.Format("{0}")</c>, <c>string.Concat</c>, a <c>StringBuilder</c> and a record's text (#454). The server renders a component in the request's culture, and the
/// browser wrote the invariant text for every shape but <c>string.Format</c>, so the SSR markup and the
/// hydrated page printed the same value two ways: <c>1,5</c> and <c>1.5</c> in pt-BR, a minus sign the
/// culture spells (sv-SE's U+2212, <c>ar</c>'s with a left-to-right mark) and a hyphen. Measured on
/// .NET 10: every one of these shapes writes the culture's text, a negative integer's included, and
/// <c>ToString(CultureInfo.InvariantCulture)</c> is how a value written for a machine says so.
/// </summary>
public class NumberTextInTheCultureConformanceTests
{
    /// <summary>The cultures every case runs in: the invariant one, a comma-decimal one, one whose
    /// group separator is the other's point, one whose minus sign is not a hyphen, and one whose signs
    /// carry a direction mark.</summary>
    public static readonly string?[] Cultures = [null, "pt-BR", "de-DE", "sv-SE", "ar"];

    private static readonly string[] Cases =
    [
        // A double, in every shape C# writes one with no specifier.
        "double d = 1234.5, n = -1.5, z = -0.0, big = 1e21, small = -1e-5; "
            + "return $\"{d}|{n}|{z}|{big}|{small}\" + \"|\" + d + \"|\" + n + \"|\" + n.ToString() + \"|\" + string.Format(\"{0}\", n);",
        // What is not a finite number writes the culture's words.
        "return $\"{double.NaN}|{double.PositiveInfinity}|{double.NegativeInfinity}|\" + float.NegativeInfinity;",
        // A float, in its own digits.
        "float f = 0.1f, g = -2.5f; return \"f=\" + f + \"|\" + g + \"|\" + $\"[{f,8}][{g,-8}]\" + f.ToString() + \"|\" + (f + g);",
        // A decimal keeps its scale.
        "decimal m = 1234.50m, k = -0.5m; return $\"{m}|{k}|\" + m + \"|\" + k.ToString() + \"|\" + string.Concat(\"v=\", k);",
        // A negative integer of every signed width, and a long past a double's digits.
        "int i = -5; long l = -9007199254740993L; short s = -3; sbyte b = -1; "
            + "return $\"{i}|{l}|{s}|{b}|\" + i + \"|\" + l + \"|\" + i.ToString() + \"|\" + l.ToString() + \"|\" + (i * 2);",
        // An integer is never a negative zero, which JavaScript makes of one: `-1 / 2` truncates to
        // -0 there and to 0 in C#, and so do a negated zero and a zero times a negative number.
        "int zero = 0, neg = -1; int half = neg / 2, minus = -zero, times = zero * -1; "
            + "return $\"{half}|{minus}|{times}|[{half,3}]|\" + half + \"|\" + half.ToString() + \"|\" "
            + "+ string.Format(\"{0}\", half) + \"|\" + string.Format(\"{0}|{1:D2}\", half, minus) + \"|\" "
            + "+ string.Join(\",\", new[] { half, minus, times }) + \"|\" "
            + "+ half.ToString(System.Globalization.CultureInfo.InvariantCulture);",
        // A builder appends and inserts a value's text, and Convert.ToString is ToString in the culture
        // the call names: they wrote JavaScript's own text of it.
        "var sb = new System.Text.StringBuilder(); double d = -1234.5; int i = -5; float f = 0.1f; string? none = null; "
            + "sb.Append(d).Append('|').Append(i).Append('|').Append(f).Append('|').Append(none).Append(true).Insert(0, i); "
            + "return sb.ToString() + \"|\" + Convert.ToString(d) + \"|\" + Convert.ToString(i) + \"|\" "
            + "+ Convert.ToString(f) + \"|\" + Convert.ToString(d, System.Globalization.CultureInfo.InvariantCulture);",
        // A conditional or a switch whose arms share no type is the object it is handed as.
        "var yes = true; var one = 1; var sb = new System.Text.StringBuilder().Append(yes ? true : \"n/a\").Append(yes ? -1.5 : \"n/a\"); "
            + "return sb.ToString() + \"|\" + Convert.ToString(yes ? -1.5 : \"n/a\") + \"|\" "
            + "+ Convert.ToString(yes ? -1.5 : \"n/a\", System.Globalization.CultureInfo.InvariantCulture) + \"|\" "
            + "+ Convert.ToString(one switch { 1 => -1.5, _ => \"n/a\" }, System.Globalization.CultureInfo.InvariantCulture) + \"|\" "
            + "+ (yes ? -1.5 : \"n/a\") + \"|\" + $\"{(yes ? -1.5 : \"n/a\")}|{(yes ? null : \"n/a\")}\";",
        // The value a builder's call binds BY NAME is the same value, and an Insert written out of its
        // parameters' order evaluates its arguments in the order they are written. An interpolated
        // string handed to Append builds StringBuilder's own handler, whose holes are the same holes.
        // AppendLine writes the host's line break, which is "\r\n" on Windows and "\n" in the browser
        // (the writer asks for it), so the case reads "\r\n" as "\n" on both sides.
        "var sb = new System.Text.StringBuilder(); var log = \"\"; double d = -1234.5; bool on = true; object? none = null; "
            + "double V() { log += \"v\"; return -1.5; } int I() { log += \"i\"; return 0; } "
            + "sb.Append(value: d).Append(value: none).Append('|').Insert(value: V(), index: I()).Insert(index: 0, value: 2.5); "
            + "sb.Append($\"|{d}|{on}|{none}|\").AppendLine($\"{-5}\"); "
            + "return sb.ToString().Replace(\"\\r\\n\", \"\\n\") + \"|\" + log;",
        // An unsigned integer reads the same in every culture.
        "uint u = 7; byte y = 8; ushort h = 9; ulong w = 10; return $\"{u}|{y}|{h}|{w}|\" + u + y + \"|\" + w.ToString();",
        // An aligned hole pads the culture's text, and so does a composite placeholder.
        "double d = -1234.5; int i = -42; return $\"[{d,10}][{d,-10}][{i,5}]\" + string.Format(\"[{0,10}][{1,-5}]\", d, i);",
        // An alignment pads whatever a value's own text is, nothing included, with no format to read it by (#3045).
        "int? none = null; bool on = true; object held = -1.5; object day = new DateOnly(2026, 12, 26); (int, double) pair = (-1, -2.5); "
            + "string? text = null; char c = 'x'; "
            + "return $\"[{none,4}][{on,-6}][{held,7}][{day,12}][{pair,12}][{text,3}][{c,-3}][{-1.5m,6}]\";",
        // A nullable number writes its value's text, or nothing.
        "double? some = -1.5, none = null; int? count = -3; "
            + "return $\"{some}|{none}|{count}|\" + some + \"|\" + none + \"|\" + some.ToString() + \"|\" + none.ToString() + \"|\" + count;",
        // The current culture, or a null provider, is the call with none.
        "double d = -1.5; int i = -7; return d.ToString(System.Globalization.CultureInfo.CurrentCulture) + \"|\" "
            + "+ d.ToString((IFormatProvider)null) + \"|\" + i.ToString(System.Globalization.CultureInfo.CurrentCulture) + \"|\" "
            + "+ string.Concat(\"v=\", d, \";\", i);",
        // A value written for a MACHINE says so, and keeps its shape whoever reads the page.
        "double d = -1.5; return d.ToString(System.Globalization.CultureInfo.InvariantCulture) + \"px|\" "
            + "+ (-5).ToString(System.Globalization.CultureInfo.InvariantCulture) + \"|\" "
            + "+ 1.5m.ToString(System.Globalization.CultureInfo.InvariantCulture) + \"|\" "
            + "+ string.Format(System.Globalization.CultureInfo.InvariantCulture, \"{0}|{1}\", d, -5);",
    ];

    public static IEnumerable<object?[]> CasesInEveryCulture() =>
        Cases.SelectMany(statements => Cultures.Select(culture => new object?[] { statements, culture }));

    public static IEnumerable<object?[]> EveryCulture() => Cultures.Select(culture => new object?[] { culture });

    /// <summary>A record's text is what its PrintMembers writes: each member as a concatenation writes
    /// it, a number in the culture, a null as nothing, a bool as True and an enum as its name. The twin
    /// wrote each member through a template hole, JavaScript's own text of it.</summary>
    [SkippableTheory]
    [MemberData(nameof(EveryCulture))]
    public void ARecordsText_WritesItsMembersAsDotNetDoes(string? culture)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            "return new Reading(-1234.5, -5, null, true, Scale.Large, 0.1f).ToString();",
            "public enum Scale { Small, Large }\n"
            + "public record Reading(double Value, int Delta, string? Note, bool Live, Scale Scale, float Ratio);",
            culture);
    }

    [SkippableTheory]
    [MemberData(nameof(CasesInEveryCulture))]
    public void ANumbersText_WithNoSpecifier_IsTheCulturesAsInDotNet(string statements, string? culture)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, culture: culture);
    }
}
