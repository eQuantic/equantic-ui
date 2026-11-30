using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's half of #1612's style: every dialog, sheet, menu, notice and badge component takes its family's
/// slot record as <c>style</c>, and resolves it ahead of the theme's slot, member by member
/// (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10, the first step of the order). Measured by the boxes the layout
/// placed, the overlays' included. The web's half is <c>DialogsMenusAndNoticesStyleRealizerTests</c>.
/// </summary>
public class DialogsMenusAndNoticesStyleTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    /// <summary>A component built with no style and with its own, a theme whose slot names one value, and
    /// what the instance names for the same member, read from the boxes by <see cref="Read"/>.</summary>
    public sealed record Case(string Component, Func<VisualNode> Plain, Func<VisualNode> Own, IAppTheme Theme,
        Func<Rect, float> Read, float SlotValue, float OwnValue)
    {
        public override string ToString() => Component;
    }

    private static float Width(Rect r) => r.Width;
    private static float Tall(Rect r) => r.Height;
    private static float Left(Rect r) => r.X;

    private static VisualNode Content() => new Box(new BoxStyle { Height = 100 });
    private static VisualNode Block() => new Box(new BoxStyle { Width = 50, Height = 20 });

    public static TheoryData<Case> Cases => new()
    {
        new Case("Avatar", () => new Avatar("EM"),
            () => new Avatar("EM", style: new BadgeTheme { AvatarSize = new SizeLadder { Medium = 47 } }),
            Photon.With(badge: new BadgeTheme { AvatarSize = new SizeLadder { Medium = 41 } }), Width, 41, 47),
        new Case("Badge", () => new Badge(5), () => new Badge(5, style: new BadgeTheme { CountHeight = 23 }),
            Photon.With(badge: new BadgeTheme { CountHeight = 19 }), Tall, 19, 23),
        new Case("EmptyState", () => new EmptyState(new Icon(Icons.Search), "Nothing yet"),
            () => new EmptyState(new Icon(Icons.Search), "Nothing yet", style: new BadgeTheme { WellSize = 79 }),
            Photon.With(badge: new BadgeTheme { WellSize = 71 }), Width, 71, 79),
        new Case("Banner", () => new Banner(Variant.Info, "Saved"),
            () => new Banner(Variant.Info, "Saved", style: new NoticeTheme { BannerLineHeight = 29 }),
            Photon.With(notice: new NoticeTheme { BannerLineHeight = 23 }), Tall, 23, 29),
        new Case("Toast", () => new Toast("Saved"), () => new Toast("Saved", style: new NoticeTheme { ToastDot = 13 }),
            Photon.With(notice: new NoticeTheme { ToastDot = 11 }), Width, 11, 13),
        // The card spans the 400 it is given, so it is read by the width its padding leaves its content: the
        // card's border is the slot's 0 in both, so 400 - 2 x 23 and 400 - 2 x 37 (Photon's own 16 and 1dp border
        // leave 366).
        new Case("CookieConsent", () => new CookieConsent(),
            () => new CookieConsent(style: new NoticeTheme { ConsentPadding = EdgeInsets.All(37) }),
            Photon.With(notice: new NoticeTheme { ConsentPadding = EdgeInsets.All(23), ConsentBorderWidth = 0 }),
            Width, 354, 326),
        new Case("Dialog", () => Dialog(null), () => Dialog(new ModalTheme { DialogMaxWidth = 333 }),
            Photon.With(modal: new ModalTheme { DialogMaxWidth = 301 }), Width, 301, 333),
        new Case("BottomSheet", () => new BottomSheet(Content()),
            () => new BottomSheet(Content(), style: new ModalTheme { HandleWidth = 43 }),
            Photon.With(modal: new ModalTheme { HandleWidth = 37 }), Width, 37, 43),
        new Case("Drawer", () => new Drawer(Block(), true),
            () => new Drawer(Block(), true, style: new ModalTheme { DrawerPadding = EdgeInsets.All(23) }),
            Photon.With(modal: new ModalTheme { DrawerPadding = EdgeInsets.All(17) }), Left, 17, 23),
        // The panel hugs its 50-wide content, and wherever it is placed it measures that and its padding on each
        // side: the panel's border is the slot's 0 in both, so 50 + 2 x 17 and 50 + 2 x 23 (Photon's own is 76).
        new Case("Popover", () => new Popover(Content(), Block(), true),
            () => new Popover(Content(), Block(), true, style: new MenuTheme { PopoverPadding = EdgeInsets.All(23) }),
            Photon.With(menu: new MenuTheme { PopoverPadding = EdgeInsets.All(17), PanelBorderWidth = 0 }), Width, 84, 96),
    };

    private static Dialog Dialog(ModalTheme? style) =>
        new("Delete the report?", "It goes for good.", [new DialogAction("Cancel", () => { }, Variant.Ghost)], style: style);

    [Theory]
    [MemberData(nameof(Cases))]
    public void AComponentsOwnStyle_ComesAheadOfTheThemesSlot(Case c)
    {
        Boxes(c.Plain(), Photon).Should().NotContain(r => Near(c.Read(r), c.SlotValue) || Near(c.Read(r), c.OwnValue),
            $"no {c.Component} box measures either value under Photon, so each one is the style's");
        Boxes(c.Plain(), c.Theme).Should().Contain(r => Near(c.Read(r), c.SlotValue),
            $"with no style of its own, the {c.Component} draws the slot's {c.SlotValue}");

        var own = Boxes(c.Own(), c.Theme);
        own.Should().Contain(r => Near(c.Read(r), c.OwnValue), $"the {c.Component}'s own {c.OwnValue} wins");
        own.Should().NotContain(r => Near(c.Read(r), c.SlotValue), $"the slot's {c.SlotValue} is laid under it");
    }

    /// <summary>What the instance's style leaves null is the slot's: an empty state that names only its well
    /// keeps the glyph size the theme's slot names (a step of the icon scale, the only sizes an icon takes), where
    /// the default is the large one.</summary>
    [Fact]
    public void AMemberTheOwnStyleLeavesNull_IsTheSlots()
    {
        var theme = Photon.With(badge: new BadgeTheme { WellIconSize = IconSize.Sm });
        VisualNode Empty() => new EmptyState(new Icon(Icons.Search), "Nothing yet", style: new BadgeTheme { WellSize = 79 });

        Boxes(Empty(), Photon).Should().NotContain(r => Near(r.Width, IconSize.Sm) && Near(r.Height, IconSize.Sm),
            "with no slot, the glyph is the default large one");
        var boxes = Boxes(Empty(), theme);
        boxes.Should().Contain(r => Near(r.Width, 79) && Near(r.Height, 79), "the empty state's own well");
        boxes.Should().Contain(r => Near(r.Width, IconSize.Sm) && Near(r.Height, IconSize.Sm),
            "the glyph size the slot names");
    }

    /// <summary>A menu and a context menu are opened before they are read: their panel exists only then. Each
    /// one's own minimum width wins over the slot's.</summary>
    [Fact]
    public void AMenusOwnStyle_ComesAheadOfTheThemesSlot()
    {
        var theme = Photon.With(menu: new MenuTheme { MenuMinWidth = 211 });
        foreach (var (style, width) in new[] { ((MenuTheme?)null, 211f), (new MenuTheme { MenuMinWidth = 233 }, 233f) })
        {
            OpenMenu(new Menu(Trigger(), Items, style: style), theme).Width.Should().BeApproximately(width, 0.5f,
                "the menu's panel takes its own minimum width over the slot's");
            OpenContextMenu(new ContextMenu(Trigger(), Items, style: style), theme).Width.Should().BeApproximately(width,
                0.5f, "and so does the context menu's");
        }
    }

    /// <summary>A page that hands its menus a style it can change: the menus are kept across its rebuilds, so the
    /// style reaches them only through their <c>AdoptConfig</c>.</summary>
    private sealed class Page : StatefulComponent
    {
        private MenuTheme? _style;
        public bool Context { get; init; }

        public void Widen() => SetState(() => _style = new MenuTheme { MenuMinWidth = 233 });

        public override VisualNode Build(ComponentContext context) =>
            new Column(gap: 0)
            {
                Context
                    ? new ContextMenu(Trigger(), Items, style: _style)
                    : new Menu(Trigger(), Items, style: _style),
            };
    }

    /// <summary>A menu kept open across its parent's rebuild takes the style the rebuild hands it.</summary>
    [Fact]
    public void ARetainedMenu_AdoptsTheStyleItsParentHandsIt()
    {
        var theme = Photon.With(menu: new MenuTheme { MenuMinWidth = 211 });
        foreach (var context in new[] { false, true })
        {
            var page = new Page { Context = context };
            var host = new PhotonHost(page, theme, ThemeMode.Light, 500, 500);
            host.RenderFrame(new DisplayListBuilder(), 0);
            if (context) host.ContextRequest(20, 20); else host.Tap(20, 20);
            host.RenderFrame(new DisplayListBuilder(), 16);
            Panel(host).Width.Should().BeApproximately(211, 0.5f, "the slot's width, before the page names one");

            page.Widen();
            host.RenderFrame(new DisplayListBuilder(), 32);
            Panel(host).Width.Should().BeApproximately(233, 0.5f,
                $"the retained {(context ? "context menu" : "menu")} adopts the style its parent hands it");
        }
    }

    /// <summary>The tooltip's pill shows under the pointer, so the pointer rests on its child before it is read: the
    /// pill fills with the tooltip's own colour, and not with the slot's.</summary>
    [Fact]
    public void ATooltipsOwnStyle_ComesAheadOfTheThemesSlot()
    {
        var slotFill = Photon.Colors(Variant.Success).Base;
        var ownFill = Photon.Colors(Variant.Warning).Base;
        var theme = Photon.With(menu: new MenuTheme { TooltipFill = slotFill });

        Fills(Hovered(new Tooltip(Trigger(), "Search"), theme), slotFill).Should().BeTrue("the slot's fill, with no style");
        var own = Hovered(new Tooltip(Trigger(), "Search", new MenuTheme { TooltipFill = ownFill }), theme);
        Fills(own, ownFill).Should().BeTrue("the tooltip's own fill wins");
        Fills(own, slotFill).Should().BeFalse("the slot's fill is laid under it");
    }

    private static readonly MenuItem[] Items = [new MenuItem("Rename"), new MenuItem("Delete") { Destructive = true }];

    private static VisualNode Trigger() =>
        new Box(new BoxStyle { Width = 120, Height = 40, Background = PhotonTheme.Instance.Surface });

    private static Rect OpenMenu(Menu menu, IAppTheme theme)
    {
        var host = new PhotonHost(menu, theme, ThemeMode.Light, 500, 500);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.Tap(20, 20);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return Panel(host);
    }

    private static Rect OpenContextMenu(ContextMenu menu, IAppTheme theme)
    {
        var host = new PhotonHost(menu, theme, ThemeMode.Light, 500, 500);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.ContextRequest(20, 20);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return Panel(host);
    }

    /// <summary>The open menu's panel: the box an overlay layer holds, the one whose rows are menu items.</summary>
    private static Rect Panel(PhotonHost host) =>
        host.LastFrame!.OverlayRoots.SelectMany(Walk)
            .First(n => n.Source is Box && Walk(n).Any(c => c.Source is Pressable { Role: PressableRole.MenuItem }))
            .Bounds;

    private static DisplayList Hovered(VisualNode node, IAppTheme theme)
    {
        var host = new PhotonHost(node, theme, ThemeMode.Light, 500, 500);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.PointerMove(20, 20);
        host.RenderFrame(new DisplayListBuilder(), 16);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 32);
        return builder.Build();
    }

    private static bool Fills(DisplayList list, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == color) return true;
        return false;
    }

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 0.5f;

    private sealed class FakeConsent : IConsent
    {
        public ConsentState State => ConsentState.Unknown;
        public void Grant() { }
        public void Deny() { }
    }

    /// <summary>Every box the layout placed, in the tree and in its overlays, with a consent still unanswered in
    /// scope so the cookie card draws.</summary>
    private static List<Rect> Boxes(VisualNode node, IAppTheme theme)
    {
        var outer = CapabilityScope.Current;
        CapabilityScope.Current = type => type == typeof(IConsent) ? new FakeConsent() : null;
        try
        {
            var result = PhotonRealizer.Realize(node, 400, 400, theme, ThemeMode.Light, ContrastLevel.Standard,
                new DisplayListBuilder(), density: Density.Comfortable);
            return Walk(result.Root).Concat(result.OverlayRoots.SelectMany(Walk)).Select(n => n.Bounds).ToList();
        }
        finally
        {
            CapabilityScope.Current = outer;
        }
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }
}
