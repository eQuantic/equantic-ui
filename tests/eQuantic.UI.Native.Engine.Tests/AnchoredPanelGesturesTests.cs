using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What lies under an open anchored panel takes no gesture that starts on the panel, and no hover over it (#2321). On the
/// web the panel is an element standing over the page, so a press, a long press, a secondary click, a drag and the
/// pointer over its padding reach the panel and nothing behind it. <see cref="AnchoredPanelPressTests"/> holds that for the
/// controls a press lands on; these cases hold it for the rest of what the host arms or tells under a point: a canvas, a
/// pointer listener, a gesture detector, a drag surface, a scroll's pan, a sortable item, a context target's long press
/// and its secondary click, a tap, and a hover.
/// </summary>
public class AnchoredPanelGesturesTests
{
    private sealed class Probe
    {
        public List<string> Heard { get; } = [];

        /// <summary>What a node that tells nothing as it goes is asked once the gesture is over: a table's offset.</summary>
        public List<Func<string?>> Settled { get; } = [];

        public void Settle()
        {
            foreach (var settled in Settled)
                if (settled() is { } heard) Heard.Add(heard);
        }
    }

    private sealed class File(string name) : PickedFile(name, "text/plain", 1)
    {
        public override ValueTask<byte[]> ReadAllBytesAsync(CancellationToken cancellationToken = default) => new([1]);
        public override ValueTask<string> ReadAllTextAsync(CancellationToken cancellationToken = default) => new("x");
    }

    private sealed class FixedWidthMeasurer : Framework.ITextMeasurer
    {
        public Framework.TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines) =>
            new(text.Length * 8f, style.LineHeight, style.LineHeight, [new Framework.MeasuredLine(text.Length * 8f, false)]);
    }

    /// <summary>A recognizer that writes down every event its detector routes to it.</summary>
    private sealed class Recorder(Probe probe) : GestureRecognizer
    {
        protected override void AddAllowedPointer(PointerEvent down) => probe.Heard.Add("detector down");
        protected override void HandleEvent(PointerEvent ev) => probe.Heard.Add($"detector {ev.Phase}");
        public override void AcceptGesture(int pointer) => probe.Heard.Add("detector accept");
        public override void RejectGesture(int pointer) { }
    }

    /// <summary>A box the page fills under the panel with.</summary>
    private static Box Filled(float width, float height) =>
        new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });

    public enum Kind { Canvas, Listener, Detector, Drag, Pan, Wheel, Table, Sortable, LongPress, SecondaryClick, Tap, Hover, Drop }

    /// <summary>The page's node of <paramref name="kind"/>, 400 by 300 under the anchor, which tells
    /// <paramref name="probe"/> whatever it hears.</summary>
    private static VisualNode Page(Kind kind, Probe probe) => kind switch
    {
        Kind.Canvas => new Canvas(_ => { }, 400, 300) { OnPointerDown = _ => probe.Heard.Add("canvas down") },
        Kind.Listener => new Listener(Filled(400, 300))
        {
            OnPointerDown = _ => probe.Heard.Add("listener down"),
            OnPointerUp = _ => probe.Heard.Add("listener up"),
            Behavior = HitTestBehavior.Opaque,
        },
        Kind.Detector => new RawGestureDetector(Filled(400, 300),
            [new GestureRecognizerFactoryWithHandlers<Recorder>(() => new Recorder(probe), _ => { })]),
        Kind.Drag => new Draggable(Filled(400, 300), offset => probe.Heard.Add($"drag released at {offset}"))
        {
            Axis = DragAxis.Vertical,
            Min = -200,
            Max = 200,
        },
        Kind.Pan or Kind.Wheel => Scroller(probe),
        Kind.Table => Table(probe),
        Kind.Drop => new DropTarget(Filled(400, 300), files => probe.Heard.Add($"dropped {files.Count}")),
        Kind.Sortable => SortableList(probe),
        Kind.LongPress or Kind.SecondaryClick => new ContextTarget(Filled(400, 300), request => probe.Heard.Add("menu asked")),
        Kind.Tap => new Pressable(Filled(400, 300), () => probe.Heard.Add("tapped")),
        _ => new Hoverable(Filled(400, 300), over => probe.Heard.Add(over ? "hover in" : "hover out")),
    };

    private static VisualNode Scroller(Probe probe)
    {
        var rows = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < 20; i++) rows.Add(Filled(400, 60));
        return new Box(new BoxStyle { Width = 400, Height = 300 },
            new ScrollView(rows) { Height = SizeValue.Fill, OnScrolled = offset =>
            {
                if (offset != 0) probe.Heard.Add($"scrolled to {offset}");
            } });
    }

    /// <summary>A table of a hundred rows, which a finger pans: it tells nothing as it goes, so its offset is asked
    /// once the gesture is over.</summary>
    private static VisualNode Table(Probe probe)
    {
        var scroll = new TableScroll();
        probe.Settled.Add(() => scroll.Offset.Down != 0 ? $"table panned to {scroll.Offset.Down}" : null);
        return new Box(new BoxStyle { Width = 400, Height = 300 },
            new TableViewport(new UniformTableSpans(100, 40), new UniformTableSpans(4, 100), scroll)
            {
                Role = TableRole.Table,
                Cells = { new TableViewCell(0, 0, Filled(100, 40)) },
            });
    }

    private static VisualNode SortableList(Probe probe)
    {
        var items = new Column(gap: 0) { Width = SizeValue.Fill };
        foreach (var id in new[] { "a", "b", "c", "d", "e" }) items.Add(new SortableItem(Filled(400, 60), id));
        return new Sortable(items, "list", drop => probe.Heard.Add($"dropped {drop.Item}"));
    }

    /// <summary>A page whose node of <paramref name="kind"/> stands below an anchor, and an open panel hung under the anchor,
    /// over it: a box 260 wide, 16dp of padding around a short text, filled or <paramref name="clear"/>. A panel takes the
    /// press and the pointer over its whole box either way, as the web's element does.</summary>
    private static PhotonHost Open(Kind kind, Probe probe, bool clear = false)
    {
        var root = new Column(gap: 0) { Width = SizeValue.Fill };
        var panel = new Box(new BoxStyle
            {
                Width = 260,
                Padding = EdgeInsets.All(16),
                Background = clear ? null : PhotonTheme.Instance.Surface,
            },
            new Text("only text", TypeRole.Label));
        root.Add(new Anchored(new Box(new BoxStyle { Width = 100, Height = 40 }), panel, open: true));
        root.Add(Page(kind, probe));
        return Realized(root);
    }

    /// <summary>A host over <paramref name="root"/>, two frames in.</summary>
    private static PhotonHost Realized(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 500, new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    /// <summary>Inside the panel's box, right of its text: no control of the panel, over the page's node, which starts
    /// under the anchor, 40dp down.</summary>
    private static readonly Point OnThePanel = new(200, 52);

    private static void Frame(PhotonHost host, float ms) => host.RenderFrame(new DisplayListBuilder(), ms);

    /// <summary>The gesture <paramref name="kind"/> asks for, started at <paramref name="at"/>.</summary>
    private static void Drive(PhotonHost host, Kind kind, Point at)
    {
        switch (kind)
        {
            case Kind.Drag or Kind.Pan or Kind.Table or Kind.Sortable:
                // A finger drags and pans; a mouse carries a sortable item, which a finger picks up only after a hold.
                var device = kind == Kind.Sortable ? PointerKind.Mouse : PointerKind.Touch;
                host.PressDown(at.X, at.Y, kind: device);
                Frame(host, 32);
                for (var step = 1; step <= 8; step++)
                {
                    host.PointerMove(at.X, at.Y + (kind is Kind.Pan or Kind.Table ? -20 : 20) * step, device);
                    Frame(host, 32 + 16 * step);
                }
                host.PressUp(at.X, at.Y + (kind is Kind.Pan or Kind.Table ? -160 : 160));
                Frame(host, 200);
                Frame(host, 600);
                break;
            case Kind.LongPress:
                host.PressDown(at.X, at.Y, kind: PointerKind.Touch);
                Frame(host, 100);
                Frame(host, 100 + ContextTarget.HoldMs + 20);
                host.PressUp(at.X, at.Y);
                Frame(host, 100 + ContextTarget.HoldMs + 40);
                break;
            case Kind.SecondaryClick:
                host.ContextRequest(at.X, at.Y);
                Frame(host, 32);
                break;
            case Kind.Tap:
                host.Tap(at.X, at.Y);
                Frame(host, 32);
                break;
            case Kind.Hover:
                host.PointerMove(at.X, at.Y, PointerKind.Mouse);
                Frame(host, 32);
                break;
            case Kind.Wheel:
                host.ScrollBy(at.X, at.Y, 0, 120);
                Frame(host, 32);
                Frame(host, 600);
                break;
            case Kind.Drop:
                host.DropFiles(at, [new File("a.txt")]);
                Frame(host, 32);
                break;
            default:
                host.PressDown(at.X, at.Y);
                Frame(host, 32);
                host.PressUp(at.X, at.Y);
                Frame(host, 48);
                break;
        }
    }

    public static TheoryData<Kind, bool> Kinds()
    {
        var kinds = new TheoryData<Kind, bool>();
        foreach (var kind in Enum.GetValues<Kind>())
        {
            kinds.Add(kind, false);
            kinds.Add(kind, true);
        }
        return kinds;
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void AGestureThatStartsOnThePanel_IsNotThePagesUnderIt(Kind kind, bool clear)
    {
        // The page takes the gesture where no panel stands: the same gesture, below the panel's box.
        // A sortable's second item, which moving down carries past the third; for the rest, the page's middle.
        var bare = new Probe();
        Drive(Open(kind, bare, clear), kind, new Point(200, kind == Kind.Sortable ? 130 : 300));
        bare.Settle();
        bare.Heard.Should().NotBeEmpty($"the page's {kind} takes the gesture where the panel does not stand over it");

        var probe = new Probe();
        var host = Open(kind, probe, clear);

        Drive(host, kind, OnThePanel);
        probe.Settle();

        probe.Heard.Should().BeEmpty($"the gesture starts on the panel, which stands over the page's {kind}");
    }

    /// <summary>
    /// A listener around the anchor the panel hangs from, as the web's lowering nests the panel inside the anchor's
    /// wrapper: the panel is a layer over the page, as Flutter's overlay child is outside the hit path of the widgets
    /// around its portal, so the listener hears the page and nothing on the panel, on both targets (#2321).
    /// </summary>
    [Fact]
    public void AListenerAroundTheAnchor_HearsThePage_AndNothingOnThePanel()
    {
        var probe = new Probe();
        var root = new Column(gap: 0) { Width = SizeValue.Fill };
        var panel = new Box(new BoxStyle { Width = 260, Padding = EdgeInsets.All(16) },
            new Text("only text", TypeRole.Label));
        root.Add(new Anchored(new Box(new BoxStyle { Width = 100, Height = 40 }), panel, open: true));
        root.Add(Filled(400, 300));
        var host = Realized(new Listener(root) { OnPointerDown = _ => probe.Heard.Add("around down") });

        Drive(host, Kind.Listener, new Point(200, 300));
        probe.Heard.Should().Equal(["around down"], "below the panel, the page the listener wraps takes the press");

        probe.Heard.Clear();
        Drive(host, Kind.Listener, OnThePanel);
        probe.Heard.Should().BeEmpty("the panel is a layer over the page, outside the listener around its anchor");
    }
}
