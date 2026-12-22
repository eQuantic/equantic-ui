using System.Globalization;
using eQuantic.UI.Masking;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// A seeded session over a <see cref="MaskFormatter"/> (#1972): edits drawn from the four kinds over random selections
/// of the text the field shows, as a host makes them (a Backspace at a caret is the position before it, a Delete the
/// one after), with characters drawn from the mask's classes and their edges (digits outside ASCII, an accented letter,
/// the culture's separators, the prompt, a space), and now and then the overwrite toggle, an undo or a redo. The steps
/// are recorded with what the formatter answered, so the same session is asked again of winforms' composites over .NET's
/// provider and of the formatter's twin in the browser.
/// </summary>
public sealed class MaskSession(string mask, string culture, int seed)
{
    public string Mask { get; } = mask;
    public string Culture { get; } = culture;

    /// <summary>The masks the corpus asks about, each in its culture, that a field can hold with the SDK's options.</summary>
    public static IEnumerable<(string Mask, string Culture)> CorpusMasks() =>
        MaskCorpusCases.Editing.Select(c => (c.Mask, c.Culture))
            .Concat(MaskCorpusCases.Provider.Where(c => c.Options == MaskOptions.None && c.Mask.Length > 0 && !c.Mask.Contains('\t'))
                .Select(c => (c.Mask, c.Culture)))
            .Distinct();

    /// <summary>A seed of the mask and the culture that every run and every host derives alike, which a string's own
    /// hash is not: .NET randomizes it per process.</summary>
    public static int SeedOf(string mask, string culture) =>
        (mask + "|" + culture).Aggregate(2026_12_01, (seed, ch) => unchecked(seed * 31 + ch));

    /// <summary>The session's first <paramref name="count"/> steps, run on .NET in its culture.</summary>
    public List<MaskSessionStep> Run(int count)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(Culture);
        try
        {
            return Steps(count);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private List<MaskSessionStep> Steps(int count)
    {
        var random = new Random(seed);
        var formatter = new MaskFormatter(Mask);
        var format = CultureInfo.CurrentCulture;
        // Characters, not code units: a letter outside the plane is a pair, typed as one, and a combining mark follows a
        // letter, so neither half of a pair is ever written alone.
        var pool = new List<string>
        {
            "0", "1", "5", "9", "a", "B", "z", " ", "\u00E9", "_", "-", "(", ")", "+", "\uFF11", "\u0663", "a\u0301",
            "\uD801\uDC00", "\u00DF",
            format.NumberFormat.NumberDecimalSeparator, format.NumberFormat.NumberGroupSeparator,
            format.DateTimeFormat.DateSeparator, format.DateTimeFormat.TimeSeparator, format.NumberFormat.CurrencySymbol,
        };
        string Text(int count) => string.Concat(Enumerable.Range(0, count).Select(_ => pool[random.Next(pool.Count)]));

        var steps = new List<MaskSessionStep>();
        var value = new TextEditingValue("", 0, 0);
        for (var i = 0; i < count; i++)
        {
            var length = value.Text.Length;
            var start = random.Next(length + 1);
            var end = random.Next(3) == 0 ? random.Next(start, length + 1) : start;
            var current = new TextEditingValue(value.Text, start, end);

            var roll = random.Next(100);
            if (roll < 6)
            {
                var command = roll < 2 ? TextCommand.ToggleOverwrite : roll < 4 ? TextCommand.Undo : TextCommand.Redo;
                var answer = formatter.Command(current, command);
                steps.Add(new MaskSessionStep(current, null, command, answer));
                value = answer ?? current;
                continue;
            }

            TextEdit edit;
            if (roll < 50) edit = new TextEdit(start, end, Text(random.Next(8) == 0 ? 2 : 1), TextEditKind.Typed);
            else if (roll < 65) edit = new TextEdit(start, end, Text(random.Next(7)), TextEditKind.Pasted);
            else if (roll < 85)
                edit = start != end ? new TextEdit(start, end, "", TextEditKind.DeletedBackward)
                    : new TextEdit(Math.Max(0, start - 1), start, "", TextEditKind.DeletedBackward);
            else
                edit = start != end ? new TextEdit(start, end, "", TextEditKind.DeletedForward)
                    : new TextEdit(start, Math.Min(length, start + 1), "", TextEditKind.DeletedForward);

            var formatted = formatter.Format(current, edit);
            steps.Add(new MaskSessionStep(current, edit, null, formatted));
            value = formatted;
        }
        return steps;
    }
}
