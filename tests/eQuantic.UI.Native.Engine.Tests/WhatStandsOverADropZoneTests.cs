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

    /// <summary>What stands over the holder's lower part, from 200 down and 100 across, 200 by 100.</summary>
    public enum Over
    {
        Nothing, ABox, ABoxThatDrawsNothing, AButtonThatDrawsNothing, AnAnchoredPanel, AHolderOfAnotherGroup, AHolderThatIsOff,
        AnOpaqueListener, ItsOwnBox, ItsOwnListener, ItsOwnPanel, ItsOwnHolderOfAnotherGroup,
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
            Over.AnOpaqueListener => new Listener(new Box(new BoxStyle { Width = 200, Height = 100 }))
            {
                Behavior = HitTestBehavior.Opaque,
            },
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
    [InlineData(Holder.List, Over.ABox)]
    [InlineData(Holder.List, Over.AButtonThatDrawsNothing)]
    [InlineData(Holder.List, Over.AnAnchoredPanel)]
    [InlineData(Holder.List, Over.AHolderOfAnotherGroup)]
    [InlineData(Holder.List, Over.AnOpaqueListener)]
    [InlineData(Holder.List, Over.ItsOwnPanel)]
    public void WhatStandsOverIt_KeepsTheDropFromIt(Holder holder, Over over)
    {
        var heard = Carry(new Page(holder, over), 200, 250);

        heard.Should().NotContain(said => said.Contains("took"), "a press there does not reach it");
        heard[^1].Should().Be("page left", "the item is over it no longer once something stands between");
    }

    [Theory]
    [InlineData(Holder.Zone, Over.Nothing)]
    [InlineData(Holder.Zone, Over.ABoxThatDrawsNothing)]
    [InlineData(Holder.Zone, Over.ItsOwnBox)]
    [InlineData(Holder.Zone, Over.ItsOwnListener)]
    [InlineData(Holder.Zone, Over.ItsOwnHolderOfAnotherGroup)]
    [InlineData(Holder.Zone, Over.AHolderThatIsOff)]
    [InlineData(Holder.List, Over.Nothing)]
    [InlineData(Holder.List, Over.ABoxThatDrawsNothing)]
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
}
