using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A check's STATE is an attribute, never its name.
/// <para>
/// Before this, a label-less Checkbox announced "Checked" as its accessible NAME — so a screen
/// reader said the state twice when it was told the role, and worse, the name CHANGED on every
/// toggle, which reads as a different control appearing. The state now rides
/// <c>aria-checked</c>, where the role puts it, and the name is what the control is FOR.
/// </para>
/// </summary>
public class CheckStateSemanticsTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static HtmlNode ControlOf(VisualNode node) =>
        Walk(Render(node)).Single(candidate => candidate.Attributes.ContainsKey("role"));

    /// <summary>What a screen reader announces for the one control <paramref name="node"/> draws, read
    /// through eQuantic.UI.Testing, the package an app's own tests read it through. The attributes the
    /// tests below still pin are the realizer's ARIA contract; the announcement is what it amounts to.</summary>
    private static Announcement Announced(VisualNode node)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(node);
        return tester.Semantics.Single(stop => stop.Role != SemanticRole.StaticText);
    }

    [Fact]
    public void ACheckboxSaysItsStateInAriaChecked_NotInItsName()
    {
        var checkbox = new Checkbox(true, () => { }, "Send me the newsletter");
        var stop = Announced(checkbox);

        stop.Role.Should().Be(SemanticRole.Checkbox);
        stop.Checked.Should().Be(SemanticCheck.On);
        // The name is what the control is FOR, and never its state.
        stop.Name.Should().Be("Send me the newsletter");
        ControlOf(checkbox).Attributes.Should().NotContainKey("aria-pressed", "checked-ness is not pressed-ness");
    }

    /// <summary>The name never CHANGES with the state — a control whose name toggles reads as a
    /// different control to assistive tech every time.</summary>
    [Fact]
    public void TheNameIsStableAcrossTheToggle()
    {
        // The ACCESSIBLE name, which a reader computes from aria-label or from what the control holds:
        // comparing two aria-label attributes passed while both were absent.
        string NameOf(bool @checked) => Announced(new Checkbox(@checked, () => { }, "Terms")).Name;

        NameOf(false).Should().Be("Terms").And.Be(NameOf(true));
    }

    /// <summary>"mixed" is the third state ARIA gives a checkbox and nothing else — the "select
    /// all" over a partly-selected set. It wins over Checked, being about the whole set.</summary>
    [Fact]
    public void AnIndeterminateCheckboxIsMixed()
    {
        Announced(new Checkbox(false, () => { }, "Select all", indeterminate: true))
            .Checked.Should().Be(SemanticCheck.Mixed);
    }

    [Fact]
    public void ASwitchIsASwitch_AndNeverMixed()
    {
        var stop = Announced(new Switch(true, () => { }) { Label = "Dark mode" });

        stop.Role.Should().Be(SemanticRole.Switch);
        stop.Checked.Should().Be(SemanticCheck.On);
        stop.Name.Should().Be("Dark mode", "the name says what it is FOR, not its state");
    }

    /// <summary>Unlike a radio, a check keeps its own Tab stop: it is not one choice inside a
    /// composite, it IS the control. The button element is naturally focusable — what must not
    /// happen is the roving tabindex="-1" a radio gets.</summary>
    [Fact]
    public void ACheckKeepsItsOwnTabStop()
    {
        var checkbox = ControlOf(new Checkbox(false, () => { }, "Terms"));
        var toggle = ControlOf(new Switch(false, () => { }) { Label = "Dark mode" });

        checkbox.Attributes.GetValueOrDefault("tabindex").Should().NotBe("-1");
        toggle.Attributes.GetValueOrDefault("tabindex").Should().NotBe("-1");
        checkbox.Tag.Should().Be("button", "a button is focusable without any tabindex at all");
    }

    /// <summary>
    /// A trigger that OPENS something says so — aria-expanded on the accordion header, the
    /// select's field and the menu's trigger. A rotated chevron is paint; the attribute is the
    /// answer. And a plain button carries nothing: "controls no disclosure" and "closed" are
    /// different answers, the same null-versus-false line Selected draws.
    /// </summary>
    [Fact]
    public void ATriggerSaysWhetherItIsOpen_AndAPlainButtonSaysNothing()
    {
        // A plain Pressable lowers to a bare <button> with no role attribute, so these are found
        // by tag rather than through ControlOf.
        HtmlNode ButtonOf(VisualNode node) => Walk(Render(node)).Single(c => c.Tag == "button");
        var closed = ButtonOf(new Pressable(new Text("More", TypeRole.Label), () => { }, expanded: false));
        var open = ButtonOf(new Pressable(new Text("More", TypeRole.Label), () => { }, expanded: true));
        var plain = ButtonOf(new Pressable(new Text("Save", TypeRole.Label), () => { }));

        closed.Attributes["aria-expanded"].Should().Be("false");
        open.Attributes["aria-expanded"].Should().Be("true");
        plain.Attributes.Should().NotContainKey("aria-expanded");
    }

    /// <summary>The accordion is the live proof: its header states the section's state.</summary>
    [Fact]
    public void AnAccordionHeaderStatesItsSection()
    {
        var accordion = new Accordion([
            new AccordionItem("First") { Content = new Text("body", TypeRole.BodyM) },
            new AccordionItem("Second") { Content = new Text("body", TypeRole.BodyM) },
        ], openIndex: 0);

        var html = Render(accordion);
        var headers = Walk(html)
            .Where(node => node.Attributes.ContainsKey("aria-expanded"))
            .Select(node => node.Attributes["aria-expanded"])
            .ToList();

        headers.Should().Equal("true", "false");
    }

    /// <summary>
    /// The dialog says its NAME and, destructive, that it is an ALERT. Without the label a screen
    /// reader announces that a wall appeared but not which; without alertdialog a destructive
    /// confirm is announced politely, as if it could wait.
    /// </summary>
    [Fact]
    public void ADialogSaysItsNameAndADestructiveOneIsAnAlert()
    {
        HtmlNode LayerOf(Dialog dialog) =>
            Walk(Render(dialog)).Single(node => node.Attributes.ContainsKey("aria-modal"));
        // The layer is named by the title's part (#1613): its aria-labelledby names the element that holds the words.
        string NameOf(Dialog dialog)
        {
            var tree = Render(dialog);
            var layer = Walk(tree).Single(node => node.Attributes.ContainsKey("aria-modal"));
            layer.Attributes.ContainsKey("aria-label").Should().BeFalse("the layer states no label of its own");
            var named = Walk(tree).Single(node => node.Attributes.TryGetValue("id", out var id) && id == layer.Attributes["aria-labelledby"]);
            return string.Concat(Walk(named).Select(node => node.TextContent));
        }

        var confirm = LayerOf(new Dialog("Delete draft?", "This cannot be undone.",
        [
            new DialogAction("Cancel", Variant: Variant.Ghost),
            new DialogAction("Delete", Variant: Variant.Destructive),
        ]));
        confirm.Attributes["role"].Should().Be("alertdialog");
        NameOf(new Dialog("Delete draft?", "This cannot be undone.", [new DialogAction("OK")])).Should().Be("Delete draft?");

        var plain = LayerOf(new Dialog("Rename", "Pick a new name.",
        [
            new DialogAction("Cancel", Variant: Variant.Ghost),
            new DialogAction("Save"),
        ]));
        plain.Attributes["role"].Should().Be("dialog");
    }

    /// <summary>§10 initial focus: the SAFE action is the one that asks for the focus, so Enter pressed on
    /// reflex cancels instead of destroying. Exactly one button does.</summary>
    [Fact]
    public void TheSafeActionStandsInTheFocusNodeThatAsksForIt()
    {
        var html = Render(new Dialog("Delete draft?", "This cannot be undone.",
        [
            new DialogAction("Cancel", Variant: Variant.Ghost),
            new DialogAction("Delete", Variant: Variant.Destructive),
        ]));

        var asking = Walk(html).Where(node => node.Attributes.ContainsKey("data-eq-focus")).ToList();
        asking.Should().ContainSingle();
        Walk(asking[0]).Select(node => node.TextContent).Should().Contain("Cancel");
    }

    /// <summary>In the flow there is no layer to start: a page that shows a dialog keeps its own focus.</summary>
    [Fact]
    public void ADialogInTheFlow_AsksForNoFocus()
    {
        var html = Render(new InFlow(new Dialog("Delete draft?", "This cannot be undone.",
        [
            new DialogAction("Cancel", Variant: Variant.Ghost),
            new DialogAction("Delete", Variant: Variant.Destructive),
        ])));

        Walk(html).Where(node => node.Attributes.ContainsKey("data-eq-focus")).Should().BeEmpty();
        Walk(html).Select(node => node.TextContent).Should().Contain("Cancel");
    }

    /// <summary>
    /// A tab is the radio's mechanical twin — roving tabindex, ONE stop on the Tablist wrapper —
    /// but a tab is PICKED, not checked: aria-selected is its word, and aria-pressed never
    /// appears. The underline is paint; the attribute is the answer.
    /// </summary>
    [Fact]
    public void ATabStatesItsSelection_AndRovesUnderTheOneStop()
    {
        var html = Render(new Tabs(["Overview", "Settings"], selected: 1, onSelect: _ => { }));

        var tabs = Walk(html)
            .Where(node => node.Attributes.GetValueOrDefault("role") == "tab")
            .ToList();

        tabs.Should().HaveCount(2);
        tabs.Select(tab => tab.Attributes["aria-selected"]).Should().Equal("false", "true");
        tabs.Should().OnlyContain(tab => tab.Attributes["tabindex"] == "-1",
            "the Tablist wrapper is the one Tab stop; arrows do the walking");
        tabs.Should().OnlyContain(tab => !tab.Attributes.ContainsKey("aria-pressed"),
            "picked-ness is not pressed-ness");
    }

    /// <summary>
    /// The full combobox pattern on the Select, in one render: the FIELD is the combobox
    /// (haspopup/controls/activedescendant ride the trigger, focus never leaves it), the panel is
    /// a listbox of numbered options, the committed choice says aria-selected, and the keyboard
    /// highlight — otherwise just paint — is stated as aria-activedescendant.
    /// </summary>
    [Fact]
    public void AnOpenSelectSpeaksTheWholeComboboxPattern()
    {
        var select = new Select(["Small", "Medium", "Large"], selectedIndex: 1, onChanged: _ => { });
        Press(Render(select));   // open through the field's own toggle

        var nodes = Walk(Render(select)).ToList();

        var combobox = nodes.Single(node => node.Attributes.GetValueOrDefault("role") == "combobox");
        var listbox = nodes.Single(node => node.Attributes.GetValueOrDefault("role") == "listbox");
        var options = nodes.Where(node => node.Attributes.GetValueOrDefault("role") == "option").ToList();

        combobox.Attributes["aria-haspopup"].Should().Be("listbox");
        combobox.Attributes["aria-controls"].Should().Be(listbox.Attributes["id"]);
        options.Should().HaveCount(3);
        // Tree order is the id order on both producers; the check glyph is paint, aria-selected
        // is the answer.
        options.Select(option => option.Attributes["id"])
            .Should().Equal($"{listbox.Attributes["id"]}-0", $"{listbox.Attributes["id"]}-1",
                $"{listbox.Attributes["id"]}-2");
        options.Select(option => option.Attributes["aria-selected"])
            .Should().Equal("false", "true", "false");
        combobox.Attributes["aria-activedescendant"].Should().Be(options[1].Attributes["id"],
            "the highlight opens on the committed choice");
    }

    /// <summary>
    /// A field that anchors a listbox, the code editor's go-to field (#1083): its TEXT CONTROL is the
    /// combobox, since the keyboard stays there while the arrows walk the list, and a screen reader follows
    /// an aria-activedescendant only on the focused element. On the field's shell it heard nothing move.
    /// </summary>
    [Fact]
    public void AFieldThatAnchorsAListbox_IsTheComboboxInItsTextControl()
    {
        var panel = new Column(gap: 0);
        panel.Add(new Pressable(new Text("Ledger", TypeRole.Label), () => { }, role: PressableRole.Option));
        panel.Add(new Pressable(new Text("Balance", TypeRole.Label), () => { },
            role: PressableRole.Option,
            selected: true));
        var field = new Box(new BoxStyle { Width = SizeValue.Fill }, new TextEntry("@", label: "Go to"));

        var nodes = Walk(Render(new Anchored(field, panel,
            open: true,
            panelRole: AnchorPanelRole.Listbox,
            activeIndex: 1))).ToList();

        var combobox = nodes.Single(node => node.Attributes.GetValueOrDefault("role") == "combobox");
        var listbox = nodes.Single(node => node.Attributes.GetValueOrDefault("role") == "listbox");
        combobox.Tag.Should().Be("input");
        combobox.Attributes["aria-haspopup"].Should().Be("listbox");
        combobox.Attributes["aria-controls"].Should().Be(listbox.Attributes["id"]);
        combobox.Attributes["aria-activedescendant"].Should().Be($"{listbox.Attributes["id"]}-1");
        combobox.Attributes["aria-expanded"].Should().Be("true", "a combobox says whether its list shows (Copilot on #1091)");
        Walk(Render(new Anchored(field, panel, panelRole: AnchorPanelRole.Listbox)))
            .Single(node => node.Attributes.GetValueOrDefault("role") == "combobox")
            .Attributes["aria-expanded"].Should().Be("false");
    }

    /// <summary>The menu half: role=menu with numbered menuitems (the DISABLED one included — a
    /// bare box would make the menu read as having fewer commands than the screen shows), and
    /// haspopup=menu on a trigger that stays a plain button.</summary>
    [Fact]
    public void AnOpenMenuSpeaksTheMenuPattern_DisabledItemsIncluded()
    {
        var menu = new Menu(new Text("Actions", TypeRole.Label),
        [
            new MenuItem("Rename"),
            new MenuItem("Duplicate") { Disabled = true },
            new MenuItem("Delete") { Destructive = true },
        ], _ => { });
        Press(Render(menu));   // open through the trigger's press

        var nodes = Walk(Render(menu)).ToList();

        var panel = nodes.Single(node => node.Attributes.GetValueOrDefault("role") == "menu");
        var items = nodes.Where(node => node.Attributes.GetValueOrDefault("role") == "menuitem").ToList();
        var trigger = nodes.Single(node => node.Attributes.ContainsKey("aria-haspopup"));

        items.Should().HaveCount(3, "the disabled command is still a command");
        // It may not take the keyboard, so it says it is disabled and is no disabled button, whose press a browser gives
        // nobody to cancel (#1122).
        items[1].Attributes["aria-disabled"].Should().Be("true");
        items[1].Attributes.Should().NotContainKey("disabled");
        trigger.Attributes["aria-haspopup"].Should().Be("menu");
        trigger.Attributes.GetValueOrDefault("role").Should().NotBe("combobox",
            "a menu trigger stays a button; only a listbox anchor becomes the combobox");
        trigger.Attributes["aria-activedescendant"].Should().Be($"{panel.Attributes["id"]}-0",
            "the highlight opens on the first enabled item");
    }

    /// <summary>Fires the FIRST clickable button in the rendered tree — the trigger's toggle on
    /// both components.</summary>
    private static void Press(HtmlNode html)
    {
        var button = Walk(html).First(node => node.Tag == "button" && node.Events.ContainsKey("click"));
        ((Action)button.Events["click"])();
    }
}
