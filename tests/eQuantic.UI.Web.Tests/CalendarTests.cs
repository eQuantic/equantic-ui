using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;
// The component, not System.Globalization's — this file needs both namespaces.
using Calendar = eQuantic.UI.Components.Calendar;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The month grid (design system C15), asserted through what it RENDERS rather than through its
/// private state — a calendar is right when a screen reader and a keyboard agree with it, and both
/// of those read the tree.
/// </summary>
public class CalendarTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    /// <summary>The culture <see cref="Render(VisualNode, string)"/> pins, so an expectation built here reads the same
    /// day and month names the tree does.</summary>
    private static readonly CultureInfo Culture = new("en-US");

    /// <summary>A day that is deliberately NOT today, on any day this ever runs.</summary>
    /// <remarks>
    /// The dates here used to be literals, and one of them (2026-09-03) became today — the cell's
    /// accessible name gains ", today" on exactly that date, and a test asserting the plain name
    /// went red for one day. A calendar reads <c>DateTime.Now</c> and no test can pin it, so the
    /// dates a test asserts on must be chosen RELATIVE to today rather than written down.
    /// </remarks>
    private static DateOnly NotToday(int daysFromNow) =>
        DateOnly.FromDateTime(DateTime.Now).AddDays(daysFromNow == 0 ? 1 : daysFromNow);

    private static readonly DateOnly July17 = new(2026, 7, 17);

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    /// <summary>Renders under a fixed culture, so a machine in São Paulo and one in Berlin assert
    /// the same tree.</summary>
    private static HtmlNode Render(VisualNode node, string culture = "en-US") => Render(node, new CultureInfo(culture));

    private static HtmlNode Render(VisualNode node, CultureInfo culture)
    {
        var previousFormat = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            // BOTH: the day and month names follow the FORMAT culture, and the chevron labels come
            // from SdkStrings through a ResourceManager, which reads the UI culture. Pinning only
            // the first passes here and fails on a machine whose language is not English.
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            return WebRealizer.Lower(node, Theme).Render();
        }
        finally
        {
            CultureInfo.CurrentCulture = previousFormat;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    private static IReadOnlyList<HtmlNode> Cells(HtmlNode tree) =>
        Walk(tree).Where(n => n.Attributes.GetValueOrDefault("role") == "gridcell").ToList();

    private static IReadOnlyList<string> Headers(HtmlNode tree) =>
        Walk(tree).Where(n => n.Attributes.GetValueOrDefault("role") == "columnheader")
            .Select(TextOf).ToList();

    private static string TextOf(HtmlNode node) =>
        node.TextContent is { Length: > 0 } own
            ? own
            : string.Concat(node.Children.Select(TextOf));

    [Fact]
    public void TheMonthIsAGrid_WithSevenColumnHeadersAndTheMonthAsItsName()
    {
        var tree = Render(new Calendar(July17));

        var grid = Walk(tree).Single(n => n.Attributes.GetValueOrDefault("role") == "grid");
        grid.Attributes["aria-label"].Should().Be("July 2026");
        // The host .NET's shortest names: CLDR's short width on macOS and Linux, its narrow one on Windows.
        Headers(tree).Should().Equal(Culture.DateTimeFormat.ShortestDayNames);
        // Six weeks always: a five-week month must not change the grid's height as the user pages.
        Walk(tree).Count(n => n.Attributes.GetValueOrDefault("role") == "row").Should().Be(7);
    }

    [Fact]
    public void OnlyThisMonthsDaysAreCells_AndTheSelectedOneSaysSo()
    {
        var cells = Cells(Render(new Calendar(July17)));

        // July has 31 days; the surrounding weeks are holes, not greyed numbers (C15).
        cells.Should().HaveCount(31);
        cells.Select(TextOf).Should().Equal(Enumerable.Range(1, 31).Select(d => d.ToString()));
        cells.Count(c => c.Attributes.GetValueOrDefault("aria-selected") == "true").Should().Be(1);
        cells.Single(c => c.Attributes.GetValueOrDefault("aria-selected") == "true")
            .Attributes["aria-label"].Should().Be("Friday, 17 July 2026");
    }

    [Fact]
    public void ACellIsNamedByItsFullDayName_BecauseAScreenReaderSpellsTheAbbreviation()
    {
        var cells = Cells(Render(new Calendar(July17)));
        cells[0].Attributes["aria-label"].Should().Be("Wednesday, 1 July 2026");
        cells[^1].Attributes["aria-label"].Should().Be("Friday, 31 July 2026");
    }

    [Fact]
    public void TheWeekStartsWhereTheCultureSaysItDoes()
    {
        // en-US starts on Sunday, fr-FR on Monday — the same array, rotated exactly once.
        Headers(Render(new Calendar(July17))).First().Should().Be(Culture.DateTimeFormat.ShortestDayNames[0]);
        Headers(Render(new Calendar(July17), "fr-FR")).First()
            .Should().Be(new CultureInfo("fr-FR").DateTimeFormat.ShortestDayNames[1]);
        Headers(Render(new Calendar(July17), "fr-FR")).Should().HaveCount(7);
    }

    /// <summary>
    /// A pt-PT header reads the culture's SHORT names, which fit a 44 dp column, where its abbreviated
    /// ones are whole words that were cut to "domi…" (#2019); and an app that counts its week from
    /// Monday says so, without changing its culture.
    /// </summary>
    [Fact]
    public void APtPtCalendar_HeadsItsColumnsWithTheShortNames_AndStartsWhereTheAppSays()
    {
        // The host .NET's shortest names, which `CalendarNamesFixtureTests` pins: "dom." on macOS and Linux, "D"
        // on Windows.
        var names = new CultureInfo("pt-PT").DateTimeFormat.ShortestDayNames;
        var december = new DateOnly(2026, 12, 1);
        Headers(Render(new Calendar(december), "pt-PT")).Should().Equal(names);

        var monday = Render(new Calendar(december, firstDayOfWeek: DayOfWeek.Monday), "pt-PT");
        Headers(monday).Should().Equal(names.Skip(1).Append(names[0]));
        // The 1st of December 2026 is a Tuesday: the second column of the first week, under "ter.".
        var firstWeek = Walk(monday).Where(n => n.Attributes.GetValueOrDefault("role") == "row").ElementAt(1);
        // The row's seven columns are the first node in it that holds seven children.
        var columns = Walk(firstWeek).First(node => node.Children.Count == 7).Children.ToList();
        columns.Should().HaveCount(7);
        TextOf(columns[1]).Should().Be("1", "Tuesday is the second day of a week that starts on Monday");
        TextOf(columns[0]).Should().BeEmpty("the Monday before it is November's, a hole");
    }

    /// <summary>
    /// A number no day has, cast to a <see cref="DayOfWeek"/>, starts the week where the culture does, as
    /// an app that names no day: read as its number, it put each day in a column the grid does not have.
    /// </summary>
    [Fact]
    public void ADayOfWeekNoDayHas_StartsTheWeekWhereTheCultureDoes()
    {
        var december = new DateOnly(2026, 12, 1);
        var culture = Headers(Render(new Calendar(december), "pt-PT"));
        foreach (var number in new[] { 7, 9, -1 })
            Headers(Render(new Calendar(december, firstDayOfWeek: (DayOfWeek)number), "pt-PT"))
                .Should().Equal(culture, $"{number} is no day, so the culture's week stands");
    }

    [Fact]
    public void OutOfRangeDaysAreNotTargets()
    {
        var bounded = new Calendar(July17, min: new DateOnly(2026, 7, 10), max: new DateOnly(2026, 7, 20));
        var cells = Cells(Render(bounded));

        // The 31 days still DRAW — the month keeps its shape — but only the allowed span is
        // pressable, so the keyboard cannot walk somewhere Enter would refuse.
        cells.Should().HaveCount(11);
        cells.Select(TextOf).Should().Equal(Enumerable.Range(10, 11).Select(d => d.ToString()));
    }

    [Fact]
    public void TheChevronsAreNamedInTheReadersLanguage()
    {
        var labels = Walk(Render(new Calendar(July17)))
            .Select(n => n.Attributes.GetValueOrDefault("aria-label"))
            .Where(l => l is not null)
            .ToList();

        // Read under the same pinned culture the tree was rendered in, so this compares the
        // string the component emitted rather than this machine's translation of it.
        labels.Should().Contain(UnderCulture(() => SdkStrings.PreviousMonth))
            .And.Contain(UnderCulture(() => SdkStrings.NextMonth));
    }

    private static string UnderCulture(Func<string> read, string culture = "en-US")
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            return read();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void OnceTheresACursor_TheActivedescendantNamesTheDayItIsOn()
    {
        // No case here had a cursor, which is why nothing noticed that the id was computed from the
        // COLUMN while the realizers number by counting CELLS. July 2026 starts on a Wednesday, so
        // the first week carries three holes: the 1st is column 3 and cell 0, and the pointer named
        // the 4th while the ring sat on the 1st.
        var calendar = new Calendar(July17);
        var first = Render(calendar);
        var firstCell = Cells(first)[0];
        firstCell.Attributes["aria-label"].Should().Be("Wednesday, 1 July 2026");

        // Pressing a day is what gives the grid a cursor.
        Press(firstCell);
        var after = Render(calendar);

        var grid = Walk(after).Single(n => n.Attributes.GetValueOrDefault("role") == "grid");
        var active = grid.Attributes["aria-activedescendant"];
        var target = Walk(after).Single(n => n.Attributes.GetValueOrDefault("id") == active);
        target.Attributes["aria-label"].Should().Be("Wednesday, 1 July 2026",
            "the activedescendant has to name the day the cursor is on, not the one at that column");
    }

    /// <summary>Invokes a lowered node's click handler — the same Action the realizer put there.</summary>
    private static void Press(HtmlNode node)
    {
        var handler = node.Events.Values.OfType<Action>().FirstOrDefault();
        handler.Should().NotBeNull("the cell has to carry a press for this test to mean anything");
        handler!();
    }

    [Fact]
    public void WhenTheAppMovesTheSelection_TheViewFollowsIt()
    {
        // A CONTROLLED calendar. Without this the instance adopted the new date and kept showing
        // the old month, so the selection was simply not on screen and the component looked like
        // it had ignored the app.
        var mounted = new Calendar(July17);
        Render(mounted);

        // Far enough ahead that it is never today, and never the same MONTH as today either —
        // the assertion below names the month the view moved to.
        var moved = NotToday(90);
        mounted.AdoptConfig(new Calendar(moved));
        var after = Render(mounted);

        var month = moved.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", Culture);
        Walk(after).Single(n => n.Attributes.GetValueOrDefault("role") == "grid")
            .Attributes["aria-label"].Should().Be(month);
        Cells(after).Single(c => c.Attributes["aria-selected"] == "true")
            .Attributes["aria-label"].Should().Be(
                moved.ToDateTime(TimeOnly.MinValue).ToString("dddd, d MMMM yyyy", Culture));
    }

    [Fact]
    public void AnUnrelatedReRender_DoesNotYankTheViewBack()
    {
        // The other half of the rule: re-syncing on EVERY adopt would drag the reader back from
        // whatever month they had paged to, on a re-render that changed nothing about the date.
        var mounted = new Calendar(July17);
        Render(mounted);
        Press(Walk(Render(mounted)).First(n =>
            n.Attributes.GetValueOrDefault("aria-label") == SdkStringUnderTest.NextMonth));

        mounted.AdoptConfig(new Calendar(July17));
        var after = Render(mounted);

        Walk(after).Single(n => n.Attributes.GetValueOrDefault("role") == "grid")
            .Attributes["aria-label"].Should().Be("August 2026");
    }

    private static class SdkStringUnderTest
    {
        internal static string NextMonth => UnderCulture(() => SdkStrings.NextMonth);
    }

    [Fact]
    public void AdoptingASelection_WhenThereWasNone_DoesNotThrow()
    {
        // The transition the `moved` check exists to detect is the one that used to break it:
        // nothing selected, then the app selects a day. Lifted in C#, `.equals(null)` in the twin.
        var mounted = new Calendar();
        Render(mounted);

        mounted.AdoptConfig(new Calendar(new DateOnly(2026, 9, 3)));
        var after = Render(mounted);

        Walk(after).Single(n => n.Attributes.GetValueOrDefault("role") == "grid")
            .Attributes["aria-label"].Should().Be("September 2026");
    }

    [Fact]
    public void TheChevronsAreBoundedByMinAndMax()
    {
        // min/max bound the chevrons exactly as they bound the arrows. Paging past the edge would
        // leave the reader looking at a month with nothing pickable in it and no way to tell why.
        var bounded = new Calendar(July17, min: new DateOnly(2026, 7, 1), max: new DateOnly(2026, 7, 31));
        var tree = Render(bounded);
        var next = Walk(tree).First(n =>
            n.Attributes.GetValueOrDefault("aria-label") == SdkStringUnderTest.NextMonth);

        Press(next);
        var after = Render(bounded);

        Walk(after).Single(n => n.Attributes.GetValueOrDefault("role") == "grid")
            .Attributes["aria-label"].Should().Be("July 2026", "August holds no reachable day");
        Cells(after).Should().HaveCount(31);
    }

    [Fact]
    public void ACalendarWithNothingSelected_Renders()
    {
        // Every other case here hands it a date, which is why the whole suite missed that an
        // unselected calendar crashed: `Selected == day` is a LIFTED comparison in C# — false for
        // null — and the twin lowered it to `selected.equals(day)`, which throws. It rendered on
        // the server and died in the browser, the worst place for a difference to live.
        var cells = Cells(Render(new Calendar()));

        cells.Should().NotBeEmpty();
        cells.Should().OnlyContain(cell => cell.Attributes["aria-selected"] == "false");
    }

    // ---- the culture's calendar (#1617) ------------------------------------------------------------

    private static readonly DateOnly January17 = new(2024, 1, 17);

    /// <summary>Runs <paramref name="act"/> in a format culture, as a press under that page's culture.</summary>
    private static void InCulture(string culture, Action act) => InCulture(new CultureInfo(culture), act);

    private static void InCulture(CultureInfo culture, Action act)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            act();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static string? GridName(HtmlNode tree) =>
        Walk(tree).Single(n => n.Attributes.GetValueOrDefault("role") == "grid").Attributes["aria-label"];

    [Fact]
    public void InAPersianCulture_TheGridIsThePersianMonth()
    {
        // January 17th 2024 is the 27th of Dey 1402, a month of 30 days from December 22nd to January 20th.
        var tree = Render(new Calendar(January17), "fa-IR");
        var cells = Cells(tree);

        GridName(tree).Should().Be("دی 1402");
        cells.Select(TextOf).Should().Equal(Enumerable.Range(1, 30).Select(d => d.ToString()));
        var wednesday = new CultureInfo("fa-IR").DateTimeFormat.DayNames[(int)DayOfWeek.Wednesday];
        cells.Single(c => c.Attributes.GetValueOrDefault("aria-selected") == "true")
            .Attributes["aria-label"].Should().Be($"{wednesday}, 27 دی 1402");
    }

    [Fact]
    public void InAThaiCulture_TheYearIsTheBuddhistOne()
    {
        var tree = Render(new Calendar(January17), "th-TH");

        GridName(tree).Should().Be("มกราคม 2567");
        Cells(tree).Should().HaveCount(31);
    }

    [Fact]
    public void InAPersianCulture_TheChevronPagesAPersianMonth()
    {
        var calendar = new Calendar(January17);
        var next = Walk(Render(calendar, "fa-IR")).First(n =>
            n.Attributes.GetValueOrDefault("aria-label") == UnderCulture(() => SdkStrings.NextMonth, "fa-IR"));

        InCulture("fa-IR", () => Press(next));
        var after = Render(calendar, "fa-IR");

        // Bahman 1402: 30 days, from January 21st to February 19th 2024.
        GridName(after).Should().Be("بهمن 1402");
        Cells(after).Should().HaveCount(30);
    }

    [Fact]
    public void ACultureSwitchedAfterTheMonthWasStored_CountsItsOwnMonth()
    {
        // Built in a Gregorian culture, the month is stored as January 1st 2024, the 11th of Dey 1402:
        // drawn in fa-IR, the grid is still the whole of Dey, from its 1st.
        Calendar calendar = null!;
        InCulture("en-US", () => calendar = new Calendar(January17));
        var cells = Cells(Render(calendar, "fa-IR"));

        cells.Should().HaveCount(30);
        cells[0].Attributes["aria-label"].Should().EndWith(", 1 دی 1402");
    }

    [Theory]
    [InlineData(1900, 5, 15)]
    [InlineData(2077, 11, 1)]
    public void ABoundedCalendarsFirstAndLastMonth_Draw(int year, int month, int day)
    {
        // The Um Al Qura calendar writes from April 30th 1900 to November 16th 2077, its first month's first
        // day and its last month's last: the grid's leading and trailing weeks reach days it does not write,
        // and the grid draws without asking them their month. Set explicitly, on whichever culture the host
        // offers it to, because Linux's ar-SA counts Gregorian by default.
        var shown = new DateOnly(year, month, day);
        var culture = UmAlQura();

        Cells(Render(new Calendar(shown), culture)).Should().HaveCount(year == 1900 ? 29 : 30,
            "Muharram 1318 has 29 days and Dhu al-Hijjah 1500 has 30");
    }

    /// <summary>The chevron that pages <paramref name="direction"/>, named in <paramref name="culture"/>'s language.</summary>
    private static HtmlNode Chevron(HtmlNode tree, CultureInfo culture, int direction) =>
        Walk(tree).First(n => n.Attributes.GetValueOrDefault("aria-label")
            == UnderCulture(() => direction > 0 ? SdkStrings.NextMonth : SdkStrings.PreviousMonth, culture.Name));

    [Theory]
    [InlineData(2077, 11, 1, 1)]
    [InlineData(1900, 5, 15, -1)]
    public void ABoundedCalendarsChevron_StopsAtItsRange(int year, int month, int day, int direction)
    {
        // The chevron past Um Al Qura's last month (November 2077) or before its first (April 1900) has no
        // month to page to: the grid stays where it is, where it asked a month .NET refuses (#1849).
        var culture = UmAlQura();
        var calendar = new Calendar(new DateOnly(year, month, day));
        var before = Render(calendar, culture);

        InCulture(culture, () => Press(Chevron(before, culture, direction)));
        var after = Render(calendar, culture);

        GridName(after).Should().Be(GridName(before));
        Cells(after).Should().HaveCount(Cells(before).Count);
    }

    [Theory]
    [InlineData(9999, 12, 15, 1)]
    [InlineData(1, 1, 15, -1)]
    public void TheGregorianCalendarsFirstAndLastMonth_DrawAndStop(int year, int month, int day, int direction)
    {
        // December 9999's last week and January 1's first reach days no date names: they are holes, and
        // the chevron past them stays (#1849), where both failed to build.
        var culture = new CultureInfo("en-US");
        var calendar = new Calendar(new DateOnly(year, month, day));
        var before = Render(calendar, culture);
        Cells(before).Should().HaveCount(31);

        InCulture(culture, () => Press(Chevron(before, culture, direction)));
        GridName(Render(calendar, culture)).Should().Be(GridName(before));
    }

    /// <summary>A culture counting in the Um Al Qura calendar: whichever one its host's data offers it to.</summary>
    private static CultureInfo UmAlQura()
    {
        var calendar = new UmAlQuraCalendar();
        var culture = (CultureInfo)CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .OrderBy(candidate => candidate.Name != "ar-SA")
            .First(candidate => candidate.OptionalCalendars.Any(optional => optional is UmAlQuraCalendar))
            .Clone();
        culture.DateTimeFormat.Calendar = calendar;
        return culture;
    }

    [Fact]
    public void NothingIsFocusedUntilTheGridIsEntered()
    {
        var grid = Walk(Render(new Calendar(July17)))
            .Single(n => n.Attributes.GetValueOrDefault("role") == "grid");

        // A calendar nobody has touched shows no focus ring — activedescendant points at nothing
        // because there is nothing to point at, which is different from pointing at a missing id.
        grid.Attributes.ContainsKey("aria-activedescendant").Should().BeFalse();
    }
}
