using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The one place a role's native answers can be READ by a test — which is the whole reason
/// <see cref="NativeRole"/> exists. The three bridges held those answers before, in
/// <c>net10.0-ios</c> and <c>net10.0-android</c> assemblies no test project can reference, behind
/// switches that ended in a catch-all spelled exactly like the
/// <see cref="SemanticRole.StaticText"/> row (#249).
/// <para>
/// The compiler is the first instrument and this is the second: appending a role with no row fails
/// the BUILD by name (CS8509). What is left for a test is everything the compiler cannot see — that
/// the row somebody wrote actually says something, and that it does not say the one thing a missing
/// row used to say.
/// </para>
/// </summary>
public class NativeRoleTests
{
    private static SemanticRole[] AllRoles => Enum.GetValues<SemanticRole>();

    /// <summary>
    /// The defect itself. A role with no arm was announced as a paragraph on all three targets, and
    /// nothing could tell that apart from a role deliberately mapped to one — so the rule is that
    /// only <see cref="SemanticRole.StaticText"/> may claim static text, on every target at once.
    /// </summary>
    [Fact]
    public void NoRoleButStaticTextIsAnnouncedAsStaticText()
    {
        var scanned = 0;
        foreach (var role in AllRoles)
        {
            if (role == SemanticRole.StaticText) continue;
            scanned++;
            var native = NativeRole.Of(role);

            native.AppKit.Should().NotBe("AXStaticText",
                $"{role} would reach VoiceOver on macOS as a paragraph");
            native.Android.Should().NotBe("android.widget.TextView",
                $"{role} would reach TalkBack as a paragraph");
            native.UIKit.Should().NotBe(UIKitTrait.StaticText,
                $"{role} would reach VoiceOver on iOS as a paragraph");
            native.Uia.Should().NotBe(UiaControlType.Text,
                $"{role} would reach Narrator as a paragraph");
        }

        // A sweep that passes by having nothing to sweep is the shape this repository keeps being
        // caught by, so the count is asserted rather than assumed.
        scanned.Should().BeGreaterThan(10, "the vocabulary really does hold that many roles");
    }

    /// <summary>
    /// Every row says something on every target. This is what catches the half-written row — the
    /// arm added to stop the build, with an empty string or a copied neighbour's name in it.
    /// </summary>
    [Fact]
    public void EveryRoleIsNamedOnEveryTarget()
    {
        foreach (var role in AllRoles)
        {
            var native = NativeRole.Of(role);

            native.AppKit.Should().StartWith("AX", $"{role}'s NSAccessibility role is an AX constant");
            native.Android.Should().Contain(".", $"{role}'s Android class is a fully qualified name");
            if (native.AppKitSubrole is { } subrole)
                subrole.Should().StartWith("AX", $"{role}'s NSAccessibility subrole is an AX constant");
            Enum.IsDefined(native.Uia).Should().BeTrue(
                $"{role}'s UI Automation control type is one of the UIA_*ControlTypeId values, not a cast number");
        }
    }

