using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An anchored panel opens on the side of its anchor that has room for it, and one that fits on neither side is as tall as
/// the room of the larger one and scrolls what it holds, showing the row the keyboard is on (#2696). A list under a field
/// near the window's foot ran out of the window, where nothing reached its last options. The web's half is
/// <c>anchor-panels.spec.ts</c>, over the same rule (<see cref="PanelPlacement"/>).
/// </summary>
public class AnAnchoredPanelOpensWhereItHasRoomTests
{
    private const float Width = 360;
    private const float Height = 400;
    private const float Inset = Anchored.ViewportInset;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static PhotonHost Show(VisualNode page, float height = Height)
    {
        var host = new PhotonHost(page, Theme, TestSettings.Light, Width, height);
        Frames(host);
        return host;
    }

    /// <summary>What a frame moves is on screen in the next.</summary>
    private static void Frames(PhotonHost host, float at = 0)
    {
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder(), at + i * 16);
    }

    /// <summary>Draws from <paramref name="at"/> until what the wheel sent has arrived, and says when that is: a frame moves
    /// a glide by its own step, whatever the pause before it.</summary>
    private static float Glide(PhotonHost host, float at)
    {
        for (var frame = 0; frame < 3 || (frame < 300 && host.WantsFrame(at)); frame++, at += 16)
        {
            host.RenderFrame(new DisplayListBuilder(), at);
        }

        host.WantsFrame(at).Should().BeFalse("the glide ends");
        return at;
    }

    /// <summary>An anchor 200 by <paramref name="tall"/> whose top is <paramref name="top"/> down the window, with
    /// <paramref name="panel"/> open on it.</summary>
    private static VisualNode Hung(float top, VisualNode panel, AnchorPlacement placement = AnchorPlacement.BottomStart,
        float tall = 40, Point? at = null) =>
        new Column(gap: 0)
        {
            new Box(new BoxStyle { Height = top }),
            new Anchored(new Box(new BoxStyle { Width = 200, Height = tall }), panel, placement, at, gap: 4, open: true,
                onDismiss: () => { }),
        };

    private static Box Solid(float height, VisualNode? child = null) =>
        new(new BoxStyle { Width = 200, Height = height, Background = Theme.Surface }, child);

    /// <summary><paramref name="count"/> rows of 40, each saying when it is pressed.</summary>
    private static Column Rows(int count, List<int> pressed, SizeValue? width = null)
    {
        var rows = new Column(gap: 0) { Width = width ?? SizeValue.Fill };
        for (var i = 0; i < count; i++)
        {
            var row = i;
            rows.Add(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }), () => pressed.Add(row),
                label: $"Row {row}", role: PressableRole.MenuItem, canRequestFocus: false));
        }
        return rows;
    }

    /// <summary>The box the panel shows in, which is where it takes a press.</summary>
    private static Rect Shown(PhotonHost host) => host.LastFrame!.PanelLayers.Single().Bounds;

    private static void Press(PhotonHost host, float x, float y)
    {
        host.PressDown(x, y);
        host.PressUp(x, y);
    }

    [Theory]
    [InlineData(100f, AnchorPlacement.BottomStart, 144f, "under the anchor, where its placement names and it fits")]
    [InlineData(300f, AnchorPlacement.BottomStart, 176f, "over the anchor: 48 are left under it, for 120")]
    [InlineData(300f, AnchorPlacement.TopStart, 176f, "over the anchor, where its placement names and it fits")]
    [InlineData(60f, AnchorPlacement.TopStart, 104f, "under the anchor: 48 are left over it, for 120")]
    [InlineData(60f, AnchorPlacement.TopCenter, 104f, "a hint too")]
    [InlineData(300f, AnchorPlacement.BottomEnd, 176f, "whichever end it hangs from")]
    public void APanel_OpensOnTheSideThatHasRoom(float anchorTop, AnchorPlacement placement, float expected, string why)
    {
        var shown = Shown(Show(Hung(anchorTop, Solid(120), placement)));

        shown.Y.Should().Be(expected, why);
        shown.Height.Should().Be(120, "it fits there, so nothing cuts it");
    }

    /// <summary>A menu opened by a request over its target hangs from the pointer: it opens over it near the foot.</summary>
    [Theory]
    [InlineData(100f, 104f)]
    [InlineData(330f, 206f)]
    public void AMenuAtThePointer_OpensOverIt_WhereNothingFitsUnder(float pointer, float expected) =>
        Shown(Show(Hung(0, Solid(120), tall: Height, at: new Point(20, pointer)))).Y.Should().Be(expected);

    /// <summary>A list hung at the foot of a field by a point of it, as a formula's is, opens over the whole field.</summary>
    [Fact]
    public void AListAtTheFootOfAField_OpensOverTheWholeField() =>
        Shown(Show(Hung(300, Solid(120), at: new Point(20, 40)))).Bottom.Should().Be(296, "the field is typed in: it stays in sight");

    [Fact]
    public void AListLongerThanBothSides_TakesTheLargerOne_AndScrollsToItsLastRow()
    {
        var pressed = new List<int>();
        var host = Show(Hung(120, new Box(new BoxStyle { Width = 200, Border = new Border(1, Theme.Border) }, Rows(12, pressed))));

        var shown = Shown(host);
        shown.Y.Should().Be(164, "228 are left under the anchor, and 108 over it");
        shown.Bottom.Should().Be(Height - Inset);

        Press(host, 20, Height - 4);
        pressed.Should().BeEmpty("a row past the panel's foot is drawn nowhere, so nothing presses it");

        host.ScrollBy(100, 300, 0, 1000).Should().BeTrue("the wheel scrolls what the panel holds");
        Glide(host, 1000);
        Shown(host).Should().Be(shown, "the panel stays where it is, and its rows move");
        Press(host, 20, shown.Bottom - 10);
        pressed.Should().Equal(11);
    }

    /// <summary>What scrolls is cut inside the border that takes room, and at the box's edge by one drawn over it, as
    /// CSS's outline is (#712).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RowsThatScroll_AreCutInsideABorder_ThatTakesRoom(bool overlay)
    {
        var pressed = new List<int>();
        var style = new BoxStyle { Width = 200, Border = new Border(6, Theme.Border) { Overlay = overlay } };
        var host = Show(Hung(120, new Box(style, Rows(12, pressed))));
        host.ScrollBy(100, 300, 0, 20);
        Glide(host, 1000);

        Press(host, 20, Shown(host).Y + 3);

        pressed.Should().HaveCount(overlay ? 1 : 0, "the first 6 are the border's where it takes room, and a row's where it takes none");
    }

    /// <summary>A panel that draws no box of its own is cut and scrolls whole.</summary>
    [Fact]
    public void APanelWithNoBoxOfItsOwn_ScrollsToo()
    {
        var pressed = new List<int>();
        var host = Show(Hung(120, Rows(12, pressed, SizeValue.Fixed(200))));

        Shown(host).Bottom.Should().Be(Height - Inset);
        host.ScrollBy(100, 300, 0, 1000);
        Glide(host, 1000);
        Press(host, 20, Height - Inset - 10);
        pressed.Should().Equal(11);
    }

    /// <summary>An anchor that takes more of the window than either side leaves would press the panel into a strip.</summary>
    [Theory]
    [InlineData(AnchorPlacement.BottomStart, 192f)]
    [InlineData(AnchorPlacement.TopStart, 8f)]
    public void APanelWithNoSideToTake_StandsOverItsAnchor(AnchorPlacement placement, float expected)
    {
        var shown = Shown(Show(Hung(40, Solid(200), placement, tall: 320)));

        shown.Height.Should().Be(200);
        shown.Y.Should().Be(expected, "against the edge on the side it names, with the whole window to stand in");
    }

    /// <summary>A person who cannot point reads the rest of a panel cut to its room with the keys, as they do any scroll
    /// view nothing inside of which takes the keyboard (#2433).</summary>
    [Fact]
    public void APanelOfTextAlone_CutToItsRoom_IsScrolledByTheKeyboard()
    {
        var host = Show(Hung(120, Solid(600)));
        var frame = host.LastFrame!;

        var region = frame.ScrollRegions.Single();
        region.MaxOffset.Should().Be(600 - 228);
        frame.FocusStops.Should().ContainSingle(stop => stop.Scroller != null);
        Show(Hung(120, Solid(200))).LastFrame!.FocusStops.Should().NotContain(stop => stop.Scroller != null,
            "one that fits scrolls nothing");
    }

    /// <summary>Tab goes through what a cut panel holds, and each control it reaches is whole in the panel's room, both
    /// ways and after the wheel took the panel somewhere else.</summary>
    [Fact]
    public void TabInACutPanel_BringsEachControlIntoItsRoom()
    {
        const int count = 14;
        const float reach = 4; // a button of 40 answers a finger 4 past each side it draws
        var buttons = new Column(gap: 8);
        for (var index = 0; index < count; index++) buttons.Add(new Button($"Button {index}", onPressed: () => { }));
        var host = Show(Hung(20, Solid(count * 48, buttons)));
        var at = 100f;
        var seen = new HashSet<int>();

        void Reach(Action move)
        {
            move();
            Frames(host, at += 500);
            var stop = host.LastFrame!.FocusStops.Single(stop => stop.Id == host.FocusedId);
            if (stop.Bounds.Width == Width) return; // what takes the press outside the panel, over the whole window
            seen.Add(stop.Id);
            stop.Bounds.Y.Should().BeGreaterThanOrEqualTo(Shown(host).Y - reach);
            stop.Bounds.Bottom.Should().BeLessThanOrEqualTo(Shown(host).Bottom + reach);
        }

        Shown(host).Height.Should().BeLessThan(count * 40, "the window has no room for all of them");
        for (var press = 0; press <= count; press++) Reach(() => host.FocusNext());
        for (var press = 0; press <= count; press++) Reach(() => host.FocusPrevious());
        host.ScrollBy(60, 200, 0, -5000).Should().BeTrue("the last control has the focus, at the panel's end");
        at = Glide(host, at + 500);
        Reach(() => host.FocusPrevious());
        seen.Should().HaveCount(count);
    }

    /// <summary>What the panel holds keeps its state when the window leaves it less room: it is the same panel.</summary>
    [Fact]
    public void APanelTheWindowCuts_KeepsWhatItHolds()
    {
        var host = Show(Hung(20, Solid(300, new TextInput("", _ => { }, "Name"))));
        var field = host.LastFrame!.TextRegions.Single().Element;

        host.Resize(Width, 200);
        Frames(host, 100);

        Shown(host).Bottom.Should().Be(200 - Inset);
        host.LastFrame!.TextRegions.Single().Element.Should().BeSameAs(field);
    }

    private static string[] Countries => [.. Enumerable.Range(0, 30).Select(i => $"Country {i}")];

    private static PhotonHost OpenSelect(int selected, Action<int>? changed = null)
    {
        var host = Show(new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(16) },
            new Select(Countries, selected, changed ?? (_ => { }), title: "Country")));
        host.Activate(host.Semantics().Single(node => node.Expanded is not null).Id).Should().BeTrue();
        Frames(host, 100);
        return host;
    }

    private static Rect Row(PhotonHost host, int index) => PanelRow.Find(host.LastFrame!.OverlayRoots[^1], index)!.Bounds;

    [Fact]
    public void ALongSelect_OpensOnTheOptionPicked()
    {
        var host = OpenSelect(20);
        var (row, shown) = (Row(host, 20), Shown(host));

        row.Y.Should().BeGreaterThanOrEqualTo(shown.Y, "the option picked is in the room the list shows");
        row.Bottom.Should().BeLessThanOrEqualTo(shown.Bottom);
    }

    [Fact]
    public void TheArrows_BringTheRowTheyReachIntoView()
    {
        var picked = -1;
        var host = OpenSelect(0, index => picked = index);
        for (var press = 1; press < 30; press++)
        {
            host.KeyDown("ArrowDown").Should().BeTrue();
            Frames(host, 200 + press * 100);
            var (row, shown) = (Row(host, press), Shown(host));
            row.Y.Should().BeGreaterThanOrEqualTo(shown.Y, "row {0} is where the keyboard is", press);
            row.Bottom.Should().BeLessThanOrEqualTo(shown.Bottom, "row {0} is where the keyboard is", press);
        }

        host.KeyDown("Enter");
        picked.Should().Be(29);
    }

    /// <summary>The row the keyboard is on is shown once: a person who scrolls away from it stays where they went.</summary>
    [Fact]
    public void AListScrolledAwayFromItsRow_StaysThere()
    {
        var host = OpenSelect(0);
        host.ScrollBy(100, 300, 0, 5000).Should().BeTrue();
        var landed = Glide(host, 1000);
        var last = Row(host, 29);

        last.Bottom.Should().BeLessThanOrEqualTo(Shown(host).Bottom, "the wheel took the list to its end");
        Frames(host, landed + 1000);
        Row(host, 29).Should().Be(last);
    }
}
