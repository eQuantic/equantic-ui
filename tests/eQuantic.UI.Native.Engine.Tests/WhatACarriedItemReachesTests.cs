using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What takes a carried item is what a press at the same point would reach (#2923): a zone or a sortable list under something
/// that draws or answers there takes nothing, and what it holds itself never covers it.
/// </summary>
public class WhatACarriedItemReachesTests
{
    public enum Holder { Zone, List }

    /// <summary>What stands over the holder's lower part, from 200 down and 100 across, 200 by 100.</summary>
    public enum Over
    {
        Nothing, ABox, ABoxThatDrawsNothing, AButtonThatDrawsNothing, AnAnchoredPanel, AHolderOfAnotherGroup, AHolderThatIsOff,
        AnOpaqueListener, AFadeOverNothing, AnArrivalOfNothing, ItsOwnBox, ItsOwnListener, ItsOwnPanel, ItsOwnDialog, ItsOwnHolderOfAnotherGroup,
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
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}"), group: group, enabled: enabled,
                onHovered: drop => Heard.Add(drop is null ? $"{id} left" : $"{id} hovered"))
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}"), group: group, enabled: enabled,
                onHovered: drop => Heard.Add(drop is null ? $"{id} left" : $"{id} hovered"));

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
            Over.AnOpaqueListener => new Listener(new Box(new BoxStyle { Width = 200, Height = 100 }), behavior: HitTestBehavior.Opaque),
            Over.AFadeOverNothing => new LoopMotion(new Box(new BoxStyle { Width = 200, Height = 100 }), LoopEffect.Fade, 1f, 0.4f, 1000),
            Over.AnArrivalOfNothing => new Presence(new Box(new BoxStyle { Width = 200, Height = 100 })),
            _ => null,
        };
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
    [InlineData(Holder.Zone, Over.ItsOwnPanel)]
    [InlineData(Holder.Zone, Over.ItsOwnDialog)]
    [InlineData(Holder.List, Over.ABox)]
    [InlineData(Holder.List, Over.AButtonThatDrawsNothing)]
    [InlineData(Holder.List, Over.AnAnchoredPanel)]
    [InlineData(Holder.List, Over.AHolderOfAnotherGroup)]
    [InlineData(Holder.List, Over.AnOpaqueListener)]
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
    [InlineData(Holder.List, Over.Nothing)]
    [InlineData(Holder.List, Over.ABoxThatDrawsNothing)]
    [InlineData(Holder.List, Over.AFadeOverNothing)]
    [InlineData(Holder.List, Over.AnArrivalOfNothing)]
    [InlineData(Holder.List, Over.ItsOwnBox)]
    [InlineData(Holder.List, Over.ItsOwnListener)]
    [InlineData(Holder.List, Over.ItsOwnHolderOfAnotherGroup)]
    [InlineData(Holder.List, Over.AHolderThatIsOff)]
    public void WhatDrawsNothing_AndWhatItHolds_KeepNothingFromIt(Holder holder, Over over) =>
        Carry(new Page(holder, over), 200, 250)[^1].Should().Be("page took dentist");

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void BesideWhatStandsOverIt_ItStillTakesTheDrop(Holder holder) =>
        Carry(new Page(holder, Over.ABox), 50, 250)[^1].Should().Be("page took dentist");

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
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}"), group: "week")
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}"), group: "week");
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

    /// <summary>A holder 400 by 400, and the item in a panel open over it that a press outside closes.</summary>
    private sealed class Carrying(Holder holder, bool veiled) : StatefulComponent
    {
        public List<string> Heard { get; } = [];

        public int Dismissed { get; private set; }

        private static Box Filled(float width, float height) =>
            new(new BoxStyle { Width = width, Height = height, Background = PhotonTheme.Instance.Surface });

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, drop => Heard.Add($"{id} took {drop.Item}"), group: "week")
            : new Sortable(child, id, drop => Heard.Add($"{id} took {drop.Item}"), group: "week");

        public override VisualNode Build(ComponentContext context)
        {
            var card = Filled(100, 48);
            VisualNode item = holder == Holder.Zone ? new DragItem(card, "dentist") : new SortableItem(card, "dentist");
            var page = new Stack { Width = 400, Height = 400 };
            page.Add(Holding(new Stack { Width = 400, Height = 400 }, "page"));
            page.Add(new Positioned(new Anchored(new Box(new BoxStyle { Width = 100, Height = 1 }),
                Holding(item, "panel"), gap: 0, open: true, onDismiss: () => Dismissed++,
                scrimStyle: veiled ? new BoxStyle { Background = PhotonTheme.Instance.Surface } : null), top: 0, start: 0));
            return page;
        }
    }

    private static Carrying CarryOut(Holder holder, bool veiled)
    {
        var page = new Carrying(holder, veiled);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 500, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.PressDown(10, 20);
        host.PointerMove(20, 30);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PointerMove(200, 250);
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.PressUp(200, 250);
        return page;
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AnItemOfAnOpenPanel_IsCarriedOutOfIt_OntoWhatIsInSight(Holder holder)
    {
        var page = CarryOut(holder, veiled: false);

        page.Heard.Should().Equal("page took dentist");
        page.Dismissed.Should().Be(0, "the release puts the item down, and presses nothing");
    }

    [Theory]
    [InlineData(Holder.Zone)]
    [InlineData(Holder.List)]
    public void AVeilThatIsDrawn_KeepsTheDropFromWhatIsBehindIt(Holder holder) =>
        CarryOut(holder, veiled: true).Heard.Should().NotContain("page took dentist");

    public enum Edge { APinnedHeader, AHeaderDrawnOverIt }

    /// <summary>A holder of 600 in a scroll view 200 high, with a header 40 high at its top, pinned in it or drawn over it,
    /// beside another of its group with the item, which nothing scrolls.</summary>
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
            page.Add(over);
            return page;
        }

        private VisualNode Holding(VisualNode child, string id) => holder == Holder.Zone
            ? new DropZone(child, id, _ => { }, group: "week")
            : new Sortable(child, id, _ => { }, group: "week");
    }

    [Theory]
    [InlineData(Holder.Zone, Edge.APinnedHeader)]
    [InlineData(Holder.List, Edge.APinnedHeader)]
    [InlineData(Holder.Zone, Edge.AHeaderDrawnOverIt)]
    [InlineData(Holder.List, Edge.AHeaderDrawnOverIt)]
    public void AScrollView_ScrollsBackNearItsTop_UnderAHeaderThere(Holder holder, Edge edge)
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
        Offset().Should().BeLessThan(down, "and the top edge back, though the header over it takes no drop");
    }
}
