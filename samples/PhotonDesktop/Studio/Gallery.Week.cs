using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// The week (#2117): events a pointer, a finger or the keyboard moves to another time and another day, the same week
/// the web dashboard's <c>/week</c> draws, from the same two nodes. Each day is a <c>DropZone</c> of the group
/// <c>week</c> stepped every half hour, each event a <c>DragItem</c> placed in the day's <c>Stack</c> by its time; the
/// week paints where an event would land from the day's hover report, refuses Wednesday, which is closed, and moves the
/// event in its own list when it is dropped. A press on an event that does not travel still opens it.
/// </summary>
public static partial class Gallery
{
    private static readonly string[] WeekDays = ["Mon", "Tue", "Wed", "Thu", "Fri"];
    private static readonly string[] WeekDayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];

    /// <summary>The first hour of the grid, how many hours it shows, and how tall half an hour is: the zones' step.</summary>
    private const int WeekFirstHour = 8;
    private const int WeekHours = 8;
    private const float WeekHalfHour = 20;

    private static VisualNode Week(IAppTheme theme, SectionState state, Action<Action> mutate)
    {
        var days = new Row(gap: Space.S1) { Cross = CrossAlign.Start, Width = SizeValue.Fill };
        days.Add(WeekHourly(theme));
        for (var i = 0; i < WeekDays.Length; i++) days.Add(new Flexible(WeekDay(theme, state, mutate, i), 1));

        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "Drag an event to another time or day, or focus it and press Space: the arrows carry it by half hours and "
            + "days, Enter drops it and Escape puts it back. Wednesday is closed."));
        column.Add(days);
        column.Add(Label(theme, state.WeekOpened is null ? "No event opened." : $"Opened: {state.WeekOpened}"));
        return Section(theme, "Week", column);
    }

    /// <summary>The hours down the start of the week.</summary>
    private static VisualNode WeekHourly(IAppTheme theme)
    {
        var hours = new Stack { Width = 40, Height = WeekHalfHour * 2 * WeekHours };
        for (var hour = 0; hour < WeekHours; hour++)
            hours.Add(new Positioned(new Text($"{WeekFirstHour + hour:D2}:00", TypeRole.Caption, theme.TextSecondary,
                maxLines: 1), top: hour * WeekHalfHour * 2));
        var column = new Column(gap: Space.S2);
        column.Add(new Text("\u00A0", TypeRole.Label, theme.TextSecondary, maxLines: 1));
        column.Add(hours);
        return column;
    }

    private static VisualNode WeekDay(IAppTheme theme, SectionState state, Action<Action> mutate, int index)
    {
        var day = WeekDays[index];
        var closed = day == "Wed";
        var grid = new Stack { Width = SizeValue.Fill, Height = WeekHalfHour * 2 * WeekHours };
        // The hour lines, under everything.
        for (var hour = 1; hour < WeekHours; hour++)
            grid.Add(new Positioned(new Box(new BoxStyle { Height = 1, Background = theme.Border }),
                top: hour * WeekHalfHour * 2, end: 0, start: 0));
        // Where the carried event would land, drawn by the week from the day's report.
        if (state.WeekLanding is { } landing && landing.To == day
            && state.WeekEvents.FirstOrDefault(e => e.Id == landing.Item) is { } carried)
            grid.Add(new Positioned(new Box(new BoxStyle
            {
                Height = carried.Length / 30f * WeekHalfHour,
                BorderWidth = 2,
                BorderColor = theme.FocusRing,
                CornerRadius = new CornerRadii(Radius.Sm),
            }), top: landing.Position.Y, end: 2, start: 2));
        foreach (var e in state.WeekEvents.Where(e => e.Day == day))
            grid.Add(new Positioned(DragItem(WeekEventOf(theme, state, mutate, e), e.Id, name: e.Title),
                top: e.Start / 30f * WeekHalfHour, end: 2, start: 2));

        var body = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        body.Add(new Text(day, TypeRole.Label, closed ? theme.TextMuted : theme.TextSecondary, maxLines: 1));
        body.Add(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = closed ? theme.SurfaceSubtle : theme.Surface,
            BorderWidth = 1,
            BorderColor = theme.Border,
            CornerRadius = new CornerRadii(Radius.Sm),
        },
        DropZone(grid, day, drop => mutate(() => DropEvent(state, drop)), group: "week",
            step: new Size(0, WeekHalfHour), label: WeekDayNames[index],
            onHovered: drop => mutate(() => state.WeekLanding = drop),
            accepts: drop => drop.To != "Wed",
            describes: drop => $"{WeekDayName(drop.To)}, {WeekTimeAt(drop.Position.Y)}")));
        return body;
    }

    private static VisualNode WeekEventOf(IAppTheme theme, SectionState state, Action<Action> mutate, WeekEvent e) =>
        new Pressable(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = e.Length / 30f * WeekHalfHour,
            Padding = EdgeInsets.All(Space.S1),
            Background = theme.Colors(Variant.Primary).Base,
            CornerRadius = new CornerRadii(Radius.Sm),
        }, new Text($"{WeekTimeAt(e.Start / 30f * WeekHalfHour)} {e.Title}", TypeRole.Caption, theme.Colors(Variant.Primary).OnBase,
            maxLines: 1)),
        () => mutate(() => state.WeekOpened = e.Title));

    /// <summary>Moves the event to the day it landed in, at the half hour its top landed on.</summary>
    private static void DropEvent(SectionState state, ZoneDrop drop)
    {
        state.WeekLanding = null;
        state.WeekEvents = state.WeekEvents.Select(e => e.Id == drop.Item
            ? e with { Day = drop.To, Start = (int)(drop.Position.Y / WeekHalfHour) * 30 }
            : e).ToList();
    }

    private static string WeekDayName(string day)
    {
        for (var i = 0; i < WeekDays.Length; i++)
            if (WeekDays[i] == day) return WeekDayNames[i];
        return day;
    }

    /// <summary>The time a place down the grid stands for.</summary>
    private static string WeekTimeAt(float y)
    {
        var minutes = (int)(y / WeekHalfHour) * 30;
        return $"{WeekFirstHour + minutes / 60:D2}:{minutes % 60:D2}";
    }
}
