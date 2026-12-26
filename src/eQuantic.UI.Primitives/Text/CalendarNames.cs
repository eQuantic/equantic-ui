using System.Globalization;

namespace eQuantic.UI.Primitives;

/// <summary>
/// What a CALENDAR has to say in the reader's language: which day the week starts on, and the
/// names of the days and months. Resolved at CALL time against the active format culture — the
/// same rule <c>ToString("d")</c> follows, and the reason a culture switch redraws a month grid
/// without anything re-fetching anything.
/// <para>
/// The client twin (<c>shared/calendar-names.ts</c>) does NOT re-derive these: on a page with a
/// server behind it the twin reads the catalog the server sent, verbatim. That is the only way
/// the two sides are equal by construction rather than by coincidence — this side reads
/// <see cref="CultureInfo"/> and <c>Intl</c> reads the browser's own tables, and they are
/// different data by design. <c>ar-EG</c> abbreviates Sunday with the definite article in one ICU
/// build and without it in another; two JS engines disagreed with each other in the same probe.
/// A Linux server therefore sends its spelling and every one of its clients shows that spelling,
/// with no flicker between the SSR markup and the hydrated tree.
/// </para>
/// <para>
/// <c>Intl</c> is the twin's FALLBACK, for a culture whose catalog no server sent: a culture
/// switched in the browser while <c>/_equantic/culture/{name}.json</c> could not be reached (no
/// network, a server down). A page the server rendered always carries its culture's catalog, and
/// a page with no culture installed is in the invariant culture, whose catalog the runtime
/// carries.
/// </para>
/// <para>
/// The fallback cannot say <see cref="DayNamesShort"/>, and that is the one place it answers
/// differently. A day's column reads CLDR's short width from the table the SDK carries ("Su",
/// "dom."), and with no catalog the twin reads <c>Intl</c>'s abbreviated width, whole words in pt-PT
/// (#2019).
/// </para>
/// <para>
/// The committed fixture is a SAMPLE for the TypeScript specs, not a promise that three ICUs
/// agree: it proves the twin reads a catalog back verbatim and that the fallback has the right
/// shape. What the .NET side is asked for is the MAPPING, that these members read the culture's
/// own tables, which is the same on every host.
/// </para>
/// <para>
/// NARROW day names are deliberately ABSENT. .NET has none, and CLDR's narrow width is not a name
/// a reader can tell days apart by: "S" is both Sunday and Saturday in English, "T" Tuesday and
/// Thursday. Taking the first character of a longer name is no rescue either: Chinese would read
/// seven identical headers, because 周日/周一/周二 all begin with the same glyph.
/// </para>
/// </summary>
public static class CalendarNames
{
    /// <summary>The day the week starts on for the active culture, as
    /// <see cref="System.DayOfWeek"/>'s numbering (0 = Sunday): 0 in the United States and Brazil,
    /// 1 across most of Europe, 6 in Egypt.</summary>
    public static int FirstDayOfWeek => (int)Format.FirstDayOfWeek;

    /// <summary>
    /// The seven day names in their SHORT form, what a day's column in a month grid is headed with,
    /// ALWAYS Sunday-first: the calendar rotates them by <see cref="FirstDayOfWeek"/>, so the
    /// array's order never depends on the culture and an index is always
    /// <see cref="System.DayOfWeek"/>'s.
    /// <para>
    /// CLDR's short width ("Su", "dom.", "So.", 周日), read from the table the SDK carries
    /// (<see cref="DayNamesShortFor"/>), so a header names its days the same way on every host. The
    /// abbreviated names are what a date writes with <c>ddd</c>, and in some cultures they are whole
    /// words: pt-PT abbreviates Sunday as "domingo", which a 44 dp column cut to "domi…" (#2019).
    /// Flutter heads its calendar with a width shorter than the abbreviated one too.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> DayNamesShort => DayNamesShortFor(CultureInfo.CurrentCulture);

    /// <summary>
    /// The seven short day names of <paramref name="culture"/>, Sunday first, as
    /// <see cref="DayNamesShort"/> reads them for the active culture.
    /// <para>
    /// They come from CLDR's short width in the release the SDK pins (<c>CldrDayNames</c>, which
    /// <c>scripts/generate-day-names.cs</c> writes), and never from the host: .NET's
    /// <c>ShortestDayNames</c> answers CLDR's short width on macOS and Linux and its narrow width on
    /// Windows, "S" for both Sunday and Saturday, so the same app headed its calendar two ways by where
    /// it was served (#2032). The culture is looked up by its name, then by that name with its last
    /// subtag removed (pt-PT, pt), as CLDR inherits. The invariant culture, and a culture CLDR does not
    /// name, keep .NET's own: the invariant culture's are .NET's constants on every host. So does a
    /// culture whose names the app set itself, a clone whose <c>ShortestDayNames</c> it assigned: those
    /// are the app's choice, not the host's.
    /// </para>
    /// </summary>
    [ServerOnly]
    public static IReadOnlyList<string> DayNamesShortFor(CultureInfo culture)
    {
        var own = culture.DateTimeFormat.ShortestDayNames;
        if (culture.Name.Length == 0
            || !own.SequenceEqual(CultureInfo.GetCultureInfo(culture.Name).DateTimeFormat.ShortestDayNames))
            return own;
        for (var name = culture.Name; name.Length > 0; name = name[..Math.Max(0, name.LastIndexOf('-'))])
        {
            if (CldrDayNames.Locales.TryGetValue(name, out var at)) return Carried[at];
        }
        return own;
    }

    /// <summary>The carried table's names, each read-only, so no caller can write into it.</summary>
    private static readonly IReadOnlyList<string>[] Carried =
        [.. CldrDayNames.Names.Select(names => (IReadOnlyList<string>)Array.AsReadOnly(names))];

    /// <summary>The seven day names in full, Sunday-first — what a cell announces to a screen
    /// reader ("Friday, July 17"), where the abbreviation would be read letter by letter.</summary>
    public static IReadOnlyList<string> DayNamesLong => Format.DayNames;

    /// <summary>The twelve month names in full, January-first.</summary>
    public static IReadOnlyList<string> MonthNames => Trimmed(Format.MonthNames);

    /// <summary>The twelve month names abbreviated, January-first.</summary>
    public static IReadOnlyList<string> MonthNamesShort => Trimmed(Format.AbbreviatedMonthNames);

    /// <summary>
    /// The culture's short date pattern, as .NET writes it: <c>M/d/yyyy</c> in the United States,
    /// <c>dd/MM/yyyy</c> in Brazil, <c>yyyy-MM-dd</c> in Sweden.
    /// <para>
    /// Handed out RAW because two readers need it and they need different things: the parser
    /// reads which slot holds what, and the field's hint reads the order to show. Deriving either
    /// one from a translated string is how a hint ends up telling a reader to type the date in an
    /// order the parser then refuses.
    /// </para>
    /// </summary>
    public static string ShortDatePattern => Format.ShortDatePattern;

    private static DateTimeFormatInfo Format => CultureInfo.CurrentCulture.DateTimeFormat;

    /// <summary>.NET's month arrays carry THIRTEEN entries — the thirteenth is the leap month of
    /// lunisolar calendars, empty for every Gregorian culture. Handing it out would put a nameless
    /// month in a picker's year grid.</summary>
    private static IReadOnlyList<string> Trimmed(string[] months) => months.Length > 12
        ? months[..12]
        : months;
}