    /// <summary>
    /// Every role in UI Automation's words (#310), pinned to the source that decided them: Chromium's Windows
    /// provider (<c>ax_platform_node_win.cc</c>), which speaks Core-AAM's word for the ARIA role the web half of
    /// the same component carries, and is what a Flutter app says on Windows. The departures are argued in
    /// their rows: a switch is a Button carrying the Toggle pattern, as Chromium's is; a dialog is a Window
    /// whose IsDialog is set; a header is a HeaderItem, where Chromium answers a DataItem with a localized
    /// "column header" this framework does not ship; a splitter is a Thumb.
    /// </summary>
    [Theory]
    [InlineData(SemanticRole.StaticText, UiaControlType.Text)]
    [InlineData(SemanticRole.Button, UiaControlType.Button)]
    [InlineData(SemanticRole.Link, UiaControlType.Hyperlink)]
    [InlineData(SemanticRole.TextField, UiaControlType.Edit)]
    [InlineData(SemanticRole.CodeField, UiaControlType.Edit)]
    [InlineData(SemanticRole.Slider, UiaControlType.Slider)]
    [InlineData(SemanticRole.Image, UiaControlType.Image)]
    [InlineData(SemanticRole.Checkbox, UiaControlType.CheckBox)]
    [InlineData(SemanticRole.Switch, UiaControlType.Button)]
    [InlineData(SemanticRole.GridCell, UiaControlType.DataItem)]
    [InlineData(SemanticRole.ProgressIndicator, UiaControlType.ProgressBar)]
    [InlineData(SemanticRole.Group, UiaControlType.Group)]
    [InlineData(SemanticRole.Radio, UiaControlType.RadioButton)]
    [InlineData(SemanticRole.Tab, UiaControlType.TabItem)]
    [InlineData(SemanticRole.MenuItem, UiaControlType.MenuItem)]
    [InlineData(SemanticRole.Option, UiaControlType.ListItem)]
    [InlineData(SemanticRole.Destination, UiaControlType.Button)]
    [InlineData(SemanticRole.TabBar, UiaControlType.Tab)]
    [InlineData(SemanticRole.RadioGroup, UiaControlType.Group)]
    [InlineData(SemanticRole.ComboBox, UiaControlType.ComboBox)]
    [InlineData(SemanticRole.EditableComboBox, UiaControlType.ComboBox)]
    [InlineData(SemanticRole.Dialog, UiaControlType.Window)]
    [InlineData(SemanticRole.AlertDialog, UiaControlType.Window)]
    [InlineData(SemanticRole.Table, UiaControlType.Table)]
    [InlineData(SemanticRole.Grid, UiaControlType.DataGrid)]
    [InlineData(SemanticRole.Cell, UiaControlType.DataItem)]
    [InlineData(SemanticRole.ColumnHeader, UiaControlType.HeaderItem)]
    [InlineData(SemanticRole.RowHeader, UiaControlType.HeaderItem)]
    [InlineData(SemanticRole.Tree, UiaControlType.Tree)]
    [InlineData(SemanticRole.TreeItem, UiaControlType.TreeItem)]
    [InlineData(SemanticRole.Splitter, UiaControlType.Thumb)]
    public void EveryRoleSpeaksUiAutomationsWordsAsChromiumDoes(SemanticRole role, UiaControlType control) =>
        NativeRole.Of(role).Uia.Should().Be(control);

    /// <summary>The theory above names every role, so a role appended without a pinned UI Automation word fails
    /// here by name rather than passing unread.</summary>
    [Fact]
    public void EveryRoleHasItsUiAutomationWordPinned()
    {
        var pinned = typeof(NativeRoleTests).GetMethod(nameof(EveryRoleSpeaksUiAutomationsWordsAsChromiumDoes))!
            .GetCustomAttributes(typeof(InlineDataAttribute), false)
            .Cast<InlineDataAttribute>()
            .Select(data => (SemanticRole)data.GetData(null!).Single()[0])
            .ToHashSet();

        AllRoles.Where(role => !pinned.Contains(role)).Should().BeEmpty();
    }

    /// <summary>
    /// The five pressable roles that reached every bridge as a button until #338, pinned to the
    /// sources that decided them rather than to an opinion: AppKit's and Android's words are the W3C
    /// Core-AAM's for the same ARIA role, which is what WebKit and Chrome expose for the web half of
    /// the same component, and TalkBack names "radio button" from RadioButton and nothing from the
    /// others. The two departures, an option's AXMenuItem and a destination's button words, are
    /// argued in their rows.
    /// </summary>
    [Theory]
    [InlineData(SemanticRole.Radio, "AXRadioButton", null, "android.widget.RadioButton")]
    [InlineData(SemanticRole.Tab, "AXRadioButton", "AXTabButton", "android.view.View")]
    [InlineData(SemanticRole.MenuItem, "AXMenuItem", null, "android.view.MenuItem")]
    [InlineData(SemanticRole.Option, "AXMenuItem", null, "android.view.View")]
    [InlineData(SemanticRole.Destination, "AXButton", null, "android.widget.Button")]
    public void ThePressableRolesSpeakEachPlatformsOwnWords(
        SemanticRole role, string appKit, string? appKitSubrole, string android)
    {
        var native = NativeRole.Of(role);

        native.AppKit.Should().Be(appKit);
        native.AppKitSubrole.Should().Be(appKitSubrole);
        native.Android.Should().Be(android);
        native.UIKit.Should().Be(UIKitTrait.Button,
            "UIKit has a role for none of them, and Apple's own segmented controls, tab bars and menus report the button trait");
        native.Activatable.Should().BeTrue($"a {role} is pressed");
        native.Adjustable.Should().BeFalse();
    }

