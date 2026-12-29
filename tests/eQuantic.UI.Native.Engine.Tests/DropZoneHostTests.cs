using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Items carried over drop zones on Photon (#2117), driven through the host the way a shell drives it: a press, moves,
/// frames and a release, or keys. Each case is one the browser's <c>dom/drop-zone.spec.ts</c> proves for the web, with
/// the same figures, so a week written once moves its events the same way on both targets.
/// </summary>
public class DropZoneHostTests
{
    private const float DayWidth = 100;
    private const float DayHeight = 480;
    private const float HalfHour = 24;

    /// <summary>A week of three days, each a zone of the group <c>week</c> stepped every half hour, with the dentist on
    /// Monday from 48 to 96, which applies a drop as an app does; and a fourth zone of another group.</summary>
    private sealed class Week : StatefulComponent
    {
        public Dictionary<string, (string Day, float Top)> Events { get; } = new() { ["dentist"] = ("mon", 48) };
        public List<(string Zone, ZoneDrop? Drop)> Hovered { get; } = [];
        public List<ZoneDrop> Dropped { get; } = [];
        public List<string> Pressed { get; } = [];
        public Func<ZoneDrop, bool>? Guard { get; set; }
        public int Asked { get; set; }
        public ZoneAnnouncements? Words { get; set; }
        public bool Describes { get; set; } = true;

        /// <summary>Whether the week draws where the carried event would land, before the events, from each report, as
        /// the dashboard's week does (#2123): every report builds the events again, one place further along.</summary>
        public bool Lands { get; set; }

        private ZoneDrop? _landing;

        public override VisualNode Build(ComponentContext context)
        {
            var row = new Row(gap: 0) { Cross = CrossAlign.Start };
            foreach (var (day, group) in new[] { ("mon", "week"), ("tue", "week"), ("wed", "week"), ("other", "else") })
            {
                var grid = new Stack { Width = DayWidth, Height = DayHeight };
                if (_landing is { } landing && landing.To == day)
                    grid.Add(new Positioned(new Box(new BoxStyle { Width = DayWidth, Height = 48, BorderWidth = 2 }),
                        top: landing.Position.Y, start: 0));
                foreach (var (id, (at, top)) in Events)
                {
                    if (at != day) continue;
                    var name = id;
                    grid.Add(new Positioned(new DragItem(new Pressable(new Box(new BoxStyle
                    {
                        Width = DayWidth,
                        Height = 48,
                        Background = context.Theme.Colors(Variant.Primary).Base,
                    }), () => Pressed.Add(name),
                        label: name), id), top: top, start: 0));
                }
                var guard = Guard;
                var zone = day;
                row.Add(new DropZone(grid, day, Drop, Words)
                {
                    Group = group,
                    Step = new Size(0, HalfHour),
                    Label = day,
                    OnHovered = drop =>
                    {
                        Hovered.Add((zone, drop));
                        if (Lands) SetState(() => _landing = drop);
                    },
                    Accepts = guard is null ? null : drop =>
                    {
                        Asked++;
                        return guard(drop);
                    },
                    Describes = Describes ? drop => $"{drop.To} {drop.Position.Y}" : null,
                });
            }
            return row;
        }

        private void Drop(ZoneDrop drop)
        {
            Dropped.Add(drop);
            SetState(() => Events[drop.Item] = (drop.To, drop.Position.Y));
        }
    }

    private static (PhotonHost Host, Week Week) Open(Week? week = null)
    {
        week ??= new Week();
        var host = new PhotonHost(week, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, week);
    }

    private static Rect ZoneAt(PhotonHost host, string id) =>
        Walk(host.LastFrame!.Root).First(n => n.Source is DropZone { } zone && zone.Id == id).Bounds;

    private static Rect EventAt(PhotonHost host, string id) =>
        Walk(host.LastFrame!.Root).First(n => n.Source is DragItem { } item && item.Id == id).Bounds;

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    /// <summary>Presses the dentist 10 in and 12 down, and carries it to each point of <paramref name="path"/>, each a
    /// distance from Monday's top-left.</summary>
    private static void Carry(PhotonHost host, (float X, float Y)[] path, bool release = true)
    {
        var dentist = EventAt(host, "dentist");
        var monday = ZoneAt(host, "mon");
        host.PressDown(dentist.X + 10, dentist.Y + 12);
        var time = 32f;
        foreach (var (x, y) in path)
        {
            host.PointerMove(monday.X + x, monday.Y + y);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }
        if (release) host.PressUp(monday.X + path[^1].X, monday.Y + path[^1].Y);
    }

    [Fact]
    public void AMouse_MovesAnEventLaterTheSameDay_ItsTopWhereItsTopWasCarried_SnappedToTheHalfHour()
    {
        var (host, week) = Open();

        // Pressed 12 below its top, carried until the pointer is 110 down: its top at 98, the nearest step 96.
        Carry(host, [(10, 66), (10, 110)]);

        week.Dropped.Should().ContainSingle().Which.Should().Be(new ZoneDrop("dentist", "mon", "mon", new Point(0, 96))
        {
            Pointer = new Point(10, 110),
        });
        week.Pressed.Should().BeEmpty("a press that carried the event does not press it");
        week.Hovered[^1].Should().Be(("mon", (ZoneDrop?)null), "the zone it lands in hears it left as it drops");
    }

    /// <summary>One event is carried at a time (#3223): a pen that presses another while the mouse carries one presses it,
    /// and the mouse's goes on to where it is dropped.</summary>
    [Fact]
    public void ASecondPointer_CarriesNothingWhileAnotherCarriesAnEvent()
    {
        var week = new Week();
        week.Events["lunch"] = ("tue", 144);
        var (host, _) = Open(week);
        var lunch = EventAt(host, "lunch");

        Carry(host, [(10, 66)], release: false);
        host.PressDown(lunch.X + 10, lunch.Y + 12, kind: PointerKind.Stylus, pointer: 12);
        host.PointerMove(lunch.X + 10, lunch.Y + 40, PointerKind.Stylus, pointer: 12);
        host.PressUp(lunch.X + 10, lunch.Y + 40, PointerKind.Stylus, pointer: 12);
        var monday = ZoneAt(host, "mon");
        host.PointerMove(monday.X + 10, monday.Y + 110);
        host.PressUp(monday.X + 10, monday.Y + 110);

        week.Dropped.Should().ContainSingle().Which.Item.Should().Be("dentist");
        week.Pressed.Should().Equal("lunch");
    }

    [Fact]
    public void AMouse_MovesAnEventToAnotherDayOfItsGroup_AndAZoneOfAnotherGroupTakesNothing()
    {
        var (host, week) = Open();

        Carry(host, [(20, 66), (350, 110)]);
        week.Dropped.Should().BeEmpty("the fourth zone is of another group");

        host.RenderFrame(new DisplayListBuilder(), 200);
        Carry(host, [(20, 66), (150, 110)]);
        week.Dropped.Should().ContainSingle().Which.Should().Be(new ZoneDrop("dentist", "mon", "tue", new Point(0, 96))
        {
            Pointer = new Point(50, 110),
        });
    }

    [Fact]
    public void APlace_IsReportedEachTimeItsStepChanges_AndNotOnEveryPixel()
    {
        var (host, week) = Open();

        Carry(host, [(10, 66), (10, 110), (10, 112), (10, 115)], release: false);

        week.Hovered.Where(h => h.Drop is not null).Select(h => h.Drop!.Position.Y).Should().Equal(48, 96);
    }

    [Fact]
    public void APlace_IsKeptInsideItsZone_AtItsFarEdge()
    {
        var (host, week) = Open();

        Carry(host, [(10, 66), (10, 479)]);

        week.Dropped.Should().ContainSingle().Which.Position.Y.Should().Be(432);
    }

    [Fact]
    public void AnEventHeldAtItsDaysEdge_IsAskedAboutAndReportedAgain_AtEachStepItsPointerGoesOn()
    {
        var (host, week) = Open(new Week { Guard = _ => true });

        // Its top held at 432, the last half hour that fits, from the pointer at 444: a step further is another place.
        Carry(host, [(10, 66), (10, 444), (10, 446), (10, 470), (60, 471)], release: false);

        week.Hovered.Where(h => h.Drop is not null).Select(h => (h.Drop!.Position.Y, h.Drop.Pointer.Y)).Should()
            .Equal([(48, 60), (432, 444), (432, 470)], "the event stands where it stood, and its pointer is told");
        week.Asked.Should().Be(3, "once per half hour, and not again for a pointer that goes across the day");
    }

    /// <summary>A board 800 high with no steps, and a card 420 high on it.</summary>
    private sealed class Board : StatefulComponent
    {
        public List<ZoneDrop> Hovered { get; } = [];
        public List<ZoneDrop> Asked { get; } = [];
        public List<ZoneDrop> Dropped { get; } = [];

        public override VisualNode Build(ComponentContext context)
        {
            var card = new DragItem(
                new Box(new BoxStyle { Width = 200, Height = 420, Background = context.Theme.Surface }), "card");
            var held = new Stack { Width = 400, Height = 800 };
            held.Add(new Positioned(card, top: 0, start: 0));
            return new DropZone(held, "board", Dropped.Add)
            {
                Accepts = drop =>
                {
                    Asked.Add(drop);
                    return drop.Pointer.Y < 700;
                },
                OnHovered = drop =>
                {
                    if (drop is not null) Hovered.Add(drop);
                },
            };
        }
    }

    [Fact]
    public void ATallCardHeldAtItsBoardsEdge_IsStillAskedAbout_WhereItsPointerWent()
    {
        var board = new Board();
        var host = new PhotonHost(board, PhotonTheme.Instance, TestSettings.Light, 500, 900);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.PressDown(20, 20);
        foreach (var y in new[] { 40f, 400f, 520f, 640f }) host.PointerMove(20, y);

        board.Hovered[^1].Should().Be(new ZoneDrop("card", "board", "board", new Point(0, 380)) { Pointer = new Point(20, 640) },
            "the card is held at 380, the last place it fits, and its pointer went on to 640");

        host.PointerMove(20, 720);
        host.PressUp(20, 720);
        board.Asked[^1].Pointer.Y.Should().Be(720);
        board.Dropped.Should().BeEmpty("the board refuses what is let go below 700");
    }

    [Fact]
    public void TheZonesGuard_IsAskedOncePerPlace_AndARefusedPlaceIsNeitherReportedNorDroppedOn()
    {
        var (host, week) = Open(new Week { Guard = drop => drop.To != "wed" });

        Carry(host, [(10, 66), (150, 110), (152, 112), (250, 110)]);

        week.Hovered.Where(h => h.Drop is not null).Select(h => h.Zone).Should().NotContain("wed");
        week.Dropped.Should().BeEmpty();
        week.Asked.Should().Be(3, "Monday at 48, Tuesday at 96 once for two moves, and Wednesday at 96");
    }

    [Fact]
    public void APressThatDoesNotTravel_StillPressesTheEvent()
    {
        var (host, week) = Open();
        var dentist = EventAt(host, "dentist");

        host.PressDown(dentist.X + 10, dentist.Y + 12);
        host.PointerMove(dentist.X + 10 + SortPlacement.PickUpTravel - 1, dentist.Y + 12);
        host.PressUp(dentist.X + 10 + SortPlacement.PickUpTravel - 1, dentist.Y + 12);

        week.Pressed.Should().Equal("dentist");
        week.Hovered.Should().BeEmpty();
        week.Dropped.Should().BeEmpty();
    }

    [Fact]
    public void Escape_PutsTheEventBack()
    {
        var (host, week) = Open();

        Carry(host, [(10, 66), (10, 110)], release: false);
        host.KeyDown("Escape").Should().BeTrue();
        host.PressUp(10, 110);

        week.Dropped.Should().BeEmpty();
        week.Hovered[^1].Drop.Should().BeNull();
    }

    [Fact]
    public void AFinger_PicksTheEventUpOnlyOnceItHeldStill_AndOneThatTravelsFirstIsAScroll()
    {
        var (host, week) = Open();
        var dentist = EventAt(host, "dentist");
        var monday = ZoneAt(host, "mon");

        host.PressDown(dentist.X + 10, dentist.Y + 12, kind: PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 100);
        host.PointerMove(dentist.X + 10, dentist.Y + 52, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 100 + SortPlacement.HoldMs + 50);
        host.PressUp(dentist.X + 10, dentist.Y + 52, PointerKind.Touch);
        week.Hovered.Should().BeEmpty("a finger that travelled first was scrolling");

        host.PressDown(dentist.X + 10, dentist.Y + 12, kind: PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 1000);
        host.IsFrameDue(1000 + SortPlacement.HoldMs).Should().BeTrue("the hold is due a frame of its own");
        week.Hovered.Should().BeEmpty("the hold is not long enough yet");
        host.RenderFrame(new DisplayListBuilder(), 1000 + SortPlacement.HoldMs);
        week.Hovered.Should().ContainSingle().Which.Drop!.Position.Y.Should().Be(48);
        host.PointerMove(monday.X + 150, monday.Y + 110, PointerKind.Touch);
        host.PressUp(monday.X + 150, monday.Y + 110, PointerKind.Touch);

        week.Dropped.Should().ContainSingle().Which.To.Should().Be("tue");
    }

    // ---- the keyboard ---------------------------------------------------------------------------------------------

    /// <summary>The SDK's English words, as <c>UI.DropZone</c> gives them.</summary>
    private static readonly ZoneAnnouncements English = new(
        "Press Space to pick it up, the arrow keys to move it, and Enter to drop it.",
        "Picked up {0}, {1}.", "{0}, {1}.", "{0} cannot go to {1}.", "Dropped {0}, {1}.", "Put {0} back where it was.");

    /// <summary>A key, then a frame a second and a little after the last, past the live region's quiet window, and what
    /// the host has to say since.</summary>
    private static string Step(PhotonHost host, string key, ref float time)
    {
        host.KeyDown(key).Should().BeTrue();
        time += 1100;
        host.RenderFrame(new DisplayListBuilder(), time);
        return string.Join(" | ", host.TakeAnnouncements().Select(said => said.Text));
    }

    [Fact]
    public void TheKeyboard_MovesTheFocusedEventByTheSteps_AndToTheNextDay_SayingEachStepInTheAppsWords()
    {
        var (host, week) = Open(new Week { Words = English });
        host.KeyDown("Tab").Should().BeTrue();
        var time = 32f;
        host.RenderFrame(new DisplayListBuilder(), time);

        Step(host, " ", ref time).Should().Be("Picked up dentist, mon 48.");
        week.Hovered[^1].Should().Be(("mon", new ZoneDrop("dentist", "mon", "mon", new Point(0, 48)) { Pointer = new Point(50, 72) }));
        Step(host, "ArrowDown", ref time).Should().Be("dentist, mon 72.");
        Step(host, "ArrowRight", ref time).Should().Be("dentist, tue 72.");
        Step(host, "Enter", ref time).Should().Be("Dropped dentist, tue 72.");

        week.Dropped.Should().ContainSingle().Which.Should().Be(new ZoneDrop("dentist", "mon", "tue", new Point(0, 72))
        {
            Pointer = new Point(50, 96),
        });
        week.Pressed.Should().BeEmpty("the keys that carried the event pressed nothing");
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        host.KeyDown(" ").Should().BeTrue("the focus followed the event, so Space picks it up again");
        week.Hovered[^1].Should().Be(("tue", new ZoneDrop("dentist", "tue", "tue", new Point(0, 72)) { Pointer = new Point(50, 96) }));
        host.KeyDown("Escape").Should().BeTrue();
        week.Hovered[^1].Drop.Should().BeNull();
    }

    [Fact]
    public void TheKeyboard_PassesOverARefusedDay_AndStaysSayingTheFirstRefusedPlaceWhenEveryOneIs()
    {
        var (host, week) = Open(new Week { Words = English, Guard = drop => drop.To != "tue" });
        host.KeyDown("Tab");
        var time = 32f;
        host.RenderFrame(new DisplayListBuilder(), time);
        Step(host, " ", ref time);
        Step(host, "ArrowRight", ref time).Should().Be("dentist, wed 48.");
        host.KeyDown("Escape");

        var (closed, shut) = Open(new Week { Words = English, Guard = drop => drop.To == "mon" });
        closed.KeyDown("Tab");
        time = 32f;
        closed.RenderFrame(new DisplayListBuilder(), time);
        Step(closed, " ", ref time);
        Step(closed, "ArrowRight", ref time).Should().Be("dentist cannot go to tue 48.");
        closed.KeyDown("Enter");
        shut.Dropped.Should().ContainSingle().Which.To.Should().Be("mon");
    }

    [Fact]
    public void AtAnEdge_TheKeyboardSaysWhereTheEventStands_NamingThePlaceByTheZoneWhenTheAppDescribesNone()
    {
        var (host, _) = Open(new Week { Words = English, Describes = false });
        host.KeyDown("Tab");
        var time = 32f;
        host.RenderFrame(new DisplayListBuilder(), time);

        Step(host, " ", ref time).Should().Be("Picked up dentist, mon.");
        Step(host, "ArrowLeft", ref time).Should().Be("dentist, mon.");
        Step(host, "Escape", ref time).Should().Be("Put dentist back where it was.");
    }

    /// <summary>The name of the stop the focus is on, as the bridges read it: the semantic node of the focused id.</summary>
    private static string? FocusedName(PhotonHost host) =>
        host.FocusedId is { } id ? host.Semantics().Where(node => node.Id == id).Select(node => node.Label).FirstOrDefault() : null;

    /// <summary>
    /// The carried event keeps the keyboard while it is carried, though the week builds it again, one place further
    /// along, at every place the zone reports (#2123), and Escape puts it back with the keyboard still on it.
    /// </summary>
    [Fact]
    public void TheCarriedEvent_KeepsTheKeyboard_WhileTheWeekBuildsItAgainAtEveryReport()
    {
        var week = new Week { Lands = true };
        week.Events["gym"] = ("mon", 192);
        var (host, _) = Open(week);
        host.KeyDown("Tab").Should().BeTrue();
        var time = 32f;
        host.RenderFrame(new DisplayListBuilder(), time);
        FocusedName(host).Should().Be("dentist");

        foreach (var key in new[] { " ", "ArrowDown", "ArrowDown", "Escape" })
        {
            host.KeyDown(key).Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            FocusedName(host).Should().Be("dentist", $"the carried event keeps the keyboard after {key}");
        }
    }

    /// <summary>Tab ends a carry the week builds again at every report, and goes on to the event after the carried one,
    /// as it does when nothing is carried (#2123).</summary>
    [Fact]
    public void Tab_EndsACarryTheWeekBuildsAgain_AndGoesOnFromTheCarriedEvent()
    {
        var week = new Week { Lands = true };
        week.Events["gym"] = ("mon", 192);
        var (host, _) = Open(week);
        host.KeyDown("Tab");
        var time = 32f;
        host.RenderFrame(new DisplayListBuilder(), time);
        host.KeyDown("Tab");
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        var after = FocusedName(host);
        after.Should().Be("gym", "with nothing carried, Tab goes from the dentist to the gym");
        host.KeyDown("Tab", KeyModifiers.Shift);
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        FocusedName(host).Should().Be("dentist");

        host.KeyDown(" ");
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        host.KeyDown("ArrowDown");
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        host.KeyDown("Tab").Should().BeTrue();
        var probe = $"right after Tab: {FocusedName(host) ?? "nothing"}";
        host.RenderFrame(new DisplayListBuilder(), time += 16);
        probe += $", one frame later: {FocusedName(host) ?? "nothing"}";
        host.RenderFrame(new DisplayListBuilder(), time += 16);

        FocusedName(host).Should().Be(after, $"Tab went on from the event it put back ({probe})");
    }

    [Fact]
    public void Tab_PutsTheEventBack_AndMovesTheFocusOn()
    {
        var (host, week) = Open();
        host.KeyDown("Tab");
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.KeyDown(" ");
        host.KeyDown("ArrowDown").Should().BeTrue();

        host.KeyDown("Tab").Should().BeTrue("Tab puts the event back and moves the focus on");

        week.Dropped.Should().BeEmpty();
        week.Hovered[^1].Drop.Should().BeNull();
    }

    /// <summary>One day shown at a time in one zone, whose id is the day's: an app that turns the page under a carried event.
    /// Its guard takes nothing on the second day. Or one list, in place of the zone.</summary>
    private sealed class Pager(bool list = false) : StatefulComponent
    {
        private int _day = 1;

        public List<string> Heard { get; } = [];

        public void Turn() => SetState(() => _day++);

        public override VisualNode Build(ComponentContext context)
        {
            var held = new Stack { Width = DayWidth, Height = DayHeight };
            var card = new Box(new BoxStyle { Width = DayWidth, Height = 48 });
            held.Add(new Positioned(list ? new SortableItem(card, "dentist") : new DragItem(card, "dentist"), top: 48, start: 0));
            if (list)
                return new Sortable(held, $"day{_day}", drop => Heard.Add($"dropped {drop.To}"))
                {
                    Group = "week", Accepts = drop => Asked(drop.To), OnHovered = drop => Hovered(drop?.To),
                };
            return new DropZone(held, $"day{_day}", drop => Heard.Add($"dropped {drop.To}"))
            {
                Group = "week",
                Step = new Size(0, HalfHour),
                Accepts = drop => Asked(drop.To),
                OnHovered = drop => Hovered(drop?.To),
            };
        }

        private bool Asked(string to)
        {
            Heard.Add($"asked {to}");
            return to != "day2";
        }

        private void Hovered(string? to) => Heard.Add(to is null ? "left" : $"hovered {to}");
    }

    /// <summary>A zone or a list given another id where it stands is another place, though the item is over the same step of
    /// it: its guard is asked, and a day that refuses the event is not handed it.</summary>
    [Theory]
    [InlineData(false, 1, new[] { "asked day2", "left" })]
    [InlineData(false, 2, new[] { "asked day3", "hovered day3", "left", "dropped day3" })]
    [InlineData(true, 1, new[] { "asked day2", "left" })]
    [InlineData(true, 2, new[] { "asked day3", "hovered day3", "left", "dropped day3" })]
    public void AHolderGivenAnotherId_IsAnotherPlace(bool list, int turns, string[] expected)
    {
        var pager = new Pager(list);
        var host = new PhotonHost(pager, PhotonTheme.Instance, TestSettings.Light, 600, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.PressDown(10, 66);
        host.PointerMove(10, 200);
        host.RenderFrame(new DisplayListBuilder(), 16);
        pager.Heard.Clear();
        for (var turn = 0; turn < turns; turn++) pager.Turn();
        host.RenderFrame(new DisplayListBuilder(), 32);

        host.PointerMove(11, 201);
        host.PressUp(11, 201);

        pager.Heard.Should().Equal(expected);
    }
}
