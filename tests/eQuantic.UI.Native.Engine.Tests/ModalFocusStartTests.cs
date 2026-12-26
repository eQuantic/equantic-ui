using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Where a modal layer starts, and what an app says as one opens or closes, through the host (#1899). The rules are the
/// manager's, held case by case in <c>focus-traversal.fixture.json</c> on both targets; these are the frames that hand
/// it the layers. The web's twin is <c>modal-focus.spec.ts</c>.
/// </summary>
public class ModalFocusStartTests
{
    private static Pressable Button(string label, Action? pressed = null) =>
        new(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(24) }), pressed ?? (() => { }))
        {
            Label = label,
        };

    /// <summary>A control of an app's own: a component around the press.</summary>
    private sealed class OwnControl(string label) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Button(label);
    }

    /// <summary>A page the cases build by hand, and rebuild with <see cref="Change"/>.</summary>
    private sealed class Page(Func<Page, VisualNode> build) : StatefulComponent
    {
        /// <summary>Which step of the case the page shows.</summary>
        public int Step { get; private set; }

        public void Change(int step) => SetState(() => Step = step);

        public override VisualNode Build(ComponentContext context) => build(this);
    }

    private static Column Controls(params VisualNode?[] controls)
    {
        var column = new Column(gap: 4);
        foreach (var control in controls)
            if (control is not null) column.Add(control);
        return column;
    }

    private static Stack Layers(params VisualNode?[] layers)
    {
        var stack = new Stack();
        foreach (var layer in layers)
            if (layer is not null) stack.Add(layer);
        return stack;
    }

    private static void Settle(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
    }

    /// <summary>The host over a page, with the keyboard on the control named <paramref name="label"/>.</summary>
    private static PhotonHost FocusedOn(string label, Func<Page, VisualNode> build)
    {
        var host = new PhotonHost(new Page(build), PhotonTheme.Instance, TestSettings.Light, 600, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };
        Settle(host);
        for (var i = 0; i < 6 && host.Focused?.Label != label; i++) Press(host, "Tab");
        (host.Focused?.Label).Should().Be(label);
        return host;
    }

    /// <summary>The words on the dialog's button the focus is on: a button is a box around the row its child is drawn in.</summary>
    private static string? Said(PhotonHost host) =>
        host.Focused?.Child is Box { Child: Row row } ? row.Children.OfType<Text>().Single().PlainContent : null;

    private static void Press(PhotonHost host, string key)
    {
        host.KeyDown(key).Should().BeTrue();
        Settle(host);
    }

    [Theory]
    [InlineData("link")]
    [InlineData("a control of the app's own")]
    [InlineData("text field")]
    public void ALayerStartsOnTheControlInItsAutofocus_WhateverKindItIs(string kind)
    {
        var second = new FocusNode();
        VisualNode control = kind switch
        {
            "link" => new Link("/terms", new Text("Terms")),
            "text field" => new TextInput(""),
            _ => new OwnControl("Own"),
        };
        var host = FocusedOn("Open", page => Layers(
            Controls(Button("Open", () => page.Change(1))),
            page.Step == 0 ? null : new Overlay(Controls(Button("First"), new Focus(control, second, autofocus: true), Button("Last")))));

        Press(host, "Enter");

        second.HasFocus.Should().BeTrue("the layer starts on the control its autofocus is around, not on its first one");
    }

    [Fact]
    public void ALayerThatTakesTheFirstOnesPlace_GivesTheFocusBackToWhatOpenedTheFirst()
    {
        var host = FocusedOn("Open", page => Layers(
            Controls(Button("Before"), Button("Open", () => page.Change(1))),
            page.Step == 1 ? new Overlay(Button("Next", () => page.Change(2))) { Key = "one" } : null,
            page.Step == 2 ? new Overlay(Button("Done", () => page.Change(0))) { Key = "two" } : null));

        Press(host, "Enter");
        (host.Focused?.Label).Should().Be("Next");
        Press(host, "Enter");
        (host.Focused?.Label).Should().Be("Done");
        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("Open");
    }

    [Fact]
    public void ADialogWithAnAutofocusedField_StartsInTheField_NotOnItsSafeAction()
    {
        var text = "";
        var host = FocusedOn("Rename", page => Layers(
            Controls(Button("Rename", () => page.Change(1))),
            page.Step == 0
                ? null
                : new Dialog("Rename the card", new Focus(new TextEntry(text, value => text = value), autofocus: true),
                    [new DialogAction("Cancel", () => page.Change(0), Variant.Ghost), new DialogAction("Save", () => page.Change(0))])));

        Press(host, "Enter");
        host.TextInput("a");

        text.Should().Be("a", "what is typed goes in the field the app asked for");
    }

    [Fact]
    public void AWizardsStepWithAnAutofocusedField_GivesTheFocusBackToWhatOpenedTheFirst()
    {
        var host = FocusedOn("Open", page => Layers(
            Controls(Button("Before"), Button("Open", () => page.Change(1))),
            page.Step == 1 ? new Overlay(Button("Next", () => page.Change(2))) { Key = "one" } : null,
            page.Step == 2
                ? new Overlay(Controls(new Focus(new TextEntry("", _ => { }), autofocus: true), Button("Done", () => page.Change(0)))) { Key = "two" }
                : null));

        Press(host, "Enter");
        Press(host, "Enter");
        Press(host, "Tab");
        (host.Focused?.Label).Should().Be("Done", "Tab goes on from the field");
        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("Open");
    }

    [Fact]
    public void TwoDialogsOpenedByOneChange_EachStartOnTheirSafeAction_TheLowerOnceTheUpperHasClosed()
    {
        static Dialog Asking(string title, string safe, Action close) => new(title, "It goes for good.",
            [new DialogAction("Delete", Variant: Variant.Destructive), new DialogAction(safe, close, Variant.Ghost)]);
        var host = FocusedOn("Open", page => Layers(
            Controls(Button("Open", () => page.Change(1)), Button("Beside")),
            page.Step is 1 or 2 ? Asking("Delete the board?", "Keep the board", () => page.Change(3)) : null,
            page.Step == 1 ? Asking("Delete the card?", "Keep the card", () => page.Change(2)) : null));

        Press(host, "Enter");
        Said(host).Should().Be("Keep the card");
        Press(host, "Enter");
        Said(host).Should().Be("Keep the board", "the lower one starts where it says, not on its first control");
        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("Open");
    }

    [Theory]
    [InlineData(1, "the change that opens the layer disables it")]
    [InlineData(2, "a change made while the layer is open disables it")]
    public void AnOpenerDisabledWhileItsLayerIsOpen_GetsTheFocusBack_WhereverItStandsThen(int disabledFrom, string because)
    {
        var host = FocusedOn("Send", page => Layers(
            Controls(page.Step == 3 ? Button("Sent") : null, Button("Before"),
                new Pressable(Button("Send").Child, () => page.Change(1))
                {
                    Label = "Send", Disabled = page.Step >= disabledFrom && page.Step < 3, Key = "send",
                },
                Button("After")),
            page.Step is 1 or 2
                ? new Overlay(Button(page.Step == 1 ? "Yes" : "Close", () => page.Change(page.Step + 1)))
                : null));

        Press(host, "Enter");
        (host.Focused?.Label).Should().Be("Yes");
        Press(host, "Enter");
        Press(host, "Enter");

        host.Semantics().Should().Contain(node => node.Label == "Sent", "the layer closed, with a row added above");
        (host.Focused?.Label).Should().Be("Send", because);
        host.FocusVisible.Should().BeTrue("the ring is back as it showed when the layer opened");
    }

    [Fact]
    public void AnOpenerTheChangeThatOpensItsLayerDisablesForGood_GivesTheControlAtItsPlace()
    {
        var host = FocusedOn("Send", page => Layers(
            Controls(Button("Before"), new Pressable(Button("Send").Child, () => page.Change(1)) { Label = "Send", Disabled = page.Step > 0 },
                Button("After")),
            page.Step == 1 ? new Overlay(Button("Yes", () => page.Change(2))) : null));

        Press(host, "Enter");
        (host.Focused?.Label).Should().Be("Yes");
        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("After");
    }

    [Fact]
    public void AnOpenerThatBecameDisabled_GivesTheControlAtItsPlace()
    {
        var host = FocusedOn("Send", page => Layers(
            Controls(Button("Before"), new Pressable(Button("Send").Child, () => page.Change(1)) { Label = "Send", Disabled = page.Step == 2 },
                Button("After")),
            page.Step == 1 ? new Overlay(Button("Yes", () => page.Change(2))) : null));

        Press(host, "Enter");
        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("After");
    }

    [Fact]
    public void AControlDisabledAsItsPanelStopsBeingModal_GivesNoPlaceToADialogOpenedLater()
    {
        // The panel's Pin docks it: the panel stays on screen and holds the keyboard no more, and Pin, disabled by its own
        // press, keeps the host's focus while nothing had it before the panel.
        Page shown = null!;
        var host = FocusedOn("Pin", page =>
        {
            shown = page;
            return Layers(
                Controls(Button("One"), Button("Two"), Button("Three")),
                new Overlay(Controls(Button("Filter"),
                    new Pressable(Button("Pin").Child, () => page.Change(1)) { Label = "Pin", Disabled = page.Step > 0 }),
                    modal: page.Step == 0),
                page.Step == 2 ? new Overlay(Button("Close", () => page.Change(3))) : null);
        });

        Press(host, "Enter");
        host.FocusedId.Should().NotBeNull("the panel is still there, and Pin with it");
        shown.Change(2);
        Settle(host);
        (host.Focused?.Label).Should().Be("Close");
        Press(host, "Enter");

        host.FocusedId.Should().BeNull("Pin's place was counted in the panel, and is no place of the page's");
    }

    [Fact]
    public void ARequestMadeAsTheLayerCloses_WinsOverTheReturn()
    {
        var after = new FocusNode();
        var host = FocusedOn("Open", page => Layers(
            Controls(Button("Open", () => page.Change(1)), Button("Between"), new Focus(Button("After"), after)),
            page.Step == 0 ? null : new Overlay(Button("Go on", () =>
            {
                page.Change(0);
                after.RequestFocus();
            }))));

        Press(host, "Enter");
        (host.Focused?.Label).Should().Be("Go on");
        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("After");
    }

    [Fact]
    public void ADialogDrawnInTheFlow_LeavesThePagesFocusWhereItIs()
    {
        var host = FocusedOn("Show", page => Controls(
            Button("Show", () => page.Change(1)),
            page.Step == 0
                ? new Text("Nothing yet")
                : new InFlow(new Dialog("Delete the card?", "It goes for good.",
                    [new DialogAction("Keep", Variant: Variant.Ghost), new DialogAction("Delete", Variant: Variant.Destructive)]))));

        Press(host, "Enter");

        (host.Focused?.Label).Should().Be("Show", "a dialog in the flow is no layer, and asks for nothing");
    }
}