    /// <summary>
    /// The four containers and the trigger that reached every bridge as something else until #500
    /// and #501, pinned to the sources that decided them. AppKit's and Android's words are again the
    /// W3C Core-AAM's for the same ARIA role, with TalkBack's Role.java naming the class it reads:
    /// TabWidget is its "tab bar", and Dialog and AlertDialog its two dialogs. The one departure, a
    /// select-only combobox in each platform's own drop-down words (NSPopUpButton's AXPopUpButton,
    /// and the Spinner Chrome gives the same web component), is argued in its row.
    /// </summary>
    [Theory]
    [InlineData(SemanticRole.TabBar, "AXTabGroup", null, "android.widget.TabWidget", UIKitTrait.None, false)]
    [InlineData(SemanticRole.RadioGroup, "AXRadioGroup", null, "android.widget.RadioGroup", UIKitTrait.None, false)]
    [InlineData(SemanticRole.ComboBox, "AXPopUpButton", null, "android.widget.Spinner", UIKitTrait.Button, true)]
    [InlineData(SemanticRole.Dialog, "AXGroup", "AXApplicationDialog", "android.app.Dialog", UIKitTrait.None, false)]
    [InlineData(SemanticRole.AlertDialog, "AXGroup", "AXApplicationAlertDialog", "android.app.AlertDialog", UIKitTrait.None, false)]
    public void TheContainersAndTheComboBoxSpeakEachPlatformsOwnWords(
        SemanticRole role, string appKit, string? appKitSubrole, string android, UIKitTrait uiKit, bool activatable)
    {
        var native = NativeRole.Of(role);

        native.AppKit.Should().Be(appKit);
        native.AppKitSubrole.Should().Be(appKitSubrole);
        native.Android.Should().Be(android);
        native.UIKit.Should().Be(uiKit);
        native.Activatable.Should().Be(activatable);
        native.Adjustable.Should().BeFalse(
            "a container takes no adjust gesture on any platform, and a combobox is opened rather than stepped");
        native.UIKitCheckAsSelected.Should().BeFalse();
    }

    /// <summary>
    /// A CONTAINER is pressed by nothing and adjusted by nothing on any platform: it is read and then
    /// walked into, and each thing it holds carries its own action. Asked of every role the walk
    /// announces as a container, which is what keeps a reader from being offered "double tap to
    /// activate" on a tab bar that does nothing when taken up.
    /// <para>
    /// A tab strip's keyboard does step its pick from the bar, and the rows below say why that is
    /// still no adjust gesture for a reader: the platforms' own tab groups and radio groups take
    /// none, and a group has no value to announce after a step.
    /// </para>
    /// </summary>
    [Theory]
    [InlineData(SemanticRole.Group)]
    [InlineData(SemanticRole.TabBar)]
    [InlineData(SemanticRole.RadioGroup)]
    [InlineData(SemanticRole.Dialog)]
    [InlineData(SemanticRole.AlertDialog)]
    public void AContainerIsPressedByNothingAndAdjustedByNothing(SemanticRole role)
    {
        var native = NativeRole.Of(role);

        native.Activatable.Should().BeFalse();
        native.Adjustable.Should().BeFalse();
        native.UIKit.Should().Be(UIKitTrait.None,
            "UIKit says a group by BEING a container, and a trait would make the element a stop that swallows its own");
    }

    /// <summary>
    /// How UIKit hears a CHECK, the one column where a radio and a toggle part (#338, found in
    /// review). A toggle's state is its value there, "1" or "0", a UISwitch's own contract; a radio's
    /// is the Selected trait, which is how a segmented control says which segment is chosen, and a
    /// radio sent the toggle's way would be a button followed by a number.
    /// </summary>
    [Fact]
    public void OnlyARadioIsHeardOnUIKitAsSelectedRatherThanAsAValue()
    {
        AllRoles.Where(role => NativeRole.Of(role).UIKitCheckAsSelected)
            .Should().Equal([SemanticRole.Radio],
                "a check reads as a value on UIKit, a toggle's contract, unless it is one choice of a set");
        NativeRole.Of(SemanticRole.Checkbox).UIKitCheckAsSelected.Should().BeFalse();
        NativeRole.Of(SemanticRole.Switch).UIKitCheckAsSelected.Should().BeFalse();
    }

