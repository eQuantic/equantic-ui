using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A week whose events a pointer, a finger or the keyboard moves to another time and another day (#2117): each day is
/// a <c>DropZone</c> of the group <c>week</c> stepped every half hour, each event a <c>DragItem</c> placed in the day's
/// <c>Stack</c> by its time. The week paints where an event would land from the day's hover report, refuses Wednesday,
/// which is closed, and moves the event in its own list when it is dropped. A press on an event that does not travel
/// still opens it.
/// </summary>
[Page("/week", Title = "Week — eQuantic Console")]
public sealed class WeekScreen : StatefulComponent
{
    private static readonly string[] Days = ["Mon", "Tue", "Wed", "Thu", "Fri"];
    private static readonly string[] DayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];

    /// <summary>The first hour of the grid, and how many hours it shows.</summary>
    private const int FirstHour = 8;
    private const int Hours = 10;

    /// <summary>How tall half an hour is, in logical pixels: the zones' step down.</summary>
    private const float HalfHour = 24;

    private List<WeekEvent> _events =
    [
        new("dentist", "Dentist", "Mon", 120, 60),
        new("review", "Design review", "Tue", 60, 90),
        new("lunch", "Lunch with Ana", "Thu", 240, 60),
        new("gym", "Gym", "Fri", 30, 60),
    ];

    private ZoneDrop? _landing;
    private string? _opened;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var days = new Row(gap: Space.S1) { Cross = CrossAlign.Start, Width = SizeValue.Fill };
        days.Add(Hourly(context));
        for (var i = 0; i < Days.Length; i++) days.Add(new Flexible(DayOf(context, i)));

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("Week", TypeRole.Heading, theme.TextPrimary),
            Text("Drag an event to another time or day, or focus it and press Space, the arrows and Enter. Wednesday is closed.",
                TypeRole.BodyM, theme.TextSecondary),
            days,
            Text(_opened is null ? "No event opened." : $"Opened: {_opened}", TypeRole.BodyL, theme.TextSecondary),
        ]));
    }

    /// <summary>The hours down the start of the week.</summary>
    private static VisualNode Hourly(ComponentContext context)
    {
        var theme = context.Theme;
        var hours = Stack(width: 44, height: HalfHour * 2 * Hours);
        for (var hour = 0; hour < Hours; hour++)
            hours.Add(Positioned(Text($"{FirstHour + hour:D2}:00", TypeRole.Caption, theme.TextSecondary),
                top: hour * HalfHour * 2));
        // A header as tall as the days', so the hours stand beside their lines: a no-break space, since a plain one
        // collapses to nothing in a browser.
        return Column(gap: Space.S2, children: [Text("\u00A0", TypeRole.Label, theme.TextSecondary), hours]);
    }

    private VisualNode DayOf(ComponentContext context, int index)
    {
        var theme = context.Theme;
        var day = Days[index];
        var closed = day == "Wed";
        var grid = Stack(width: SizeValue.Fill, height: HalfHour * 2 * Hours);
        // The hour lines, under everything.
        for (var hour = 1; hour < Hours; hour++)
            grid.Add(Positioned(Box(new BoxStyle { Height = 1, Background = theme.Border }), top: hour * HalfHour * 2,
                start: 0, end: 0));
        // Where the carried event would land, drawn by the week from the day's report.
        if (_landing is { } landing && landing.To == day && _events.FirstOrDefault(e => e.Id == landing.Item) is { } carried)
            grid.Add(Positioned(Box(new BoxStyle
            {
                Height = carried.Length / 30f * HalfHour,
                BorderWidth = 2,
                BorderColor = theme.FocusRing,
                CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
            }), top: landing.Position.Y, start: 2, end: 2));
        foreach (var e in _events.Where(e => e.Day == day))
            grid.Add(Positioned(DragItem(Card(context, e), e.Id, name: e.Title), top: e.Start / 30f * HalfHour,
                start: 2, end: 2));

        return Column(gap: Space.S2, children: [
            Text(day, TypeRole.Label, closed ? theme.TextMuted : theme.TextSecondary),
            Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Background = closed ? theme.SurfaceSubtle : theme.Surface,
                BorderWidth = 1,
                BorderColor = theme.Border,
                CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
            },
            DropZone(grid, day, Drop, group: "week", step: new Size(0, HalfHour), label: DayNames[index],
                onHovered: drop => SetState(() => _landing = drop),
                accepts: drop => drop.To != "Wed",
                describes: drop => $"{NameOf(drop.To)}, {TimeAt(drop.Position.Y)}")),
        ]);
    }

    private VisualNode Card(ComponentContext context, WeekEvent e)
    {
        var theme = context.Theme;
        return Pressable(Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = e.Length / 30f * HalfHour,
            Padding = EdgeInsets.All(Space.S1),
            Background = theme.Colors(Variant.Primary).Base,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
        }, Text($"{TimeAt(e.Start / 30f * HalfHour)} {e.Title}", TypeRole.Caption, theme.Colors(Variant.Primary).OnBase,
            // As many lines as its half hours hold, so a narrow day cuts the title rather than spilling it.
            maxLines: Math.Max(1, e.Length / 30))),
            () => SetState(() => _opened = e.Title));
    }

    /// <summary>Moves the event to the day it landed in, at the half hour its top landed on.</summary>
    private void Drop(ZoneDrop drop) => SetState(() =>
    {
        _landing = null;
        _events = _events.Select(e => e.Id == drop.Item
            ? e with { Day = drop.To, Start = (int)(drop.Position.Y / HalfHour) * 30 }
            : e).ToList();
    });

    private static string NameOf(string day)
    {
        for (var i = 0; i < Days.Length; i++)
            if (Days[i] == day) return DayNames[i];
        return day;
    }

    /// <summary>The time a place down the grid stands for.</summary>
    private static string TimeAt(float y)
    {
        var minutes = (int)(y / HalfHour) * 30;
        return $"{FirstHour + minutes / 60:D2}:{minutes % 60:D2}";
    }
}
