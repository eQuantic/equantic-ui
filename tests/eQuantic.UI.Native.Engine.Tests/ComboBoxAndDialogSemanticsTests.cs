using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A combobox's trigger and a dialog reach the native tree as what they are (#501), where they
/// reached it as a button that happened to expand and as a plain group with a name. The web says
/// <c>combobox</c> for the pressable a listbox panel hangs from, and <c>dialog</c> or
/// <c>alertdialog</c> for an open modal layer, and so does this tree now.
/// <para>
/// The other half is what must NOT become a dialog. Photon opens every anchored panel in a layer of
/// its own, which the web does not have, and that layer was modal by default: it read as an unnamed
/// group in front of every open menu and select, and would have read as a dialog the moment a modal
/// layer became one. The layer is a dialog only when its panel is one, the date picker's calendar,
/// as the web's panel is.
/// </para>
/// </summary>
public class ComboBoxAndDialogSemanticsTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static PhotonHost Render(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, ThemeMode.Light, 400, 600);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    /// <summary>Presses the one control that discloses something, then lays the next frame out.</summary>
    private static void Open(PhotonHost host)
    {
        var trigger = host.Semantics().Single(node => node.Expanded is not null);
        host.Activate(trigger.Id).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 16);
    }

    private static readonly SemanticRole[] Dialogs = [SemanticRole.Dialog, SemanticRole.AlertDialog];

    [Fact]
    public void ASelectsFieldIsAComboBoxThatSaysWhetherItsListIsOpen()
    {
        var host = Render(new Select(["Lisbon", "Porto"], 0, _ => { }));

        var closed = host.Semantics().Should().ContainSingle().Subject;
        closed.Role.Should().Be(SemanticRole.ComboBox, "the field a listbox hangs from is the combobox, the web's own rule");
        closed.Label.Should().BeEmpty("a Select has no label, and a combobox is never named from what it shows (#1328)");
        closed.Value.Should().Be("Lisbon", "the choice it shows is its value, as on the web");
        closed.Expanded.Should().BeFalse();
        closed.Checked.Should().BeNull("a combobox carries no check");
        closed.Selected.Should().BeNull("and no pick of its own; its options carry those");

        Open(host);

        host.Semantics().Select(node => (node.Role, node.Label)).Should().Equal(
            [(SemanticRole.ComboBox, ""), (SemanticRole.Button, "Dismiss"),
             (SemanticRole.Option, "Lisbon"), (SemanticRole.Option, "Porto")],
            "the open list follows the field with nothing announced between them but the scrim the "
            + "web emits too, and in particular no layer: a listbox is no dialog to anyone");
        host.Semantics()[0].Expanded.Should().BeTrue();
        host.Semantics().Where(node => node.Role == SemanticRole.Option).Select(option => option.Selected)
            .Should().Equal([true, false]);
    }

    /// <summary>
    /// A select names its combobox by its title (#1838, #2061): the combobox is announced by the title's words, with the
    /// choice it shows as its value, and the title is read where it stands, as a field's is. With the title left to the
    /// form, nothing is drawn above the field and its semantic label names it. A title of nothing but spaces is none
    /// (#1988). A combobox is never named from its content, so before the label a select had no name on any target.
    /// </summary>
    [Theory]
    [InlineData("City", null, false, "City", true)]
    [InlineData("City", "Destination city", true, "Destination city", false)]
    [InlineData("   ", null, false, "", false)]
    public void ASelect_IsAComboBoxNamedByItsTitle_WithItsChoiceAsItsValue(string title, string? semanticLabel, bool hidden,
        string named, bool drawn)
    {
        var host = Render(new Select(["Lisbon", "Porto"], 0, _ => { }, title: title, semanticLabel: semanticLabel)
        {
            TitleHidden = hidden,
        });

        var stops = host.Semantics();
        stops.Where(stop => stop.Role == SemanticRole.StaticText).Select(stop => stop.Label).Should()
            .Equal(drawn ? [title] : [], "a drawn title is read where it stands, and names the combobox");
        var field = stops.Should().ContainSingle(stop => stop.Role != SemanticRole.StaticText).Subject;
        field.Role.Should().Be(SemanticRole.ComboBox);
        field.Label.Should().Be(named);
        field.Value.Should().Be("Lisbon", "the choice the field shows is its value");
        // What is drawn above the field: the label's own line, or nothing at all.
        var labels = Texts(host.LastFrame!.Root).Where(text => text != "Lisbon").ToList();
        if (drawn) labels.Should().Equal([title], "the title is drawn above the field");
        else labels.Should().BeEmpty("nothing is drawn above the field: the form draws its own label, or there is none");

        // The web draws the same: the text the realized page holds, beside the name the parity suite compares.
        using var web = new ComponentTester(Theme, width: 400);
        web.Pump(new Select(["Lisbon", "Porto"], 0, _ => { }, title: title, semanticLabel: semanticLabel) { TitleHidden = hidden });
        var drawnOnTheWeb = System.Text.RegularExpressions.Regex.Matches(web.Html, ">([^<]+)<").Select(match => match.Groups[1].Value)
            .Where(text => text != "Lisbon").ToList();
        if (drawn) drawnOnTheWeb.Should().Equal([title], "the web draws the title above the field too");
        else drawnOnTheWeb.Should().BeEmpty("the web draws nothing above the field either");
    }

    private static IEnumerable<string> Texts(LayoutNode node)
    {
        if (node.Source is Text { Content: var content }) yield return content;
        foreach (var child in node.Children)
            foreach (var text in Texts(child))
                yield return text;
    }

    /// <summary>A grouped Select's open list names each group and then walks into it (#677): the
    /// group, named by the heading a person sees, then its options; the web's <c>role="group"</c>
    /// reads the same.</summary>
    [Fact]
    public void AGroupedSelectsListNamesEachGroupBeforeItsOptions()
    {
        var host = Render(new Select(["Lisboa"], 0, _ => { }, groups: [new OptionGroup("A seguir", ["Braga"])]));

        Open(host);

        host.Semantics().Select(node => (node.Role, node.Label)).Should().Equal(
            [(SemanticRole.ComboBox, ""), (SemanticRole.Button, "Dismiss"),
             (SemanticRole.Option, "Lisboa"), (SemanticRole.Group, "A seguir"), (SemanticRole.Option, "Braga")],
            "the heading is the group's name, read once: as the group, never again as text");
        host.Semantics().Where(node => node.Role == SemanticRole.Option).Select(option => option.Selected)
            .Should().Equal([true, false]);
    }

    /// <summary>A group with no name wraps nothing: its options read as ungrouped, with no heading.</summary>
    [Fact]
    public void AGroupWithNoNameReadsAsUngroupedOptions()
    {
        var host = Render(new Select(groups: [new OptionGroup("", ["Braga", "Faro"])]));

        Open(host);

        host.Semantics().SkipWhile(node => node.Role != SemanticRole.Option).Select(node => (node.Role, node.Label))
            .Should().Equal([(SemanticRole.Option, "Braga"), (SemanticRole.Option, "Faro")]);
    }

    /// <summary>A group it cannot name or has nothing in wraps no Group and draws no heading, here as
    /// on the web: the whole reading holds no Group, and no stop says the empty group's name.</summary>
    [Fact]
    public void ASelectWrapsNoGroupItCannotNameOrFill()
    {
        var host = Render(new Select(groups:
            [new OptionGroup("", ["Braga"]), new OptionGroup(" ", ["Faro"]), new OptionGroup("Empty", [])]));

        Open(host);

        host.Semantics().Should().NotContain(node => node.Role == SemanticRole.Group);
        host.Semantics().Should().NotContain(node => node.Label == "Empty");
        host.Semantics().Where(node => node.Role == SemanticRole.Option).Select(node => node.Label)
            .Should().Equal("Braga", "Faro");
    }

    /// <summary>The row index runs across the groups: only the third option is the selected one.</summary>
    [Fact]
    public void TheSelectedRowIsOneAcrossTheGroups()
    {
        var host = Render(new Select(selectedIndex: 2, onChanged: _ => { }, groups:
            [new OptionGroup("Open", ["Lisboa", "Porto"]), new OptionGroup("Next", ["Braga"])]));

        Open(host);

        host.Semantics().Where(node => node.Role == SemanticRole.Option).Select(node => node.Selected)
            .Should().Equal([false, false, true]);
    }

    /// <summary>A paragraph with a linked run is read whatever ExcludeFromSemantics says; one with styled
    /// runs and no link stays hidden.</summary>
    [Fact]
    public void AnExcludedParagraphIsReadOnlyWhenARunLinks()
    {
        var linked = new Text("", TypeRole.BodyM)
        {
            ExcludeFromSemantics = true,
            Spans = [new TextRun("See "), new TextRun("terms") { Destination = "/terms" }],
        };
        var unlinked = new Text("", TypeRole.BodyM)
        {
            ExcludeFromSemantics = true,
            Spans = [new TextRun("See "), new TextRun("terms")],
        };

        Render(linked).Semantics().Should().Contain(node => node.Role == SemanticRole.StaticText)
            .And.Contain(node => node.Role == SemanticRole.Link);
        Render(unlinked).Semantics().Should().BeEmpty();
    }

    /// <summary>A Group outside a Select: one stop named by its label, then what it holds, with the
    /// bounds of what it holds.</summary>
    [Fact]
    public void AGroupIsNamedAndThenWalkedInto()
    {
        var column = new Column(gap: 8);
        column.Add(new Text("Delivery", TypeRole.BodyM));
        column.Add(new Checkbox(true, () => { }));
        var host = Render(new Group(column) { Label = "Shipping" });

        var semantics = host.Semantics();
        semantics.Select(node => node.Role).Should().Equal(
            [SemanticRole.Group, SemanticRole.StaticText, SemanticRole.Checkbox]);
        semantics[0].Label.Should().Be("Shipping");
        semantics[1].Label.Should().Be("Delivery");

        var nameless = new Column(gap: 8);
        nameless.Add(new Text("Delivery", TypeRole.BodyM));
        Render(new Group(nameless)).Semantics().Select(node => node.Role).Should().Equal(
            [SemanticRole.Group, SemanticRole.StaticText], "a Group is a group, named or not, as on the web");
    }

    /// <summary>A control whose content holds a text drawn and never read is named WITHOUT it, on both
    /// targets: the web's aria-hidden drops it from the button's name, and Photon's derived name drops
    /// it too.</summary>
    [Fact]
    public void AControlIsNamedWithoutTheTextItsReaderPassesOver_OnBothTargets()
    {
        static VisualNode Control()
        {
            var row = new Row(gap: 4);
            row.Add(new Text("Shipping", TypeRole.Caption) { ExcludeFromSemantics = true });
            row.Add(new Text("Free", TypeRole.BodyM));
            return new Pressable(row, () => { });
        }

        using var web = new eQuantic.UI.Testing.ComponentTester(Theme);
        web.Pump(Control());

        web.Semantics.Single(stop => stop.Role == SemanticRole.Button).Name.Should().Be("Free");
        Render(Control()).Semantics().Single(node => node.Role == SemanticRole.Button).Label.Should().Be("Free");
    }

    [Fact]
    public void ATimePickersTriggerIsAComboBoxToo()
    {
        var host = Render(new TimePicker(new TimeOnly(9, 30), _ => { }, semanticLabel: "Arrival"));

        host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.ComboBox)
            .Which.Should().Match<SemanticNode>(field => field.Label == "Arrival" && field.Expanded == false);
        host.Semantics().Should().NotContain(node => node.Role == SemanticRole.Button);
    }

    /// <summary>A MENU's trigger is a button on the web, one that says it has a popup, and so it
    /// stays here: only a LISTBOX makes its anchor the combobox. Its open menu is no dialog either.</summary>
    [Fact]
    public void AMenusTriggerStaysAButtonThatExpands()
    {
        var host = Render(new Menu(new Button("More"), [new MenuItem("Rename"), new MenuItem("Delete")], _ => { }));

        host.Semantics().Should().ContainSingle()
            .Which.Should().Match<SemanticNode>(trigger => trigger.Role == SemanticRole.Button
                && trigger.Label == "More" && trigger.Expanded == false);

        Open(host);

        host.Semantics().Select(node => node.Role).Should().Equal(
            [SemanticRole.Button, SemanticRole.Button, SemanticRole.MenuItem, SemanticRole.MenuItem],
            "the trigger, the scrim and the two items, and no layer in front of them: the unnamed "
            + "group the menu's layer used to announce was nothing the web says");
    }

    /// <summary>The one anchored panel that IS a dialog on the web: the calendar a date picker opens,
    /// whose focus moves inside it. Its opener stays a button, as the web's
    /// <c>aria-haspopup="dialog"</c> button is.</summary>
    [Fact]
    public void ADatePickersCalendarIsADialog()
    {
        var host = Render(new DatePicker(new DateOnly(2026, 7, 17), _ => { }, title: "Departure"));
        host.Semantics().Should().NotContain(node => Dialogs.Contains(node.Role));

        Open(host);

        var semantics = host.Semantics();
        semantics.Should().ContainSingle(node => node.Role == SemanticRole.Dialog,
            "the panel the focus moves into is a dialog, on the web and here");
        semantics.Single(node => node.Expanded is not null).Role.Should().Be(SemanticRole.Button,
            "a dialog's opener is a button, not a combobox");
        semantics.SkipWhile(node => node.Role != SemanticRole.Dialog).Skip(1)
            .Should().Contain(node => node.Role == SemanticRole.GridCell,
                "and what it holds, the calendar's days, follows it");
    }

    [Fact]
    public void AModalLayerIsADialogNamedByItsLabel()
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Text("Cards", TypeRole.Title));
        page.Add(new Overlay(new Text("Are you sure?", TypeRole.BodyM), label: "Confirm"));

        var semantics = Render(page).Semantics();

        semantics.Select(node => (node.Role, node.Label)).Should().Equal(
            [(SemanticRole.StaticText, "Cards"), (SemanticRole.Dialog, "Confirm"),
             (SemanticRole.StaticText, "Are you sure?")],
            "the page, then the dialog by its name, then what the dialog holds: role=\"dialog\" with "
            + "aria-label on the web, and a plain group with that name here until #501");
    }

    /// <summary>The Dialog component is a modal layer named by its title, and a destructive confirm
    /// INTERRUPTS: the web's <c>alertdialog</c>, which has its own words on AppKit and Android.</summary>
    [Theory]
    [InlineData(Variant.Destructive, SemanticRole.AlertDialog)]
    [InlineData(Variant.Primary, SemanticRole.Dialog)]
    public void ADialogIsADialogAndADestructiveConfirmAnAlertDialog(Variant confirm, SemanticRole expected)
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Dialog("Delete card?", "It cannot be undone.",
            [new DialogAction("Keep", null, Variant.Ghost), new DialogAction("Delete", null, confirm)]));

        var semantics = Render(page).Semantics();

        semantics.Should().ContainSingle(node => Dialogs.Contains(node.Role))
            .Which.Should().Match<SemanticNode>(dialog => dialog.Role == expected && dialog.Label == "Delete card?");
        semantics.SkipWhile(node => !Dialogs.Contains(node.Role)).Skip(1).Select(node => node.Label)
            .Should().Contain(["Delete card?", "It cannot be undone.", "Keep", "Delete"],
                "the dialog is walked into, its title, body and actions after it");
    }

    /// <summary>A toast's layer is NOT modal, on either target: it is no dialog, and its live
    /// region is what speaks for it.</summary>
    [Fact]
    public void AToastIsNoDialog()
    {
        var semantics = Render(new Toast("Card removed", Variant.Info, "Undo", () => { })).Semantics();

        semantics.Should().NotContain(node => Dialogs.Contains(node.Role));
        semantics.Should().Contain(node => node.Role == SemanticRole.Group && node.Live != null);
    }

    /// <summary>
    /// Only the pressable the anchor IS becomes the combobox, the web's rule too: the role rides the
    /// anchor's ROOT. A component written as the anchor reaches the pressable it builds, the way the
    /// web reaches the element it lowers to, and so does a wrapper that holds only the pressable; a
    /// pressable INSIDE an anchor that is a row of two stays a button; and an anchor whose panel is a
    /// menu is a button that expands.
    /// </summary>
    [Fact]
    public void OnlyThePressableAnAnchorIsBecomesTheComboBox()
    {
        var list = new Text("the list", TypeRole.BodyM);

        var asComponent = Render(new Anchored(new Button("Pick"), list, panelRole: AnchorPanelRole.Listbox));
        asComponent.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.ComboBox)
            .Which.Value.Should().Be("Pick");

        var sized = new Box(new BoxStyle { Width = 200 },
            new Pressable(new Text("Size", TypeRole.Label), () => { }) { Expanded = false });
        var wrapped = Render(new Anchored(sized, list, panelRole: AnchorPanelRole.Listbox));
        wrapped.Semantics().Should().ContainSingle()
            .Which.Should().Match<SemanticNode>(field => field.Role == SemanticRole.ComboBox && field.Value == "Size",
                "a box that only sizes the trigger is not what a reader meets in its place");

        var row = new Row(gap: Space.S2);
        row.Add(new Pressable(new Text("A", TypeRole.Label), () => { }));
        row.Add(new Pressable(new Text("B", TypeRole.Label), () => { }));
        var inside = Render(new Anchored(row, list, panelRole: AnchorPanelRole.Listbox));
        inside.Semantics().Select(node => node.Role).Should().Equal([SemanticRole.Button, SemanticRole.Button]);

        var menu = Render(new Anchored(new Pressable(new Text("Menu", TypeRole.Label), () => { }) { Expanded = false },
            list,
            panelRole: AnchorPanelRole.Menu));
        menu.Semantics().Should().ContainSingle().Which.Role.Should().Be(SemanticRole.Button);

        var tipped = Render(new Anchored(
            new Tooltip(new Pressable(new Text("Size", TypeRole.Label), () => { }) { Expanded = false }, "Choose a size"),
            list,
            panelRole: AnchorPanelRole.Listbox));
        tipped.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.ComboBox,
            "a tooltip's own Anchored hangs no panel a reader walks into, so it wraps the trigger like a box");
    }

    /// <summary>A DISABLED Select or TimePicker is still the combobox, one that says it is disabled
    /// and closed: its field was a plain box, static text to every reader, its role and state gone.</summary>
    [Fact]
    public void ADisabledSelectAndTimePickerStayComboBoxesThatSayTheyAreDisabled()
    {
        Render(new Select(["Lisbon", "Porto"], 0, _ => { }) { Disabled = true }).Semantics().Should().ContainSingle()
            .Which.Should().Match<SemanticNode>(field => field.Role == SemanticRole.ComboBox
                && field.Disabled && field.Expanded == false && field.Label == "" && field.Value == "Lisbon");
        Render(new TimePicker(new TimeOnly(9, 30), _ => { }, semanticLabel: "Arrival") { Disabled = true }).Semantics()
            .Should().ContainSingle(node => node.Role == SemanticRole.ComboBox)
            .Which.Should().Match<SemanticNode>(field => field.Disabled && field.Label == "Arrival");
    }

    /// <summary>
    /// A combobox an author LABELLED is named by the label, and what its field shows is its value,
    /// as a select-only combobox's content is on the web: "Country, Brazil", never "Country" alone.
    /// Unlabelled, it has no name and what it shows is still its value, as the web reads it (#1328).
    /// </summary>
    [Fact]
    public void ALabelledComboBoxSaysTheChoiceItShowsAsItsValue()
    {
        var list = new Text("the list", TypeRole.BodyM);
        var host = Render(new Anchored(
            new Pressable(new Text("Brazil", TypeRole.Label), () => { }) { Label = "Country", Expanded = false },
            list,
            panelRole: AnchorPanelRole.Listbox));

        host.Semantics().Should().ContainSingle()
            .Which.Should().Match<SemanticNode>(field => field.Role == SemanticRole.ComboBox
                && field.Label == "Country" && field.Value == "Brazil");

        Render(new Select(["Lisbon", "Porto"], 0, _ => { })).Semantics().Should().ContainSingle()
            .Which.Should().Match<SemanticNode>(field => field.Label == "" && field.Value == "Lisbon",
                "unlabelled, the choice it shows is its value and not a name it does not have");
    }
}