    /// <summary>
    /// The columns that are not names, tied to the frame instead of to an opinion: for every control
    /// the realizer made REACHABLE — a tap lands on it, or Tab does — the role it announces has to
    /// afford the same thing to a screen reader, AND the action it advertises has to actually run.
    /// An offer nothing performs is worse than no offer: it is "double tap to activate" followed by
    /// nothing happening.
    /// <para>
    /// Three answers were wrong when this was written. A calendar day had no row on any target, so it
    /// was static text that nothing could activate. An <see cref="Adjustable"/>'s two swipe actions
    /// sat INSIDE the Android click gate, whose predicate said false for the only role that reaches
    /// them. And a text field was advertised as activatable while <c>Activate</c> searched hit
    /// regions alone, where a field never appears — and then, once that was fixed, over a
    /// <see cref="SheetSurface"/>, whose stop carries neither an entry nor a code surface, because
    /// the repair had enumerated the kinds it knew instead of naming the two answered elsewhere.
    /// </para>
    /// </summary>
    [Fact]
    public void EveryControlTheFrameMakesReachableAffordsWhatItAdvertises()
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Pressable(new Text("press", TypeRole.Label), () => { }, label: "Press"));
        page.Add(new TextEntry("42", _ => { }, placeholder: "Search"));
        page.Add(new Adjustable(new Text("x", TypeRole.Label), _ => { }, label: "Volume"));
        page.Add(new Pressable(new Text("14", TypeRole.Label), () => { },
            label: "14 July",
            role: PressableRole.GridCell));
        page.Add(new Pressable(new Text("on", TypeRole.Label), () => { }, label: "Wi-Fi", role: PressableRole.Switch));
        page.Add(new Pressable(new Text("c", TypeRole.Label), () => { },
            label: "Agree",
            role: PressableRole.Checkbox));
        // The five that reached every bridge as a button until #338, each standing alone, and then
        // inside the containers #500 made of a Tabs and a RadioGroup, whose bar and group are the one
        // Tab stop while each tab and radio is a stop of its own for a reader. The Select is the
        // combobox #501 found announced as a button.
        page.Add(new Tabs(["Overview", "Activity"], 0, _ => { }));
        page.Add(new RadioGroup(["Small", "Large"], 0, _ => { }, "Size"));
        page.Add(new Select(["Lisbon", "Porto"], 0, _ => { }));
        page.Add(new Pressable(new Text("r", TypeRole.Label), () => { },
            label: "Express",
            role: PressableRole.Radio,
            selected: true));
        page.Add(new Pressable(new Text("t", TypeRole.Label), () => { },
            label: "Overview",
            role: PressableRole.Tab,
            selected: true));
        page.Add(new Pressable(new Text("m", TypeRole.Label), () => { },
            label: "Rename",
            role: PressableRole.MenuItem));
        page.Add(new Pressable(new Text("o", TypeRole.Label), () => { },
            label: "Lisbon",
            role: PressableRole.Option,
            selected: false));
        page.Add(new Pressable(new Text("d", TypeRole.Label), () => { },
            label: "Inbox",
            role: PressableRole.Destination,
            selected: true));
        // Both editable SURFACES, because both announce as CodeField and they register different
        // kinds of stop — a sample holding only one of them cannot see the other go unanswered.
        page.Add(new CodeSurface(new Text("code", TypeRole.BodyM), new CodeEditorController("x"))
            { Label = "Source" });
        page.Add(new SheetSurface(new Text("sheet", TypeRole.BodyM), new SheetController(rows: 2, cols: 2))
            { Label = "Budget" });

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 900);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var reachable = frame.HitRegions.Select(region => region.Element.Id)
            .Concat(frame.FocusStops.Select(stop => stop.Id))
            .ToHashSet();

        var reached = host.Semantics().Where(node => reachable.Contains(node.Id)).ToList();

        reached.Select(node => node.Role).Should().Contain(
            [SemanticRole.Button, SemanticRole.TextField, SemanticRole.Slider,
             SemanticRole.GridCell, SemanticRole.Switch, SemanticRole.Checkbox,
             SemanticRole.CodeField, SemanticRole.Radio, SemanticRole.Tab,
             SemanticRole.MenuItem, SemanticRole.Option, SemanticRole.Destination,
             SemanticRole.TabBar, SemanticRole.RadioGroup, SemanticRole.ComboBox],
            "the sample really does put one of each within reach");
        reached.Count(node => node.Role == SemanticRole.CodeField).Should().Be(2,
            "BOTH surfaces that announce as one are in the sample, not just the first");

        foreach (var node in reached)
        {
            var native = NativeRole.Of(node.Role);
            var what = $"'{node.Label}' ({node.Role})";

            // A user reaches it, so a screen reader has to be offered something as well. For a
            // CONTAINER the keyboard reaches (#500), a tab bar or a radio group that is the one Tab
            // stop of its control, the offer is what it HOLDS: reachable stops under its position, each
            // held to its own row by this same loop. A leaf consumed its subtree and holds nothing,
            // so a control mapped to a row that offers nothing still fails here, which is the
            // defect this test was written for.
            if (!native.Activatable && !native.Adjustable)
            {
                reached.Where(inside => Positions.Of(frame, inside.Id) is { } held
                                        && Positions.Of(frame, node.Id) is { } holder
                                        && Positions.IsUnder(held, holder))
                    .Should().Contain(inside => NativeRole.Of(inside.Role).Activatable,
                        $"a user reaches {what}, which offers nothing itself, so what it holds has to");
                continue;
            }

            if (native.Activatable)
                host.Activate(node.Id).Should().BeTrue(
                    $"the table tells every bridge {what} can be activated");
            if (native.Adjustable)
                host.Adjust(node.Id, +1).Should().BeTrue(
                    $"the table tells every bridge {what} takes the adjust gesture");
        }
    }

    /// <summary>
    /// What "activatable" MEANS for an editable surface, which answering <c>true</c> does not say:
    /// the keyboard is now THEIRS. The three routes have to agree, because landing somewhere is one
    /// behaviour — a pointer, the Tab walk and a screen reader's activate all reach the same state.
    /// <para>
    /// They did not. The pointer route set the field being edited (<c>BeginCodeEditing</c>), which is what
    /// <see cref="PhotonHost.CodeTarget"/> and <see cref="PhotonHost.SheetTarget"/> resolve from, and
    /// the Tab walk set a focus RING instead — so Tab onto a code editor looked like arrival and
    /// every keystroke went nowhere. A reader's activate inherited that gap the moment it shared the
    /// landing, and returning <c>true</c> hid it: the first version of this test asked only that.
    /// </para>
    /// </summary>
    [Fact]
    public void ActivatingAnEditableSurfaceHandsItTheKeyboard()
    {
        var code = new CodeEditorController("x");
        var sheet = new SheetController(rows: 2, cols: 2);
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new CodeSurface(new Text("code", TypeRole.BodyM), code) { Label = "Source" });
        page.Add(new SheetSurface(new Text("sheet", TypeRole.BodyM), sheet) { Label = "Budget" });

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 600);
        var frame = host.RenderFrame(new DisplayListBuilder());

        // The CODE surface: activate, then type — the controller is where the text has to land.
        host.Activate(frame.CodeRegions[0].Element.Id).Should().BeTrue();
        host.CodeTarget.Should().NotBeNull("activating a CodeField makes it the editing target");
        host.TextInput("Z").Should().BeTrue();
        code.Document.Text.Should().Contain("Z", "the keystroke reached the surface, not just its ring");

        // The SPREADSHEET: the same claim, through the other kind of stop — the one that carries
        // neither an entry nor a code surface, and was skipped entirely until this round.
        host.Activate(frame.SheetRegions[0].Element.Id).Should().BeTrue();
        host.SheetTarget.Should().NotBeNull("activating a SheetSurface makes it the editing target");
        host.TextInput("7").Should().BeTrue();
        sheet.Entry.Document.Text.Should().Contain("7");
    }

    /// <summary>
    /// ARRIVING and ENTERING are one thing for a text field and two for a surface that owns the
    /// keyboard — the distinction this landed on the hard way. Tab ARRIVES: the ring shows and the
    /// next Tab travels on. Activating ENTERS, which is what a pointer press does and what a
    /// reader's double tap means.
    /// <para>
    /// Sharing the landing outright looked right and was not: the caret went into the code editor
    /// on Tab, <c>CodeKeymap</c> then took the NEXT Tab as an indent, and the Studio's own walk
    /// caught a focus ring that never came back round. An editor you cannot Tab out of is the same
    /// defect its Escape branch already names.
    /// </para>
    /// </summary>
    [Fact]
    public void TabArrivesAtACodeSurfaceAndOnlyActivateEntersIt()
    {
        var code = new CodeEditorController("x");
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new CodeSurface(new Text("code", TypeRole.BodyM), code) { Label = "Source" });
        page.Add(new Pressable(new Text("after", TypeRole.Label), () => { }, label: "After"));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var codeId = frame.CodeRegions[0].Element.Id;

        host.FocusNext().Should().BeTrue();
        host.FocusedId.Should().Be(codeId, "Tab arrives at the surface");
        host.CodeTarget.Should().BeNull("arriving is not entering — the keys still belong to the page");

        host.KeyDown("Tab").Should().BeTrue();
        host.FocusedId.Should().NotBe(codeId,
            "and the next Tab TRAVELS ON rather than being eaten as an indent");

        host.Activate(codeId).Should().BeTrue();
        host.CodeTarget.Should().NotBeNull("activating enters it, which is what the table advertises");
        host.TextInput("Z").Should().BeTrue();
        code.Document.Text.Should().Contain("Z");
    }

    /// <summary>
    /// The KEYBOARD reaches the same door. Tab arrives and leaves the keys with the page, so Enter
    /// is the only way in for somebody with no pointer — and it ran nothing at all, which made the
    /// ring as far as a keyboard could get into a code editor. Asserted beside the reader's route
    /// rather than apart from it: they are one behaviour through two doors, and the version of this
    /// work that fixed only the reader's would have been the odder half.
    /// </summary>
    [Fact]
    public void EnterOnAnArrivedCodeSurfaceEntersItAsWell()
    {
        var code = new CodeEditorController("x");
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new CodeSurface(new Text("code", TypeRole.BodyM), code) { Label = "Source" });

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        host.RenderFrame(new DisplayListBuilder());

        host.FocusNext().Should().BeTrue();
        host.CodeTarget.Should().BeNull();

        host.KeyDown("Enter").Should().BeTrue();
        host.CodeTarget.Should().NotBeNull();
        host.TextInput("Z").Should().BeTrue();
        code.Document.Text.Should().Contain("Z");
    }

    /// <summary>
    /// WHAT THAT PIN SAID WAS MISSING, closed (#255). A <see cref="Link"/> was announced — a role, a
    /// name, a place in reading order — and then reachable by neither Tab nor a screen reader's
    /// activate: it sat in no <c>FocusStops</c> entry, and <c>Activate</c> found no region by its
    /// name. The web gets both from <c>&lt;a href&gt;</c> for nothing, so this was a write-once
    /// promise only one realizer kept.
    /// <para>
    /// The rule is the handoff's, not this test's: "Tab reaches every interactive control"
    /// (Foundations · Keyboard conventions), with activation on Space/Enter/double-tap.
    /// </para>
    /// <para>
    /// Mutation: drop the <c>FocusStop</c> from <c>EmitLink</c> and both halves fail — the stop
    /// assertion by name, and the activate because <c>Activate</c> resolves links through it.
    /// </para>
    /// </summary>
    [Fact]
    public void ALinkIsATabStopAndActivateFollowsIt()
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Link("/home", new Text("home", TypeRole.Label)));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200);
        var frame = host.RenderFrame(new DisplayListBuilder());
        string? followed = null;
        host.NavigationRequested = destination => followed = destination;

        var link = host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.Link)
            .Which;
        NativeRole.Of(SemanticRole.Link).Activatable.Should().BeTrue(
            "every platform announces a link as something you follow");

        frame.FocusStops.Should().ContainSingle(stop => stop.Id == link.Id,
            "Tab reaches every interactive control");
        frame.LinkRegions.Should().ContainSingle(region => region.Id == link.Id)
            .Which.Destination.Should().Be("/home",
                "following it is the REGION's half — a stop is suppressed inside a composite");
        host.Activate(link.Id).Should().BeTrue();
        followed.Should().Be("/home");
    }

    /// <summary>
    /// The keyboard's own half, which costs nothing extra once the stop exists: Tab LANDS and Enter
    /// FOLLOWS, because <c>ActivateFocused</c> ends in <c>Activate</c> — the same seam the
    /// reader's double tap takes. Space too, which the handoff names beside Enter.
    /// </summary>
    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void TabLandsOnALinkAndEnterFollowsIt(string key)
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Link("/pricing", new Text("pricing", TypeRole.Label)));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200);
        host.RenderFrame(new DisplayListBuilder());
        string? followed = null;
        host.NavigationRequested = destination => followed = destination;

        host.KeyDown("Tab").Should().BeTrue("a link is an interactive control, so Tab reaches it");
        host.KeyDown(key).Should().BeTrue();
        followed.Should().Be("/pricing");
    }

    /// <summary>
    /// THE EMIT WALK AND THE SEMANTICS WALK AGREE ABOUT WHAT ONE LINK IS. <c>Visit(Link)</c>
    /// announces and CONSUMES its subtree, so a paragraph inside a link is not announced — and the
    /// emit walk has to say the same thing, or a run inside that paragraph registers a stop nothing
    /// names. Measured before the fence went on:
    /// <code>
    /// STOPS            r/0 -> /outer ,  r/0/0#0 -> /inner
    /// ANNOUNCED-LINKS  r/0
    /// </code>
    /// A link IS the stop for its subtree, the same shape <c>Adjustable</c> and <c>Navigable</c>
    /// use, and for the same reason. Found by the review's SUMMARY, with no comment posted for it.
    /// <para>Mutation: drop <c>WithoutFocusStops</c> from <c>EmitLink</c> and the counts diverge
    /// again — two stops, one announcement.</para>
    /// </summary>
    [Fact]
    public void ALinkOverALinkedRunIsOneStopAndOneAnnouncement()
    {
        var paragraph = new Text("", TypeRole.BodyM,
            spans: [new TextRun("read the "), new TextRun("guide") { Destination = "/inner" }]);
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Link("/outer", paragraph));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200);
        var frame = host.RenderFrame(new DisplayListBuilder());

        var outer = frame.Root.Element!.ChildAt(0)!;
        var announced = host.Semantics().Where(node => node.Role == SemanticRole.Link).ToList();
        announced.Should().ContainSingle("the outer link consumes what it wraps").Which
            .Id.Should().Be(outer.Id);

        frame.FocusStops.Where(stop => ReferenceEquals(stop.Element, outer) || Positions.IsUnder(stop.Element, outer))
            .Should().ContainSingle("a stop the reader never names is an offer nothing performs")
            .Which.Id.Should().Be(outer.Id);
    }

    /// <summary>
    /// A COMPOSITE SUPPRESSES THE STOPS INSIDE IT, so a link's activation route cannot be its stop.
    /// A grid is one Tab stop with a keyboard of its own — that is the whole point of
    /// <c>WithoutFocusStops</c> — and a linked run inside one still reaches the semantics tree,
    /// because <c>Visit(Navigable)</c> announces and DESCENDS. Resolving activate through the stop
    /// left it announced and unfollowable: #255's own defect, one level in. Measured:
    /// <code>
    /// before  ANNOUNCED r/0/0/0#0 · STOPS r/0 · ACTIVATE=False
    /// after   ANNOUNCED r/0/0/0#0 · STOPS r/0 · ACTIVATE=True -> /inner
    /// </code>
    /// The route is the REGION, which is not suppressed — exactly why a pressable cell inside a
    /// grid is activatable today. Found by the review's summary; no comment was posted for it.
    /// </summary>
    [Fact]
    public void ALinkedRunInsideAGridIsFollowableThoughItIsNotATabStop()
    {
        var cell = new Text("", TypeRole.BodyM, spans: [new TextRun("open") { Destination = "/inner" }]);
        var row = new Row(gap: 0);
        row.Add(cell);
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Navigable(_ => { }, [row]));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200);
        var frame = host.RenderFrame(new DisplayListBuilder());
        string? followed = null;
        host.NavigationRequested = destination => followed = destination;

        var link = host.Semantics().Should().ContainSingle(node => node.Role == SemanticRole.Link)
            .Which;
        frame.FocusStops.Should().NotContain(stop => stop.Id == link.Id,
            "the grid is ONE Tab stop, and the arrows move inside it");

        host.Activate(link.Id).Should().BeTrue(
            "a reader that announces a link must be able to follow it, stop or no stop");
        followed.Should().Be("/inner");
    }

    /// <summary>
    /// An EMPTY destination is a value, not an absence: the pointer has always navigated with
    /// whatever the region carries, and the keyboard used to land instead — it matched a
    /// NON-EMPTY destination on the stop and fell through to the focus branch. Both routes read the
    /// region now, so they cannot say different things about the same link.
    /// </summary>
    [Fact]
    public void AnEmptyDestinationFollowsTheSameRouteOnBothHalves()
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Link("", new Text("here", TypeRole.Label)));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var region = frame.LinkRegions.Should().ContainSingle().Subject;

        string? byPointer = null;
        host.NavigationRequested = destination => byPointer = destination;
        host.PressDown(region.Bounds.Center.X, region.Bounds.Center.Y);
        host.PressUp(region.Bounds.Center.X, region.Bounds.Center.Y);
        byPointer.Should().Be("");

        string? byKeyboard = null;
        host.NavigationRequested = destination => byKeyboard = destination;
        host.Activate(region.Id).Should().BeTrue();
        byKeyboard.Should().Be("", "the two routes read the same region");
    }

    /// <summary>
    /// THE TWO WALKS AGREE ABOUT WHAT ONE CONTROL IS — for every control that SWALLOWS its
    /// subtree. Four do: each announces itself and CONSUMES what it holds, so nothing inside is
    /// announced, and a stop that survives inside one is an offer no reader names. Three of the
    /// four were measured wrong in turn, all with the same shape:
    /// <code>
    /// Link over a linked run        ANNOUNCED Link@r/0    STOPS r/0 , r/0/0#0
    /// Pressable over a Link         ANNOUNCED Button@r/0  STOPS r/0 , r/0/0
    /// Pressable over an Adjustable  ANNOUNCED Button@r/0  STOPS r/0 , r/0/0
    /// </code>
    /// Each was found by a separate review round, which is why this ENUMERATES rather than naming
    /// the shape that happened to be reported: the next control to swallow its subtree is caught by
    /// a case here instead of a fifth round. The inner control varies too, because the two stops
    /// arrive by different reasoning — a link's is a stop with no region of its own, a composite's
    /// is a REPLACEMENT for the stops under it — and the second of those spent a release exempt
    /// from suppression for that reason. The trees are nonsense on purpose (the web calls nested
    /// interactive elements invalid); what matters is that the two walks say the same thing.
    /// <para>
    /// Mutation: descend from any of the four with <c>s.Input</c> instead of
    /// <c>s.Input.WithoutFocusStops()</c>, or let <c>InputSink.Add(FocusStop)</c> bypass
    /// suppression the way <c>AddComposite</c> used to, and that control's case fails alone.
    /// </para>
    /// </summary>
    [Theory]
    [InlineData("Pressable", "Link")]
    [InlineData("Pressable", "Adjustable")]
    [InlineData("Link", "Link")]
    [InlineData("Link", "Adjustable")]
    [InlineData("Adjustable", "Link")]
    [InlineData("Adjustable", "Adjustable")]
    [InlineData("Navigable", "Link")]
    [InlineData("Navigable", "Adjustable")]
    public void AControlThatSwallowsItsSubtreeIsOneStopAndOneAnnouncement(string outer, string inner)
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(Control(outer, Control(inner, new Text("go", TypeRole.Label))));

        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200);
        var frame = host.RenderFrame(new DisplayListBuilder());

        var control = frame.Root.Element!.ChildAt(0)!;
        frame.FocusStops.Where(stop => ReferenceEquals(stop.Element, control) || Positions.IsUnder(stop.Element, control))
            .Should().ContainSingle($"a {outer} replaces the stops inside it rather than adding to "
                                    + $"them, and the {inner} it holds is one of those")
            .Which.Id.Should().Be(control.Id);

        host.Semantics().Select(node => node.Id).Should().Contain(control.Id,
            "and the one stop it keeps is the one a reader names — a stop nothing announces is an "
            + "offer nothing performs");
    }

    /// <summary>One of the four controls that swallow their subtree, wrapped around a child.</summary>
    private static VisualNode Control(string kind, VisualNode child) => kind switch
    {
        "Pressable" => new Pressable(child, () => { }),
        "Link" => new Link($"/{kind.ToLowerInvariant()}", child),
        "Adjustable" => new Adjustable(child, _ => { }, label: "Budget"),
        "Navigable" => Grid(child),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "not one of the four"),
    };

    /// <summary>One row, one cell, holding whatever the case wants inside a grid.</summary>
    private static Navigable Grid(VisualNode cell)
    {
        var row = new Row(gap: 0);
        row.Add(cell);
        return new Navigable(_ => { }, [row]) { Label = "Weeks" };
    }
}
