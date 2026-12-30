using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What takes a carried item is what a press at the same point would reach (#2834): a zone or a sortable list under something
/// that draws or answers there takes nothing, and what it holds itself never covers it. The browser's
/// <c>dom/what-stands-over.spec.ts</c> asks the same of the web, over the same boxes.
/// </summary>
public class WhatStandsOverADropZoneTests
{
    public enum Holder { Zone, List }

    private sealed class File(string name) : PickedFile(name, "text/plain", 1)
    {
        public override ValueTask<byte[]> ReadAllBytesAsync(CancellationToken cancellationToken = default) => new([1]);
        public override ValueTask<string> ReadAllTextAsync(CancellationToken cancellationToken = default) => new("x");
    }

    /// <summary>What stands over the holder's lower part, from 200 down and 100 across, 200 by 100.</summary>
    public enum Over
    {
        Nothing, ABox, ABoxThatDrawsNothing, AButtonThatDrawsNothing, AnAnchoredPanel, AHolderOfAnotherGroup, AHolderThatIsOff,
        AnOpaqueListener, AFadeOverNothing, AnArrivalOfNothing, AnItemOfAnotherGroup, AnItemThatIsOff, ItsOwnItem, ItsOwnBox, ItsOwnListener, ItsOwnPanel, ItsOwnDialog, ItsOwnHolderOfAnotherGroup,
    }

    /// <summary>A holder 400 by 400 with an item 100 by 48 at its top, and <paramref name="over"/> on it.</summary>
    private sealed class Page(Holder holder, Over over) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        private static Box Filled(float width, float height) =>
            new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });

        private static Positioned Lower(VisualNode node) => new(node, top: 200, start: 100);

        /// <summary>An open panel of 200 by 100 that draws nothing of its own.</summary>
        private static Anchored Panel() => new(new Box(new BoxStyle { Width = 200, Height = 1 }),
            new Box(new BoxStyle { Width = 200, Height = 100 }), AnchorPlacement.BottomStart, gap: 0, open: true);

        /// <summary>A layer over the page which draws in the same place, laid out against the window.</summary>
        private static Overlay Dialog()
        {
            var layer = new Stack();
            layer.Add(Lower(Filled(200, 100)));
            return new Overlay(layer, modal: false);
        }

        private VisualNode Holding(VisualNode child, string id, string group, bool enabled = true) => holder == Holder.Zone
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}"))
            {
                Group = group,
                Enabled = enabled,
                OnHovered = drop => Heard.Add(drop is null ? $"{id} left" : $"{id} hovered"),
            }
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}"))
            {
                Group = group,
                Enabled = enabled,
                OnHovered = drop => Heard.Add(drop is null ? $"{id} left" : $"{id} hovered"),
            };

        public override VisualNode Build(ComponentContext context)
        {
            VisualNode item = holder == Holder.Zone
                ? new DragItem(Filled(100, 48), "dentist")
                : new SortableItem(Filled(100, 48), "dentist");
            var held = new Stack { Width = 400, Height = 400 };
            held.Add(new Positioned(item, top: 0, start: 0));
            if (Within() is { } within) held.Add(Lower(within));
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(Holding(held, "page", "week"));
            if (On() is { } on) page.Add(Lower(on));
            return page;
        }

        private VisualNode? Within() => over switch
        {
            Over.ItsOwnBox => Filled(200, 100),
            Over.ItsOwnListener => new Listener(Filled(200, 100)),
            Over.ItsOwnPanel => Panel(),
            Over.ItsOwnDialog => Dialog(),
            Over.ItsOwnHolderOfAnotherGroup => Holding(Filled(200, 100), "inner", "else"),
            Over.ItsOwnItem => ItemOfNothing(),
            _ => null,
        };

        private VisualNode? On() => over switch
        {
            Over.ABox => Filled(200, 100),
            Over.ABoxThatDrawsNothing => new Box(new BoxStyle { Width = 200, Height = 100 }),
            Over.AButtonThatDrawsNothing => new Pressable(new Box(new BoxStyle { Width = 200, Height = 100 }), () => { }),
            Over.AnAnchoredPanel => Panel(),
            Over.AHolderOfAnotherGroup => Holding(Filled(200, 100), "other", "else"),
            Over.AHolderThatIsOff => Holding(new Box(new BoxStyle { Width = 200, Height = 100 }), "other", "week", enabled: false),
            Over.AnOpaqueListener => new Listener(new Box(new BoxStyle { Width = 200, Height = 100 }))
            {
                Behavior = HitTestBehavior.Opaque,
            },
            Over.AFadeOverNothing => new LoopMotion(new Box(new BoxStyle { Width = 200, Height = 100 }), LoopEffect.Fade, 1f, 0.4f, 1000),
            Over.AnArrivalOfNothing => new Presence(new Box(new BoxStyle { Width = 200, Height = 100 })),
            Over.AnItemOfAnotherGroup => Holding(ItemOfNothing(), "other", "else"),
            Over.AnItemThatIsOff => Holding(ItemOfNothing(enabled: false), "other", "else"),
            _ => null,
        };

        /// <summary>An item that draws nothing: a press on it picks it up all the same, unless it is off.</summary>
        private VisualNode ItemOfNothing(bool enabled = true)
        {
            var nothing = new Box(new BoxStyle { Width = 200, Height = 100 });
            return holder == Holder.Zone ? new DragItem(nothing, "gym") { Enabled = enabled } : new SortableItem(nothing, "gym") { Enabled = enabled };
        }
    }

    /// <summary>Carries the item by a mouse from its corner to (<paramref name="x"/>, <paramref name="y"/>), and lets it go
    /// there. What the page heard of it.</summary>
    private static List<string> Carry(Page page, float x, float y)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PointerMove(x, y);
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.PressUp(x, y);
        return page.Heard;
    }

    [Theory]
    [InlineData(Holder.Zone, Over.ABox)]
    [InlineData(Holder.Zone, Over.AButtonThatDrawsNothing)]
    [InlineData(Holder.Zone, Over.AnAnchoredPanel)]
    [InlineData(Holder.Zone, Over.AHolderOfAnotherGroup)]
    [InlineData(Holder.Zone, Over.AnOpaqueListener)]
    [InlineData(Holder.Zone, Over.AnItemOfAnotherGroup)]
    [InlineData(Holder.Zone, Over.ItsOwnPanel)]
    [InlineData(Holder.Zone, Over.ItsOwnDialog)]
    [InlineData(Holder.List, Over.ABox)]
    [InlineData(Holder.List, Over.AButtonThatDrawsNothing)]
    [InlineData(Holder.List, Over.AnAnchoredPanel)]
    [InlineData(Holder.List, Over.AHolderOfAnotherGroup)]
    [InlineData(Holder.List, Over.AnOpaqueListener)]
    [InlineData(Holder.List, Over.AnItemOfAnotherGroup)]
    [InlineData(Holder.List, Over.ItsOwnPanel)]
    [InlineData(Holder.List, Over.ItsOwnDialog)]
    public void WhatStandsOverIt_KeepsTheDropFromIt(Holder holder, Over over)
    {
        var heard = Carry(new Page(holder, over), 200, 250);

        heard.Should().NotContain(said => said.Contains("took"), "a press there does not reach it");
        heard[^1].Should().Be("page left", "the item is over it no longer once something stands between");
    }

    [Theory]
    [InlineData(Holder.Zone, Over.Nothing)]
    [InlineData(Holder.Zone, Over.ABoxThatDrawsNothing)]
    [InlineData(Holder.Zone, Over.AFadeOverNothing)]
    [InlineData(Holder.Zone, Over.AnArrivalOfNothing)]
    [InlineData(Holder.Zone, Over.ItsOwnBox)]
    [InlineData(Holder.Zone, Over.ItsOwnListener)]
    [InlineData(Holder.Zone, Over.ItsOwnHolderOfAnotherGroup)]
    [InlineData(Holder.Zone, Over.AHolderThatIsOff)]
    [InlineData(Holder.Zone, Over.ItsOwnItem)]
    [InlineData(Holder.Zone, Over.AnItemThatIsOff)]
    [InlineData(Holder.List, Over.Nothing)]
    [InlineData(Holder.List, Over.ABoxThatDrawsNothing)]
    [InlineData(Holder.List, Over.AFadeOverNothing)]
    [InlineData(Holder.List, Over.AnArrivalOfNothing)]
    [InlineData(Holder.List, Over.ItsOwnBox)]
    [InlineData(Holder.List, Over.ItsOwnListener)]
    [InlineData(Holder.List, Over.ItsOwnHolderOfAnotherGroup)]
    [InlineData(Holder.List, Over.AHolderThatIsOff)]
    [InlineData(Holder.List, Over.ItsOwnItem)]
    [InlineData(Holder.List, Over.AnItemThatIsOff)]
    public void WhatDrawsNothing_AndWhatItHolds_KeepNothingFromIt(Holder holder, Over over) =>
        Carry(new Page(holder, over), 200, 250)[^1].Should().Be("page took dentist");

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void BesideWhatStandsOverIt_ItStillTakesTheDrop(Holder holder) =>
        Carry(new Page(holder, Over.ABox), 50, 250)[^1].Should().Be("page took dentist");

    /// <summary>What stands in the holder, or over it, in the cases below.</summary>
    public enum Part
    {
        AFixedHeader, AFixedHeaderOfAComponent, AFixedHeaderOverIt, ATurnedCardOverIt, AnOpenPanelOfTheItem,
        AFixedHeaderOverACardBesideIt, AFixedHeaderAboveItsScrollView, AFixedHeaderUnderADialog,
    }

    /// <summary>A header of the whole width fixed to the window's top, which a component of the app's builds.</summary>
    private sealed class Header : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Fixed();

        public static Pinned Fixed() =>
            new(new Box(new BoxStyle { Width = 600, Height = 40, Background = PhotonTheme.Instance.Surface })) { Float = true };
    }

    /// <summary>A holder 400 by 400 with an item 100 by 48 a hundred down, and <paramref name="part"/>.</summary>
    private sealed class Holds(Holder holder, Part part) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        public override VisualNode Build(ComponentContext context)
        {
            VisualNode block = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
            if (part == Part.AnOpenPanelOfTheItem)
                block = new Anchored(block, new Box(new BoxStyle { Width = 200, Height = 100, Background = PhotonTheme.Instance.Surface }),
                    AnchorPlacement.BottomStart, gap: 0, open: true);
            var held = new Stack { Width = 400, Height = 400 };
            var scrolled = part == Part.AFixedHeaderAboveItsScrollView;
            held.Add(new Positioned(holder == Holder.Zone ? new DragItem(block, "dentist") : new SortableItem(block, "dentist"),
                top: scrolled ? 40 : 100, start: 0));
            if (part is Part.AFixedHeader or Part.AFixedHeaderOverACardBesideIt or Part.AFixedHeaderUnderADialog || scrolled)
                held.Add(Header.Fixed());
            if (part == Part.AFixedHeaderOfAComponent) held.Add(new Header());
            var page = new Stack { Width = 400, Height = 400 };
            VisualNode takes = holder == Holder.Zone
                ? new DropZone(held, "page", drop => Heard.Add($"page took {drop.Item}"))
                : new Sortable(held, "page", drop => Heard.Add($"page took {drop.Item}"));
            page.Add(scrolled
                ? new Positioned(new Box(new BoxStyle { Width = 400, Height = 300 }, new ScrollView(takes)), top: 60, start: 0)
                : takes);
            if (part == Part.AFixedHeaderOverACardBesideIt)
                return new Row { takes, new Box(new BoxStyle { Width = 200, Height = 80, Background = PhotonTheme.Instance.Surface }) };
            if (part == Part.AFixedHeaderUnderADialog)
                page.Add(new Overlay(new Box(new BoxStyle { Width = 400, Height = 300, Background = PhotonTheme.Instance.Surface }), modal: false));
            if (part == Part.AFixedHeaderOverIt) page.Add(Header.Fixed());
            if (part == Part.ATurnedCardOverIt)
                page.Add(new Positioned(new Box(new BoxStyle
                {
                    Width = 100, Height = 100, Background = PhotonTheme.Instance.Surface, Transform = Transform2D.Rotate(45),
                }), top: 200, start: 200));
            return page;
        }
    }

    /// <summary>
    /// A header fixed to the window is painted over the page and is still what holds it: an item let go on it is the
    /// holder's it is written in, whatever lies under the header there and however far it is from the holder's own box, and not
    /// the one's it only stands over; a dialog over the page keeps the item from both. A turned card covers what is under its shape and not
    /// what is under the empty corners of the box around it, and a panel the item itself opened goes with the item.
    /// </summary>
    [Theory]
    [InlineData(Holder.Zone, Part.AFixedHeader, 200f, 20f, true)]
    [InlineData(Holder.Zone, Part.AFixedHeaderOfAComponent, 200f, 20f, true)]
    [InlineData(Holder.Zone, Part.AFixedHeaderOverIt, 200f, 20f, false)]
    [InlineData(Holder.Zone, Part.AFixedHeaderOverACardBesideIt, 500f, 20f, true)]
    [InlineData(Holder.Zone, Part.AFixedHeaderOverACardBesideIt, 500f, 60f, false)]
    [InlineData(Holder.Zone, Part.AFixedHeaderAboveItsScrollView, 200f, 20f, true)]
    [InlineData(Holder.Zone, Part.AFixedHeaderAboveItsScrollView, 200f, 50f, false)]
    [InlineData(Holder.Zone, Part.AFixedHeaderUnderADialog, 200f, 20f, false)]
    [InlineData(Holder.Zone, Part.ATurnedCardOverIt, 205f, 205f, true)]
    [InlineData(Holder.Zone, Part.ATurnedCardOverIt, 250f, 190f, false)]
    [InlineData(Holder.Zone, Part.AnOpenPanelOfTheItem, 60f, 200f, true)]
    [InlineData(Holder.List, Part.AFixedHeader, 200f, 20f, true)]
    [InlineData(Holder.List, Part.AFixedHeaderOfAComponent, 200f, 20f, true)]
    [InlineData(Holder.List, Part.AFixedHeaderOverIt, 200f, 20f, false)]
    [InlineData(Holder.List, Part.AFixedHeaderOverACardBesideIt, 500f, 20f, true)]
    [InlineData(Holder.List, Part.AFixedHeaderOverACardBesideIt, 500f, 60f, false)]
    [InlineData(Holder.List, Part.AFixedHeaderAboveItsScrollView, 200f, 20f, true)]
    [InlineData(Holder.List, Part.AFixedHeaderAboveItsScrollView, 200f, 50f, false)]
    [InlineData(Holder.List, Part.AFixedHeaderUnderADialog, 200f, 20f, false)]
    [InlineData(Holder.List, Part.ATurnedCardOverIt, 205f, 205f, true)]
    [InlineData(Holder.List, Part.ATurnedCardOverIt, 250f, 190f, false)]
    [InlineData(Holder.List, Part.AnOpenPanelOfTheItem, 60f, 200f, true)]
    public void WhatIsPaintedElsewhere_IsStillOfWhatItIsWrittenIn_AndATurnedCardCoversItsShape(
        Holder holder, Part part, float x, float y, bool taken)
    {
        var page = new Holds(holder, part);
        var host = Settled(page);
        host.PressDown(10, 110);
        host.PointerMove(20, 120);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PointerMove(x, y);
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.PressUp(x, y);

        page.Heard.Should().Equal(taken ? ["page took dentist"] : Array.Empty<string>());
    }

    /// <summary>Two holders of a group, each with a header fixed to the window's top: the one drawn last is over the other.</summary>
    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void OfTwoFixedHeaders_TheOneOnTop_IsItsHolders(Holder holder)
    {
        var heard = new List<string>();
        VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => heard.Add($"{id} took {drop.Item}")) { Group = "week" }
            : new Sortable(child, id, drop => heard.Add($"{id} took {drop.Item}")) { Group = "week" };
        VisualNode Headed(string id, VisualNode? item)
        {
            var held = new Stack { Width = 200, Height = 400 };
            if (item is not null) held.Add(new Positioned(item, top: 100, start: 0));
            held.Add(Header.Fixed());
            return Holding(held, id);
        }
        var card = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
        var page = new Stack { Width = 400, Height = 400 };
        page.Add(new Positioned(Headed("first", holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist")), top: 0, start: 0));
        page.Add(new Positioned(Headed("second", null), top: 0, start: 200));
        var host = Settled(page);

        host.PressDown(10, 110);
        host.PointerMove(20, 120);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PointerMove(50, 20);
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.PressUp(50, 20);

        heard.Should().Equal("second took dentist");
    }

    /// <summary>A header fixed to the window is there where it draws: the drop goes through the rest of its bar, to the holder
    /// it lies over.</summary>
    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void TheEmptyPartOfAFixedHeader_LetsTheDropThrough(Holder holder)
    {
        var heard = new List<string>();
        VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => heard.Add($"{id} took {drop.Item}")) { Group = "week" }
            : new Sortable(child, id, drop => heard.Add($"{id} took {drop.Item}")) { Group = "week" };
        Box Filled(float width, float height) => new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });
        var card = Filled(100, 48);
        var bar = new Row { Filled(100, 40), new Box(new BoxStyle { Width = 500, Height = 40 }) };
        var held = new Column { new Pinned(bar) { Float = true } };
        held.Add(new Box(new BoxStyle { Width = 200, Height = 100 }));
        held.Add(holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist"));
        var second = Holding(new Box(new BoxStyle { Width = 200, Height = 400 }), "second");
        var host = Settled(new Row(cross: CrossAlign.Start) { Holding(held, "first"), second });
        var time = 16;
        void Carry(float x)
        {
            host.PressDown(10, 110);
            host.PointerMove(20, 120);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            host.PointerMove(x, 20);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            host.PressUp(x, 20);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }

        Carry(300);
        Carry(50);

        heard.Should().Equal("second took dentist", "first took dentist");
    }

    /// <summary>Files are taken over the page's own fixed header too, and a listener around the page hears the pointer there,
    /// as in a browser, where the header's element is inside the page's.</summary>
    [Fact]
    public void AFixedHeader_IsInsideThePageThatHoldsIt_ForFilesAndForAListener()
    {
        var heard = new List<float>();
        var page = new Stack { Width = 400, Height = 400 };
        page.Add(new Box(new BoxStyle { Width = 400, Height = 400, Background = PhotonTheme.Instance.Surface }));
        page.Add(Header.Fixed());
        var host = Settled(new Listener(new DropTarget(page, _ => { })) { OnPointerHover = at => heard.Add(at.Position.Y) });

        host.DragFilesOver(new Point(200, 200)).Should().BeTrue();
        host.DragFilesOver(new Point(200, 20)).Should().BeTrue();
        host.PointerMove(200, 200);
        host.PointerMove(200, 20);

        heard.Should().Equal(200f, 20f);
    }

    /// <summary>A target for files at the page's foot takes them over its header at the window's top as well, though a card
    /// lies under the header there.</summary>
    [Fact]
    public void AFixedHeader_TakesFilesForWhatHoldsIt_FarFromItsBox()
    {
        var dropped = 0;
        var held = new Stack { Width = 400, Height = 100 };
        held.Add(new Box(new BoxStyle { Width = 400, Height = 100, Background = PhotonTheme.Instance.Surface }));
        held.Add(Header.Fixed());
        var page = new Stack { Width = 400, Height = 400 };
        page.Add(new Positioned(new DropTarget(held, _ => dropped++), top: 300, start: 0));
        page.Add(new Positioned(new Box(new BoxStyle { Width = 400, Height = 100, Background = PhotonTheme.Instance.Surface }), top: 0, start: 0));
        var host = Settled(page);

        host.DragFilesOver(new Point(200, 60)).Should().BeFalse("the card under the header is no part of the target");
        host.DragFilesOver(new Point(200, 20)).Should().BeTrue();
        host.DropFiles(new Point(200, 20), [new File("notes.txt")]);
        dropped.Should().Be(1);
    }

    /// <summary>A listener hears over the header it holds while the header lies on the rest of it, as in a browser: one that
    /// lets the pointer through, written after it and lying between the two, ends its reach there, and a zone that paints nothing
    /// does not, which takes no part in what a pointer reaches but while an item is carried.</summary>
    [Theory]
    [InlineData("nothing", 1)]
    [InlineData("an empty zone", 1)]
    [InlineData("a listener", 0)]
    public void AListener_HearsOverItsFixedHeader_UntilAnotherLiesBetween(string between, int times)
    {
        var heard = 0;
        var held = new Stack { Width = 400, Height = 400 };
        held.Add(new Box(new BoxStyle { Width = 400, Height = 400, Background = PhotonTheme.Instance.Surface }));
        held.Add(Header.Fixed());
        var page = new Stack { Width = 400, Height = 400 };
        page.Add(new Listener(held) { OnPointerHover = _ => heard++ });
        // What only lays out ends nothing: a browser's pointer goes through it.
        page.Add(new Column { new Box(new BoxStyle { Width = 400, Height = 400 }) });
        var empty = new Box(new BoxStyle { Width = 400, Height = 400 });
        if (between == "a listener") page.Add(new Listener(empty) { Behavior = HitTestBehavior.Translucent });
        if (between == "an empty zone") page.Add(new DropZone(empty, "week", _ => { }));
        var host = Settled(page);

        host.PointerMove(200, 20);

        heard.Should().Be(times);
    }

    /// <summary>The pointer that carries an item is the carry's: a drawing it passes over hears it before and after, and
    /// nothing of it between.</summary>
    [Fact]
    public void ADrawingUnderACarriedItem_HearsNothingOfThePointer()
    {
        var heard = new List<string>();
        var held = new Stack { Width = 400, Height = 400 };
        held.Add(new Positioned(new DragItem(new Box(new BoxStyle { Width = 100, Height = 48 }), "dentist"), top: 0, start: 0));
        held.Add(new Positioned(new Canvas(_ => { })
        {
            Width = 200, Height = 100, OnPointerMove = _ => heard.Add("moved"), OnPointerLeave = () => heard.Add("left"),
        }, top: 200, start: 100));
        var host = Settled(new DropZone(held, "page", _ => heard.Add("took")));

        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PointerMove(200, 250);
        host.PointerMove(201, 250);
        host.PressUp(201, 250);
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.PointerMove(202, 250);

        heard.Should().Equal("took", "moved");
    }

    private static PhotonHost Settled(VisualNode page)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 800, 800);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    /// <summary>Two holders side by side, 100 wide each, and an item of the first that reaches 60 into the second.</summary>
    private sealed class Neighbours(Holder holder) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        public override VisualNode Build(ComponentContext context)
        {
            var wide = new Box(new BoxStyle { Width = 160, Height = 48, Background = PhotonTheme.Instance.Surface });
            var second = Holding(new Stack { Width = 100, Height = 400 }, "second");
            var held = new Stack { Width = 100, Height = 400 };
            held.Add(new Positioned(holder == Holder.Zone ? new DragItem(wide, "dentist") : new SortableItem(wide, "dentist"),
                top: 0, start: 0));
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(new Positioned(second, top: 0, start: 100));
            page.Add(new Positioned(Holding(held, "first"), top: 0, start: 0));
            return page;
        }

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week" }
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week" };
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void TheCarriedItem_StandsOverNothing_WhereItIsDimmedInItsPlace(Holder holder)
    {
        var page = new Neighbours(holder);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.PressDown(10, 10);
        host.PointerMove(130, 20);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PressUp(130, 20);

        page.Heard.Should().Equal("second took dentist");
    }

    /// <summary>A holder 400 by 400 with an item at its top, and another of its group, 100 by 100 and turned 45° about
    /// (250, 250), over it: a diamond that reaches 70 from its centre along each axis, in a box that holds its corners.</summary>
    private sealed class Turned(Holder holder) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        public override VisualNode Build(ComponentContext context)
        {
            var card = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
            var held = new Stack { Width = 400, Height = 400 };
            held.Add(new Positioned(holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist"),
                top: 0, start: 0));
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(Holding(held, "page"));
            page.Add(new Positioned(new Box(new BoxStyle { Width = 100, Height = 100, Transform = Transform2D.Rotate(45) },
                Holding(new Stack { Width = 100, Height = 100 }, "turned")), top: 200, start: 200));
            return page;
        }

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week" }
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week" };
    }

    [Theory]
    [InlineData(Holder.Zone, 250f, 190f, "turned took dentist")]
    [InlineData(Holder.Zone, 190f, 190f, "page took dentist")]
    [InlineData(Holder.List, 250f, 190f, "turned took dentist")]
    [InlineData(Holder.List, 190f, 190f, "page took dentist")]
    public void ATurnedHolder_TakesTheItemInItsShape_AndNotInTheCornersOfTheBoxAroundIt(
        Holder holder, float x, float y, string expected)
    {
        var page = new Turned(holder);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.PressDown(10, 10);
        host.PointerMove(x, y);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PressUp(x, y);

        page.Heard.Should().Equal(expected);
    }

    /// <summary>What an item is carried out of: a tooltip hangs from it, or it stands in an open panel closed by a press outside.</summary>
    public enum From { ATooltip, AnOpenPanel, AnOpenPanelOverAVeil }

    /// <summary>A holder 400 by 400 whose item, 100 by 48 at its top, has a tooltip 200 by 100 under it, or stands in a panel
    /// open over the holder.</summary>
    private sealed class Carrying(Holder holder, From from) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        public int Dismissed { get; private set; }

        private static Box Filled(float width, float height) =>
            new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });

        private VisualNode Item(VisualNode child) => holder == Holder.Zone ? new DragItem(child, "dentist") : new SortableItem(child, "dentist");

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week" }
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week" };

        public override VisualNode Build(ComponentContext context)
        {
            var held = new Stack { Width = 400, Height = 400 };
            if (from == From.ATooltip)
                held.Add(new Positioned(Item(new Tooltip(Filled(100, 48), Filled(200, 100), placement: AnchorPlacement.BottomStart)),
                    top: 0, start: 0));
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(Holding(held, "page"));
            if (from != From.ATooltip)
                page.Add(new Positioned(new Anchored(new Box(new BoxStyle { Width = 100, Height = 1 }),
                    Holding(Item(Filled(100, 48)), "panel"), gap: 0, open: true, onDismiss: () => Dismissed++,
                    scrimStyle: from == From.AnOpenPanelOverAVeil ? new BoxStyle { Background = PhotonTheme.Instance.Surface } : null),
                    top: 0, start: 0));
            return page;
        }
    }

    private static Carrying CarryOut(Holder holder, From from, float x, float y)
    {
        var page = new Carrying(holder, from);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.PointerMove(10, 20);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.RenderFrame(new DisplayListBuilder(), 2000);
        host.PressDown(10, 20);
        host.PointerMove(20, 30);
        host.RenderFrame(new DisplayListBuilder(), 2016);
        host.PointerMove(x, y);
        host.RenderFrame(new DisplayListBuilder(), 2032);
        host.PressUp(x, y);
        return page;
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void TheTooltipOfTheCarriedItem_IsGone_WhileItIsCarried(Holder holder) =>
        CarryOut(holder, From.ATooltip, 60, 90).Heard.Should().Equal("page took dentist");

    /// <summary>The move that lifts the item ends over its own tooltip, and the pointer rests there: the place is asked again
    /// once the frame that follows shows none.</summary>
    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AnItemLiftedStraightOverItsTooltip_IsTakenThere(Holder holder)
    {
        var page = new Carrying(holder, From.ATooltip);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.PointerMove(10, 20);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.RenderFrame(new DisplayListBuilder(), 2000);
        host.PressDown(10, 20);
        host.PointerMove(60, 90);
        host.RenderFrame(new DisplayListBuilder(), 2016);
        host.PressUp(60, 90);

        page.Heard.Should().Equal("page took dentist");
    }

    /// <summary>What a finger lifts ends its own hover, and the mouse's stays while its button is held (#3223).</summary>
    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AFingerThatLiftsAnItem_LeavesTheHeldMouseWhereItHovers(Holder holder)
    {
        var over = new List<bool>();
        var page = new Carrying(holder, From.ATooltip);
        var button = new Pressable(new Box(new BoxStyle { Width = 100, Height = 100, Background = PhotonTheme.Instance.Surface }), () => { });
        var host = new PhotonHost(new Row(cross: CrossAlign.Start) { new Hoverable(button, over.Add), page }, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.PointerMove(50, 50);
        host.PressDown(50, 50);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.PressDown(110, 20, kind: PointerKind.Touch, pointer: 11);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 600);
        host.PointerMove(160, 90, PointerKind.Touch, pointer: 11);
        host.RenderFrame(new DisplayListBuilder(), 616);

        over.Should().Equal(true);
        host.PressUp(160, 90, PointerKind.Touch, pointer: 11);
        page.Heard.Should().Equal("page took dentist");
        over.Should().Equal(true);
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AnItemOfAnOpenPanel_IsCarriedOutOfIt_OntoWhatIsInSight(Holder holder)
    {
        var page = CarryOut(holder, From.AnOpenPanel, 200, 250);

        page.Heard.Should().Equal("page took dentist");
        page.Dismissed.Should().Be(0, "the release puts the item down, and presses nothing");
    }

    /// <summary>What closes a panel hears a press outside it, and files dragged there are its too: they were picked up from no
    /// panel of the page's, so they do not go through it as an item does.</summary>
    [Fact]
    public void ThePageBehindAnOpenPanel_TakesNoFiles()
    {
        Box Filled(float width, float height) => new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });
        PhotonHost Page(bool open)
        {
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(new DropTarget(Filled(400, 400), _ => { }));
            page.Add(new Anchored(new Box(new BoxStyle { Width = 100, Height = 1 }), Filled(100, 48), gap: 0, open: open, onDismiss: () => { }));
            return Settled(page);
        }

        Page(open: false).DragFilesOver(new Point(200, 250)).Should().BeTrue();
        Page(open: true).DragFilesOver(new Point(200, 250)).Should().BeFalse();
    }

    /// <summary>A holder that becomes another while the item is over it, at the same place: a day of the next week, say.</summary>
    private sealed class Turning(Holder holder) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        public bool Closed { get; private set; }

        public void Turn() => SetState(() => Closed = true);

        public override VisualNode Build(ComponentContext context)
        {
            var card = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
            var nothing = new Box(new BoxStyle { Width = 200, Height = 400 });
            return new Row(cross: CrossAlign.Start)
            {
                Holding(new Column { holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist") }, "tray"),
                Holding(nothing, Closed ? "sunday" : "monday"),
            };
        }

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week", Accepts = _ => id != "sunday" }
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}")) { Group = "week", Accepts = _ => id != "sunday" };
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AHolderThatBecomesAnother_UnderTheItem_IsAskedAgain(Holder holder)
    {
        var page = new Turning(holder);
        var host = Settled(page);
        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.PointerMove(200, 200);
        host.RenderFrame(new DisplayListBuilder(), 32);

        page.Turn();
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.PointerMove(200, 200);
        host.PressUp(200, 200);

        page.Closed.Should().BeTrue();
        page.Heard.Should().BeEmpty("sunday refuses it, where monday took it");
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AVeilThatIsDrawn_KeepsTheDropFromWhatIsBehindIt(Holder holder) =>
        CarryOut(holder, From.AnOpenPanelOverAVeil, 200, 250).Heard.Should().NotContain("page took dentist");

    public enum Edge { APinnedHeader, AHeaderDrawnOverIt, ADialog }

    /// <summary>A holder of 600 in a scroll view 200 high, with a header 40 high at its top, pinned in it or drawn over it, or
    /// a dialog there, beside another of its group with the item, which nothing scrolls.</summary>
    private sealed class Headed(Holder holder, Edge edge) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var card = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
            var column = new Column();
            var header = new Box(new BoxStyle { Width = 200, Height = 40, Background = PhotonTheme.Instance.Surface });
            if (edge == Edge.APinnedHeader) column.Add(new Pinned(header));
            column.Add(Holding(new Stack { Width = 200, Height = 600 }, "tall"));
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(new Positioned(Holding(holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist"), "from"),
                top: 0, start: 0));
            page.Add(new Positioned(new Box(new BoxStyle { Width = 200, Height = 200 }, new ScrollView(column)), top: 0, start: 150));
            if (edge == Edge.APinnedHeader) return page;
            var over = new Stack { Width = 400, Height = 400 };
            over.Add(new Positioned(header, top: 0, start: 150));
            page.Add(edge == Edge.ADialog ? new Overlay(over, modal: false) : over);
            return page;
        }

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, _ => { }) { Group = "week" }
            : new Sortable(child, id, _ => { }) { Group = "week" };
    }

    [Theory]
    [InlineData(Holder.Zone, Edge.APinnedHeader)]
    [InlineData(Holder.List, Edge.APinnedHeader)]
    [InlineData(Holder.Zone, Edge.AHeaderDrawnOverIt)]
    [InlineData(Holder.List, Edge.AHeaderDrawnOverIt)]
    [InlineData(Holder.Zone, Edge.ADialog)]
    [InlineData(Holder.List, Edge.ADialog)]
    public void AScrollView_ScrollsBackNearItsTop_UnderAHeaderThere_AndNotBehindADialog(Holder holder, Edge edge)
    {
        var host = new PhotonHost(new Headed(holder, edge), PhotonTheme.Instance, TestSettings.Light, 500, 600);
        var time = 0;
        void Frames(int count)
        {
            for (var frame = 0; frame < count; frame++) host.RenderFrame(new DisplayListBuilder(), time += 16);
        }
        float Offset() => host.ScrollOffsetOf(host.LastFrame!.ScrollRegions[0].Element!);
        Frames(2);

        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.PointerMove(200, 190);
        Frames(20);
        var down = Offset();
        host.PointerMove(200, 10);
        Frames(10);

        down.Should().BeGreaterThan(0, "the bottom edge scrolls on");
        if (edge == Edge.ADialog) Offset().Should().Be(down, "the dialog is what the person is over");
        else Offset().Should().BeLessThan(down, "and the top edge back, though the header over it takes no drop");
    }

    /// <summary>What the item is over, past what covers it, is told as what takes the drop is: a header fixed to the window is
    /// of the holder it is written in, which nothing scrolls, and not of the one it lies over, near whose top the pointer is.</summary>
    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AScrollView_UnderTheFixedHeaderOfAnotherThatRefuses_StaysWhereItIs(Holder holder)
    {
        VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, _ => { }) { Group = "week", Accepts = _ => false }
            : new Sortable(child, id, _ => { }) { Group = "week", Accepts = _ => false };
        var card = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
        var held = new Stack { Width = 200, Height = 400 };
        held.Add(new Positioned(holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist"), top: 100, start: 0));
        held.Add(Header.Fixed());
        var tall = Holding(new Box(new BoxStyle { Width = 200, Height = 900 }), "tall");
        var host = Settled(new Row(cross: CrossAlign.Start) { Holding(held, "from"), new Box(new BoxStyle { Width = 200, Height = 200 }, new ScrollView(tall)) });
        var time = 16;
        void Frames(int count)
        {
            for (var frame = 0; frame < count; frame++) host.RenderFrame(new DisplayListBuilder(), time += 16);
        }
        float Offset() => host.ScrollOffsetOf(host.LastFrame!.ScrollRegions[0].Element!);

        host.PressDown(10, 110);
        host.PointerMove(20, 120);
        host.PointerMove(300, 190);
        Frames(20);
        var down = Offset();
        host.PointerMove(300, 10);
        Frames(10);

        down.Should().BeGreaterThan(0, "the bottom edge scrolls on, where the header does not lie");
        Offset().Should().Be(down);
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AScrollView_IsLeftWhereItIs_WhileThePointerIsBesideIt(Holder holder)
    {
        var host = new PhotonHost(new Headed(holder, Edge.APinnedHeader), PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.PointerMove(120, 190);
        for (var frame = 2; frame < 12; frame++) host.RenderFrame(new DisplayListBuilder(), frame * 16);

        host.ScrollOffsetOf(host.LastFrame!.ScrollRegions[0].Element!).Should().Be(0, "level with its edge is not over it");
    }

    public enum Where { InItsOwnView, OverAnother, BesideTheTaker, OverAPageItsTrayIsIn }

    /// <summary>An item with something of its own open over a view 200 high that scrolls 600, down to the view's foot: a panel
    /// anchored to it, or a layer over the page. The item lies in the view, beside it, or in a tray which scrolls inside it;
    /// and what may take it fills the view, or its first 60 alone.</summary>
    private static VisualNode Opened(Holder holder, Where where, bool layer)
    {
        VisualNode Painted(float width, float height) =>
            new Box(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });
        VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, _ => { }) { Group = "week", Accepts = _ => false }
            : new Sortable(child, id, _ => { }) { Group = "week", Accepts = _ => false };
        VisualNode View(float width, float height, VisualNode child) =>
            new Box(new BoxStyle { Width = width, Height = height }, new ScrollView(child));

        VisualNode card = new Anchored(Painted(100, 48), Painted(400, 150), AnchorPlacement.BottomStart, gap: 0, open: true);
        if (layer)
        {
            var over = new Stack { Width = 400, Height = 400 };
            over.Add(new Positioned(Painted(400, 150), top: 48, start: 0));
            card = new Column { Painted(100, 48), new Overlay(over, modal: false) };
        }
        VisualNode item = holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist");
        var tray = new Stack { Width = where == Where.InItsOwnView ? 400 : 100, Height = where == Where.OverAPageItsTrayIsIn ? 300 : 600 };
        tray.Add(new Positioned(item, top: 0, start: 0));
        var from = Holding(tray, "from");
        if (where == Where.InItsOwnView) return new Column { View(400, 200, from) };

        var taker = Holding(new Stack { Width = 200, Height = where == Where.BesideTheTaker ? 60 : 600 }, "tall");
        if (where == Where.OverAPageItsTrayIsIn)
            return new Column { View(400, 200, new Row(cross: CrossAlign.Start) { View(100, 100, from), taker }) };
        var column = new Column { taker, new Box(new BoxStyle { Width = 200, Height = 600 }) };
        return new Row(cross: CrossAlign.Start) { from, View(200, 200, column) };
    }

    /// <summary>What the item itself has open is of the item, so the view behind it is still what the person holds it over,
    /// though what is in the view refuses the item.</summary>
    [Theory]
    [InlineData(Where.InItsOwnView, false)]
    [InlineData(Where.InItsOwnView, true)]
    [InlineData(Where.OverAnother, false)]
    [InlineData(Where.OverAnother, true)]
    [InlineData(Where.BesideTheTaker, false)]
    [InlineData(Where.BesideTheTaker, true)]
    [InlineData(Where.OverAPageItsTrayIsIn, false)]
    [InlineData(Where.OverAPageItsTrayIsIn, true)]
    public void WhatTheItemHasOpen_DoesNotStopTheScroll_WhereTheHolderRefuses(Where where, bool layer)
    {
        foreach (var holder in new[] { Holder.Zone, Holder.List })
        {
            var host = Settled(Opened(holder, where, layer));

            host.PressDown(10, 10);
            host.PointerMove(20, 20);
            host.PointerMove(250, 190);
            for (var frame = 2; frame < 12; frame++) host.RenderFrame(new DisplayListBuilder(), frame * 16);

            foreach (var view in host.LastFrame!.ScrollRegions)
                if (view.Bounds.Height == 200) host.ScrollOffsetOf(view.Element!).Should().BeGreaterThan(0, "a {0} refuses it", holder);
                else host.ScrollOffsetOf(view.Element!).Should().Be(0, "the tray is not what the person holds it over");
        }
    }

    /// <summary>A holder of 600 in a scroll view 200 high, with the item at its top, over a bar the page draws under the
    /// scroll view.</summary>
    private sealed class Barred(Holder holder) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var card = new Box(new BoxStyle { Width = 100, Height = 48, Background = PhotonTheme.Instance.Surface });
            var held = new Stack { Width = 200, Height = 600 };
            held.Add(new Positioned(holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist"), top: 0, start: 0));
            VisualNode list = holder == Holder.Zone ? new DropZone(held, "own", _ => { }) : new Sortable(held, "own", _ => { });
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(new Positioned(new Box(new BoxStyle { Width = 200, Height = 200 }, new ScrollView(list)), top: 0, start: 0));
            page.Add(new Positioned(new Box(new BoxStyle { Width = 400, Height = 100, Background = PhotonTheme.Instance.Surface }), top: 200, start: 0));
            return page;
        }
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void TheItemsOwnScrollView_GoesOn_PastItsEdgeOverWhatDoesNotScroll(Holder holder)
    {
        var host = new PhotonHost(new Barred(holder), PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.PointerMove(50, 210);
        for (var frame = 2; frame < 12; frame++) host.RenderFrame(new DisplayListBuilder(), frame * 16);

        host.ScrollOffsetOf(host.LastFrame!.ScrollRegions[0].Element!).Should().BeGreaterThan(0);
    }

    /// <summary>A page that scrolls, 200 high, with a holder of 800 in it and beside that the item, in a tray 100 high which
    /// scrolls too, under a header 40 high at the page's top and a bar 40 high at its foot.</summary>
    private sealed class Framed(Holder holder) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            static Box Filled(float width, float height) =>
                new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });
            var tray = new Stack { Width = 100, Height = 900 };
            tray.Add(new Positioned(holder == Holder.Zone ? new DragItem(Filled(100, 48), "dentist") : new SortableItem(Filled(100, 48), "dentist"),
                top: 0, start: 0));
            var held = new Stack { Width = 400, Height = 800 };
            held.Add(new Positioned(new Box(new BoxStyle { Width = 100, Height = 100 }, new ScrollView(Holding(tray, "tray"))), top: 50, start: 0));
            held.Add(new Positioned(Holding(new Stack { Width = 200, Height = 800 }, "tall"), top: 0, start: 150));
            var page = new Stack { Width = 400, Height = 200 };
            page.Add(new Box(new BoxStyle { Width = 400, Height = 200 }, new ScrollView(held)));
            page.Add(new Positioned(Filled(400, 40), top: 0, start: 0));
            page.Add(new Positioned(Filled(400, 40), top: 160, start: 0));
            return page;
        }

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, _ => { }) { Group = "week" }
            : new Sortable(child, id, _ => { }) { Group = "week" };
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void ThePageAroundTheItemsOwnScrollView_ScrollsUnderABarAndAHeaderDrawnOverIt(Holder holder)
    {
        var host = new PhotonHost(new Framed(holder), PhotonTheme.Instance, TestSettings.Light, 500, 600);
        var time = 0;
        void Frames(int count)
        {
            for (var frame = 0; frame < count; frame++) host.RenderFrame(new DisplayListBuilder(), time += 16);
        }
        float Offset(float height) => host.ScrollOffsetOf(host.LastFrame!.ScrollRegions.Single(view => view.Bounds.Height == height).Element!);
        Frames(2);

        host.PressDown(10, 60);
        host.PointerMove(20, 70);
        host.PointerMove(200, 190);
        Frames(10);
        var down = Offset(200);
        var tray = Offset(100);
        host.PointerMove(200, 10);
        Frames(4);

        down.Should().BeGreaterThan(0, "what takes the item lies under the bar");
        tray.Should().Be(0, "the pointer is over the page, and not past the end of the tray");
        Offset(200).Should().BeLessThan(down, "and under the header");
    }

    public enum Beside { AroundTheItemsOwn, BehindADialogWithTheItem, NotesBesideTheHolder }

    /// <summary>A scroll view 220 high that is not the one to scroll: the page around the item's own, 200 high; the page behind
    /// a dialog that holds the item, and holds the only list or zone; or one of notes, which holds neither.</summary>
    private sealed class Passive(Holder holder, Beside beside) : StatefulComponent
    {
        private static Box Filled(float width, float height) =>
            new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });

        private static Box Scrolling(float height, VisualNode child) => new(new BoxStyle { Width = 200, Height = height }, new ScrollView(child));

        private VisualNode Own(float height)
        {
            var held = new Stack { Width = 100, Height = height };
            held.Add(new Positioned(holder == Holder.Zone ? new DragItem(Filled(100, 48), "dentist") : new SortableItem(Filled(100, 48), "dentist"),
                top: 0, start: 0));
            return holder == Holder.Zone ? new DropZone(held, "own", _ => { }) : new Sortable(held, "own", _ => { });
        }

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Stack { Width = 400, Height = 400 };
            if (beside == Beside.AroundTheItemsOwn)
            {
                var around = new Stack { Width = 200, Height = 600 };
                around.Add(new Positioned(Scrolling(200, Own(600)), top: 0, start: 0));
                page.Add(new Positioned(Scrolling(220, around), top: 0, start: 0));
                return page;
            }
            if (beside == Beside.NotesBesideTheHolder) page.Add(new Positioned(Own(48), top: 0, start: 0));
            page.Add(new Positioned(Scrolling(220, Filled(200, 1200)), top: 0, start: 150));
            if (beside == Beside.NotesBesideTheHolder) return page;
            var dialog = new Stack { Width = 400, Height = 400 };
            dialog.Add(Filled(400, 400));
            dialog.Add(new Positioned(Own(48), top: 0, start: 0));
            page.Add(new Overlay(dialog));
            return page;
        }
    }

    [Theory]
    [InlineData(Holder.Zone, Beside.AroundTheItemsOwn)]
    [InlineData(Holder.List, Beside.AroundTheItemsOwn)]
    [InlineData(Holder.Zone, Beside.BehindADialogWithTheItem)]
    [InlineData(Holder.List, Beside.BehindADialogWithTheItem)]
    [InlineData(Holder.Zone, Beside.NotesBesideTheHolder)]
    [InlineData(Holder.List, Beside.NotesBesideTheHolder)]
    public void AScrollView_ThatIsNotWhereTheItemGoes_StaysWhereItIs(Holder holder, Beside beside)
    {
        var host = new PhotonHost(new Passive(holder, beside), PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.PressDown(10, 10);
        host.PointerMove(20, 20);
        host.PointerMove(beside == Beside.AroundTheItemsOwn ? 50 : 200, 210);
        for (var frame = 2; frame < 12; frame++) host.RenderFrame(new DisplayListBuilder(), frame * 16);

        var offsets = host.LastFrame!.ScrollRegions.Select(view => (view.Bounds.Height, Offset: host.ScrollOffsetOf(view.Element!))).ToList();
        offsets.Single(view => view.Height == 220).Offset.Should().Be(0);
        if (beside == Beside.AroundTheItemsOwn)
            offsets.Single(view => view.Height == 200).Offset.Should().BeGreaterThan(0, "the item's own goes on past its edge");
    }
}
