using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An area items are carried over, the server's half (#2117): the zone and its items add no element of their own,
/// they MARK their child, which the browser's controller finds; and the controller's reports are declared by the
/// server, which runs none of them, so the parity net notices the client losing one. The browser's half is
/// <c>drop-zone.spec.ts</c>.
/// </summary>
public class DropZoneRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    private static Stack Blocks(params string[] ids)
    {
        var stack = new Stack();
        foreach (var id in ids) stack.Add(new Positioned(new DragItem(new Text(id), id), top: 0, start: 0));
        return stack;
    }

    [Fact]
    public void AZoneMarksItsChild_WithItsGroupIdStepsAndReports()
    {
        var zone = Render(new DropZone(Blocks("dentist"), "tuesday", _ => { })
        {
            Group = "week",
            Step = new Size(0, 24),
            OnHovered = _ => { },
            Accepts = _ => true,
            Describes = _ => "Tuesday, 10:30",
        });

        zone.Attributes["data-eq-zone"].Should().Be("week");
        zone.Attributes["data-eq-zone-id"].Should().Be("tuesday");
        zone.Attributes["data-eq-zone-step-y"].Should().Be("24");
        zone.Attributes.Should().NotContainKey("data-eq-zone-step-x", "an axis without a step writes none");
        zone.Events.Keys.Should().Contain(["eq-zone-dropped", "eq-zone-hovered", "eq-zone-accepts", "eq-zone-describes"]);
    }

    [Fact]
    public void WhatTakesAnItemTakesThePointer_WhileOneIsCarried_ThoughItPaintsNothing()
    {
        var column = Render(new DropZone(new Column(), "tuesday", _ => { }));

        column.Attributes["style"].Should().Contain("pointer-events: none", "a press on an empty day is the page's behind it");
        ThemeStylesheet.Generate(Theme).Should().Contain(
            "[data-eq-carrying] :is([data-eq-zone], [data-eq-sort]) { pointer-events: auto; }",
            "and an item carried over it is the day's (#2834)");
    }

    [Fact]
    public void ATooltipIsPutAway_WhileAnItemIsCarried_WhateverRevealsIt()
    {
        var css = ThemeStylesheet.Generate(Theme);
        const string away = "[data-eq-carrying] .eq-hoverreveal > .eq-anchor-panel { opacity: 0; visibility: hidden; transition-duration: 0s; }";

        css.Should().Contain(away, "one still fading out stood over what the item is carried to (#2834)");
        css.IndexOf(away, StringComparison.Ordinal).Should().BeGreaterThan(
            css.LastIndexOf("> .eq-anchor-panel { opacity: 1; visibility: visible; }", StringComparison.Ordinal),
            "the rules that reveal one weigh the same, so the last of them wins");
    }

    [Fact]
    public void AnItemMarksItsChild_TakesThePointer_AndIsATabStopWhenItHasNoFocusOfItsOwn()
    {
        var zone = Render(new DropZone(Blocks("dentist"), "tuesday", _ => { }));
        var item = Find(zone, node => node.Attributes.ContainsKey("data-eq-zone-item"));

        item.Should().NotBeNull("the block's own element carries the item's mark, with no wrapper of its own");
        item!.Attributes["data-eq-zone-item"].Should().Be("dentist");
        item.Attributes["tabindex"].Should().Be("0", "a text is no focus of its own, and the keyboard carries from one");
        item.Attributes.Should().NotContainKey("data-eq-zone-name");
    }

    [Fact]
    public void ANamedZoneIsALabelledGroup_AndANamedItemWritesItsName()
    {
        var stack = new Stack();
        stack.Add(new DragItem(new Text("10:00 Dentist"), "dentist") { Name = "Dentist" });
        var zone = Render(new DropZone(stack, "tuesday", _ => { }) { Label = "Tuesday" });

        zone.Attributes["role"].Should().Be("group");
        zone.Attributes["aria-label"].Should().Be("Tuesday");
        zone.Attributes["data-eq-zone-label"].Should().Be("Tuesday");
        Find(zone, node => node.Attributes.ContainsKey("data-eq-zone-item"))!.Attributes["data-eq-zone-name"]
            .Should().Be("Dentist", "the steps say the item's own name before what its subtree says");
        Render(new DropZone(Blocks("a"), "tuesday", _ => { })).Attributes.Should().NotContainKey("role");
    }

    [Fact]
    public void AZoneThatHearsNoHoverAsksNoGuardAndDescribesNothing_DeclaresNone_AndADisabledOneSaysSo()
    {
        var zone = Render(new DropZone(Blocks("a"), "tuesday", _ => { }) { Enabled = false });
        var item = Render(new DragItem(new Text("a"), "a") { Enabled = false });

        zone.Attributes["data-eq-zone-off"].Should().Be("1");
        zone.Events.Keys.Should().Contain("eq-zone-dropped")
            .And.NotContain(["eq-zone-hovered", "eq-zone-accepts", "eq-zone-describes"]);
        item.Attributes["data-eq-zone-item-off"].Should().Be("1");
        item.Attributes.Should().NotContainKey("tabindex", "a disabled item is carried by nothing, the keyboard included");
    }

    [Fact]
    public void AZoneDrawnAsADisabledItemsOwnElement_StillTakesItems()
    {
        // Neither node draws an element of its own, so a zone around an item marks the item's element: the item's off
        // is its own mark, and the zone it shares the element with stays on.
        var shared = Render(new DropZone(new DragItem(new Text("a"), "a") { Enabled = false }, "tuesday", _ => { }));

        shared.Attributes["data-eq-zone-item-off"].Should().Be("1");
        shared.Attributes.Should().NotContainKey("data-eq-zone-off");
    }

    [Fact]
    public void TheWordsAZoneIsGiven_AreWrittenForTheKeyboardsSteps_AndAZoneWithNoneWritesNone()
    {
        var words = new ZoneAnnouncements("How", "Picked {0} {1}", "Moved {0} {1}", "Refused {0} {1}", "Dropped {0} {1}",
            "Back {0}");
        var zone = Render(new DropZone(Blocks("a"), "tuesday", _ => { }, words));

        zone.Attributes["data-eq-zone-say-instructions"].Should().Be("How");
        zone.Attributes["data-eq-zone-say-picked-up"].Should().Be("Picked {0} {1}");
        zone.Attributes["data-eq-zone-say-moved"].Should().Be("Moved {0} {1}");
        zone.Attributes["data-eq-zone-say-refused"].Should().Be("Refused {0} {1}");
        zone.Attributes["data-eq-zone-say-dropped"].Should().Be("Dropped {0} {1}");
        zone.Attributes["data-eq-zone-say-put-back"].Should().Be("Back {0}");
        Render(new DropZone(Blocks("a"), "tuesday", _ => { })).Attributes.Keys
            .Should().NotContain(key => key.StartsWith("data-eq-zone-say-"));
    }

    private static HtmlNode? Find(HtmlNode node, Func<HtmlNode, bool> match)
    {
        if (match(node)) return node;
        foreach (var child in node.Children)
            if (Find(child, match) is { } found) return found;
        return null;
    }
}
