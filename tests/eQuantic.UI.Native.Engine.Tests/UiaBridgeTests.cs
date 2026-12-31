using System.Runtime.InteropServices;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.Windows.Accessibility;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

// The bridge's decision layer calls no Windows API: it is pure C# over the semantics tree, and these tests read it
// on every OS. The shell's assembly says [SupportedOSPlatform("windows")] because that is how the host knows the
// shell is a candidate on Windows and nowhere else (WindowsPhotonRunner.cs), not because this layer needs Windows;
// the COM layer that does is proved on Windows alone, by UiaClientTests.
#pragma warning disable CA1416

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the Windows bridge tells UI Automation (#310), read on any OS through the code the COM layer calls:
/// the patterns each node offers, the value of each property, the screen transform, what a live region
/// says, the VARIANT's layout, and the elements a real host's frames give, kept by id from one frame to the
/// next. <see cref="UiaClientTests"/> asks the same of a real window through UI Automation on Windows.
/// </summary>
public class UiaBridgeTests
{
    private static SemanticNode Node(SemanticRole role, string label = "x") =>
        new(role, 7, new Rect(10, 20, 30, 40), label, null, false);

    private static UiaNode Facts(SemanticNode node) => new(node);

    // ---- The patterns ----------------------------------------------------------------------------

    /// <summary>A check is Toggle and never Invoke beside it, as Chromium and the Accessibility Insights rules it
    /// cites say: a reader offered both would offer two ways to do one thing.</summary>
    [Theory]
    [InlineData(SemanticRole.Checkbox)]
    [InlineData(SemanticRole.Switch)]
    public void ACheckIsToggled_AndNeverInvoked(SemanticRole role)
    {
        var node = Facts(Node(role) with { Checked = SemanticCheck.Mixed });

        node.Supports(UiaPattern.Toggle).Should().BeTrue();
        node.Supports(UiaPattern.Invoke).Should().BeFalse();
        node.ToggleState.Should().Be(2, "Mixed is UI Automation's Indeterminate, 2 in both vocabularies");
        node.Property(UiaProperty.ToggleState, false).Should().Be(UiaValue.Of(2));
    }

    /// <summary>A button that toggles is Toggle and never Invoke beside it, as Core-AAM maps <c>aria-pressed</c>
    /// (#2624), and one that toggles nothing is still invoked.</summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void AButtonThatToggles_IsToggled_AndNeverInvoked(bool selected, int state)
    {
        var node = Facts(Node(SemanticRole.Button) with { Selected = selected });

        node.Supports(UiaPattern.Toggle).Should().BeTrue();
        node.Supports(UiaPattern.Invoke).Should().BeFalse();
        node.Supports(UiaPattern.SelectionItem).Should().BeFalse("it is on or off by itself, picked from no set");
        node.Property(UiaProperty.ToggleState, false).Should().Be(UiaValue.Of(state));

        Facts(Node(SemanticRole.Button)).Supports(UiaPattern.Toggle).Should().BeFalse("it has no state to toggle");
    }

    /// <summary>A radio's check and a tab's pick are SelectionItem, and a tab is never invoked: UI Automation's
    /// TabItem carries no Invoke pattern.</summary>
    [Fact]
    public void ARadiosCheck_AndATabsPick_AreSelectionItems()
    {
        var radio = Facts(Node(SemanticRole.Radio) with { Checked = SemanticCheck.On });
        radio.Supports(UiaPattern.SelectionItem).Should().BeTrue();
        radio.IsSelected.Should().BeTrue("a radio's check is its pick, as Core-AAM maps aria-checked on a radio");
        radio.Supports(UiaPattern.Toggle).Should().BeFalse("a radio is picked, never toggled off");
        radio.Supports(UiaPattern.Invoke).Should().BeFalse();

        var tab = Facts(Node(SemanticRole.Tab) with { Selected = false });
        tab.Supports(UiaPattern.SelectionItem).Should().BeTrue();
        tab.IsSelected.Should().BeFalse();
        tab.Supports(UiaPattern.Invoke).Should().BeFalse();
        Facts(Node(SemanticRole.Tab)).Supports(UiaPattern.Invoke).Should().BeFalse(
            "a tab with no pick to state is still a tab");
    }

    /// <summary>
    /// No node is handed two ways to be pressed, whatever its role and state: Invoke is offered only where no
    /// other pattern carries the press, and a tab never. A sweep over every role in every state the walk hands
    /// out, counted so it cannot pass by sweeping nothing.
    /// </summary>
    [Fact]
    public void NoNodeIsOfferedTwoWaysToBePressed()
    {
        SemanticNode[] states(SemanticRole role) =>
        [
            Node(role),
            Node(role) with { Checked = SemanticCheck.On },
            Node(role) with { Selected = true },
            Node(role) with { Selected = false },
            Node(role) with { Expanded = false },
            Node(role) with { Expanded = true, Selected = true },
        ];

        var swept = 0;
        foreach (var role in Enum.GetValues<SemanticRole>())
        foreach (var state in states(role))
        {
            swept++;
            var node = Facts(state);
            if (!node.Supports(UiaPattern.Invoke)) continue;
            var what = $"{role} {state}";
            node.Supports(UiaPattern.Toggle).Should().BeFalse(what);
            node.Supports(UiaPattern.SelectionItem).Should().BeFalse(what);
            node.Supports(UiaPattern.ExpandCollapse).Should().BeFalse(what);
            role.Should().NotBe(SemanticRole.Tab);
            node.IsField.Should().BeFalse($"{what}: a field is landed in, never invoked");
        }
        swept.Should().BeGreaterThan(150);
    }

    [Fact]
    public void AButtonIsInvoked_AndOneThatOpensIsExpandedInstead()
    {
        Facts(Node(SemanticRole.Button)).Supports(UiaPattern.Invoke).Should().BeTrue();

        var opener = Facts(Node(SemanticRole.Button) with { Expanded = false });
        opener.Supports(UiaPattern.ExpandCollapse).Should().BeTrue();
        opener.Supports(UiaPattern.Invoke).Should().BeFalse();
        opener.ExpandCollapseState.Should().Be(0, "ExpandCollapseState_Collapsed");
        Facts(Node(SemanticRole.Button) with { Expanded = true }).ExpandCollapseState.Should().Be(1);
        Facts(Node(SemanticRole.StaticText)).Supports(UiaPattern.Invoke).Should().BeFalse("a paragraph does nothing");
    }

    /// <summary>
    /// A field's Value is written by a person typing, so it is not read-only unless the field is disabled:
    /// Narrator says "read only" on a field that answers true, and a field that always did would be announced
    /// as one nobody can type into. A combobox's value is its pick, chosen and never typed.
    /// </summary>
    [Fact]
    public void AFieldsValueIsWritable_UnlessItIsDisabled()
    {
        var field = Facts(Node(SemanticRole.TextField) with { Value = "Ada" });
        field.Supports(UiaPattern.Value).Should().BeTrue();
        field.Value.Should().Be("Ada");
        field.ValueIsReadOnly.Should().BeFalse();
        Facts(Node(SemanticRole.TextField) with { Disabled = true }).ValueIsReadOnly.Should().BeTrue();

        var pick = Facts(Node(SemanticRole.ComboBox) with { Value = "Lisbon", Expanded = false });
        pick.Supports(UiaPattern.Value).Should().BeTrue();
        pick.ValueIsReadOnly.Should().BeTrue();
        pick.Supports(UiaPattern.ExpandCollapse).Should().BeTrue();
    }

    [Fact]
    public void ARangeIsARangeValue_WhichOnlyAnAdjustableRoleTakes()
    {
        var slider = Facts(Node(SemanticRole.Slider) with { Range = new RangeValue(4, 0, 10), Value = "4" });
        slider.Supports(UiaPattern.RangeValue).Should().BeTrue();
        slider.Supports(UiaPattern.Value).Should().BeFalse("its value is the range's, read as a number");
        slider.RangeIsReadOnly.Should().BeFalse();
        slider.Property(UiaProperty.RangeValueValue, false).Should().Be(UiaValue.Of(4.0));

        Facts(Node(SemanticRole.ProgressIndicator) with { Range = new RangeValue(1, 0, 3) })
            .RangeIsReadOnly.Should().BeTrue("a progress bar reports, and nothing steps it");
        slider.RangeRefusal.Should().BeNull();
        Facts(Node(SemanticRole.ProgressIndicator) with { Range = new RangeValue(3, 0, 10) })
            .RangeRefusal.Should().Be(UiaProvider.InvalidOperation, "a progress bar is enabled, and read-only");
        Facts(Node(SemanticRole.Slider) with { Range = new RangeValue(3, 0, 10), Disabled = true })
            .RangeRefusal.Should().Be(UiaProvider.ElementNotEnabled);
    }

    [Fact]
    public void AGridAndItsCells_OfferTheirShapeAndPlace()
    {
        Facts(Node(SemanticRole.Grid) with { Extent = new TableRange(0, 0, 9, 4) })
            .Supports(UiaPattern.Grid).Should().BeTrue();
        Facts(Node(SemanticRole.Grid)).Supports(UiaPattern.Grid).Should().BeFalse("a grid with no extent has no shape to say");
        Facts(Node(SemanticRole.GridCell) with { Place = new TableRange(2, 1) })
            .Supports(UiaPattern.GridItem).Should().BeTrue();
    }

    // ---- The properties --------------------------------------------------------------------------

    // A placeholder is what an edit control's help text is for, while it holds nothing (#3010).
    [Theory]
    [InlineData("", null, "name@example.com")]
    [InlineData("", "Where the receipt goes", "name@example.com, Where the receipt goes")]
    [InlineData("ada@example.com", "Where the receipt goes", "Where the receipt goes")]
    public void AnEmptyFieldsPlaceholder_IsItsHelpText_BeforeWhatDescribesIt(string value, string? description, string help)
    {
        var node = Facts(Node(SemanticRole.TextField, "Email") with
        {
            Value = value,
            Placeholder = "name@example.com",
            Description = description,
        });

        node.Property(UiaProperty.HelpText, false).Should().Be(UiaValue.Of(help));
    }

    [Fact]
    public void EachPropertyAnswersWhatTheNodeSays()
    {
        var node = Facts(Node(SemanticRole.TextField, "Name") with
        {
            Description = "As on your passport",
            Invalid = true,
            Live = LiveRegionUrgency.Assertive,
        });

        node.Property(UiaProperty.ControlType, false).Should().Be(UiaValue.Of((int)UiaControlType.Edit));
        node.Property(UiaProperty.Name, false).Should().Be(UiaValue.Of("Name"));
        node.Property(UiaProperty.AutomationId, false).Should().Be(UiaValue.Of("7"));
        node.Property(UiaProperty.IsEnabled, false).Should().Be(UiaValue.Of(true));
        node.Property(UiaProperty.IsKeyboardFocusable, false).Should().Be(UiaValue.Of(true));
        node.Property(UiaProperty.HasKeyboardFocus, true).Should().Be(UiaValue.Of(true));
        node.Property(UiaProperty.HelpText, false).Should().Be(UiaValue.Of("As on your passport"));
        node.Property(UiaProperty.IsDataValidForForm, false).Should().Be(UiaValue.Of(false));
        node.Property(UiaProperty.LiveSetting, false).Should().Be(UiaValue.Of(2), "LiveSetting's Assertive");
        node.Property(UiaProperty.HeadingLevel, false).Should().Be(UiaValue.Empty);

        var heading = Facts(Node(SemanticRole.StaticText, "Settings") with { HeadingLevel = 2 });
        heading.Property(UiaProperty.HeadingLevel, false).Should().Be(UiaValue.Of(80052), "HeadingLevel2");
        heading.Property(UiaProperty.ControlType, false).Should().Be(UiaValue.Of((int)UiaControlType.Text));
        heading.Property(UiaProperty.IsKeyboardFocusable, false).Should().Be(UiaValue.Of(false));
        heading.Property(UiaProperty.LiveSetting, false).Should().Be(UiaValue.Empty, "Off is UI Automation's default");

        Facts(Node(SemanticRole.StaticText) with { Live = LiveRegionUrgency.Polite })
            .Property(UiaProperty.LiveSetting, false).Should().Be(UiaValue.Of(1));
        Facts(Node(SemanticRole.Dialog)).Property(UiaProperty.IsDialog, false).Should().Be(UiaValue.Of(true));
        Facts(Node(SemanticRole.Destination) with { Current = true })
            .Property(UiaProperty.AriaProperties, false).Should().Be(UiaValue.Of("current=page"));
        var item = Facts(Node(SemanticRole.TreeItem) with { TreePlace = new TreePlace(2, 3, 5) });
        item.Property(UiaProperty.Level, false).Should().Be(UiaValue.Of(2));
        item.Property(UiaProperty.PositionInSet, false).Should().Be(UiaValue.Of(3));
        item.Property(UiaProperty.SizeOfSet, false).Should().Be(UiaValue.Of(5));
        var disabled = Facts(Node(SemanticRole.Button) with { Disabled = true });
        disabled.Property(UiaProperty.IsEnabled, false).Should().Be(UiaValue.Of(false));
        disabled.Property(UiaProperty.IsKeyboardFocusable, false).Should().Be(UiaValue.Of(false),
            "Tab skips a disabled control, and SetFocus on it is refused");
    }

    /// <summary>A pattern's state is answered only where the pattern is: a button that is not a checkbox has no
    /// toggle state to say, and "not checked" on it would be a lie a reader repeats.</summary>
    [Fact]
    public void APatternsStateIsAnsweredOnlyWhereThePatternIs()
    {
        var button = Facts(Node(SemanticRole.Button));
        foreach (var property in UiaNode.Watched.Where(property => property != UiaProperty.Name))
            button.Property(property, false).Should().Be(UiaValue.Empty, property.ToString());
    }

    // ---- The screen ------------------------------------------------------------------------------

    /// <summary>A node's bounds are client dp; UI Automation speaks physical screen pixels: scaled by the
    /// window's DPI, moved by where its client area stands, and a point asked back the other way.</summary>
    [Fact]
    public void TheScreenTransform_GoesBothWays()
    {
        var screen = new UiaScreen(100, 50, 1.5);

        screen.ToScreen(new Rect(10, 20, 30, 40)).Should().Be((115.0, 80.0, 45.0, 60.0));
        screen.ToClient(115, 80).Should().Be((10f, 20f));
    }

    // ---- A live region ---------------------------------------------------------------------------

    [Fact]
    public void ALiveRegionSays_ItsNameAndItsWords_AtItsUrgency()
    {
        UiaAnnouncement.Of(new LiveAnnouncement(1, "Upload status", "Upload complete", LiveRegionUrgency.Polite))
            .Should().Be(new UiaAnnouncement("Upload status: Upload complete", UiaAnnouncement.MostRecent));
        UiaAnnouncement.Of(new LiveAnnouncement(1, "", "Saved", LiveRegionUrgency.Assertive))
            .Should().Be(new UiaAnnouncement("Saved", UiaAnnouncement.ImportantMostRecent));
        UiaAnnouncement.Of(new LiveAnnouncement(1, "Status", "", LiveRegionUrgency.Polite))
            .Should().BeNull("a region that empties says nothing");
    }

    // ---- The VARIANT -----------------------------------------------------------------------------

    /// <summary>OLE Automation's layout: a tag, three reserved words and a union two pointers wide, so 16 bytes
    /// in a 32-bit process and 24 in a 64-bit one, with the value at offset 8.</summary>
    [Fact]
    public unsafe void AVariantIsLaidOutAsOleAutomationLaysItOut()
    {
        sizeof(UiaVariant).Should().Be(8 + 2 * IntPtr.Size);

        var variant = default(UiaVariant);
        var data = (byte*)&variant + 8;

        UiaVariant.Write(UiaValue.Of(50004), &variant);
        variant.Type.Should().Be(3, "VT_I4");
        (*(int*)data).Should().Be(50004);

        UiaVariant.Write(UiaValue.Of(true), &variant);
        variant.Type.Should().Be(11, "VT_BOOL");
        (*(short*)data).Should().Be(-1, "VARIANT_TRUE");

        UiaVariant.Write(UiaValue.Of(0.25), &variant);
        variant.Type.Should().Be(5, "VT_R8");
        (*(double*)data).Should().Be(0.25);

        UiaVariant.Write(UiaValue.Of("Agree"), &variant);
        variant.Type.Should().Be(8, "VT_BSTR");
        Marshal.PtrToStringBSTR(*(IntPtr*)data).Should().Be("Agree");
        UiaVariant.Clear(&variant);
        variant.Type.Should().Be(0);

        UiaVariant.Write(UiaValue.Empty, &variant);
        variant.Type.Should().Be(0, "VT_EMPTY: UI Automation's default");
    }

    // ---- The tree over a real host ---------------------------------------------------------------

    private sealed record Opened(PhotonHost Host, UiaSettingsPage Page, UiaTree Tree, Func<int> Acted);

    private static readonly UiaScreen Screen = new(100, 50, 1.5);

    private static Opened Open()
    {
        var page = new UiaSettingsPage();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 600);
        var acted = 0;
        var tree = new UiaTree(host, () => Screen, () => acted++);
        Frame(host, tree);
        return new Opened(host, page, tree, () => acted);
    }

    private static float _clock;

    /// <summary>A frame, and the tree told one drew, as the window tells its bridge.</summary>
    private static void Frame(PhotonHost host, UiaTree tree)
    {
        host.RenderFrame(new DisplayListBuilder(), _clock += 16);
        tree.FrameDrawn();
    }

    private static UiaElement Named(UiaTree tree, string label) => tree.Elements.Single(element => element.Node.Label == label);

    [Fact]
    public void TheTreeIsTheHostsSemantics_InReadingOrder_UnderTheWindow()
    {
        var (host, _, tree, _) = Open();

        tree.Elements.Select(element => element.Node).Should().Equal(host.Semantics());
        tree.Elements.Should().HaveCountGreaterThan(5);
        tree.Root.Navigate(UiaProvider.FirstChild).Should().BeSameAs(tree.Elements[0]);
        tree.Root.Navigate(UiaProvider.LastChild).Should().BeSameAs(tree.Elements[^1]);
        for (var i = 0; i < tree.Elements.Count; i++)
        {
            var element = tree.Elements[i];
            element.Navigate(UiaProvider.Parent).Should().BeSameAs(tree.Root);
            element.Navigate(UiaProvider.NextSibling).Should().BeSameAs(i + 1 < tree.Elements.Count ? tree.Elements[i + 1] : null);
            element.Navigate(UiaProvider.PreviousSibling).Should().BeSameAs(i > 0 ? tree.Elements[i - 1] : null);
            element.Navigate(UiaProvider.FirstChild).Should().BeNull("the tree is flat until #1105");
            element.FragmentRoot.Should().BeSameAs(tree.Root);
            element.BoundingRectangle.Should().Be(Screen.ToScreen(element.Node.Bounds));
            element.RuntimeId.Should().Equal(3, element.Serial);
        }
        tree.Elements.Select(element => element.Serial).Should().OnlyHaveUniqueItems();
    }

    /// <summary>
    /// The element a reader holds is the node's for as long as the node lives: a frame that changes the node's
    /// state keeps the element and its runtime id, and the change is reported with the old answer and the new.
    /// Pressing through the Toggle pattern runs the node, and the window is told to draw.
    /// </summary>
    [Fact]
    public void AToggleThroughTheBridge_KeepsTheElement_AndIsReportedAfterTheFrame()
    {
        var (host, _, tree, acted) = Open();
        var agree = Named(tree, "Agree");
        agree.Connected = true;
        tree.TakeChanges().Should().BeEmpty();
        agree.ToggleState.Should().Be(0);

        agree.Toggle();
        acted().Should().Be(1, "the window draws the frame that shows the check");
        Frame(host, tree);

        tree.Find(agree.Id).Should().BeSameAs(agree);
        agree.ToggleState.Should().Be(1);
        tree.TakeChanges().Should().ContainSingle().Which.Should().Be(
            new UiaChange(agree, UiaProperty.ToggleState, UiaValue.Of(0), UiaValue.Of(1)));
        tree.TakeChanges().Should().BeEmpty("a change is told once");
    }

    /// <summary>An element nobody was handed has no reader to tell, so its changes are not raised.</summary>
    [Fact]
    public void AChangeOnAnElementNobodyHolds_IsNotReported()
    {
        var (host, _, tree, _) = Open();
        Named(tree, "Agree").Toggle();
        Frame(host, tree);

        tree.TakeChanges().Should().BeEmpty();
    }

    [Fact]
    public void ExpandingAndSteppingGoThroughTheNodesOwnActions()
    {
        var (host, _, tree, _) = Open();
        var more = Named(tree, "More");
        var volume = Named(tree, "Volume");
        more.Connected = volume.Connected = true;

        more.ExpandCollapseState.Should().Be(0);
        more.Collapse();
        Frame(host, tree);
        more.ExpandCollapseState.Should().Be(0, "collapsing what is closed presses nothing");
        more.Expand();
        volume.SetRange(10);
        Frame(host, tree);

        more.ExpandCollapseState.Should().Be(1);
        volume.RangeNow.Should().Be(5, "one step of the Adjustable's own, toward the value asked");
        volume.RangeMin.Should().Be(0);
        volume.RangeMax.Should().Be(10);
        tree.TakeChanges().Select(change => (change.Element.Id, change.Property)).Should().BeEquivalentTo(
            [(more.Id, UiaProperty.ExpandCollapseState), (volume.Id, UiaProperty.RangeValueValue)]);
    }

    /// <summary>SetFocus lands on the field without running anything, and where the keyboard went is told once.</summary>
    [Fact]
    public void SetFocusLandsInTheField_AndTheMoveIsToldOnce()
    {
        var (host, _, tree, acted) = Open();
        var name = Named(tree, "Name");
        tree.TakeFocusMove().Should().BeNull("nothing holds the keyboard yet");
        name.Value.Should().Be("Ada");
        name.ValueIsReadOnly.Should().BeFalse();

        name.SetFocus();
        acted().Should().Be(1);
        Frame(host, tree);

        tree.FocusedId.Should().Be(name.Id);
        name.PropertyValue(UiaProperty.HasKeyboardFocus).Should().Be(UiaValue.Of(true));
        tree.Root.Focused.Should().BeSameAs(name);
        tree.TakeFocusMove().Should().BeSameAs(name);
        tree.TakeFocusMove().Should().BeNull();
        FluentActions.Invoking(() => Named(tree, "Settings").SetFocus())
            .Should().Throw<COMException>().Which.HResult.Should().Be(UiaProvider.InvalidOperation,
                "a heading takes no keyboard");
    }

    /// <summary>
    /// A position that comes to hold another kind of node is another element: a button that comes to open
    /// something gains a pattern a reader would never ask for again. The one a reader held answers that it is
    /// gone, is handed to the bridge to disconnect, and the children are told changed.
    /// </summary>
    [Fact]
    public void ANewKindOfNodeIsANewElement_AndTheOldOneIsGone()
    {
        var (host, page, tree, _) = Open();
        var save = Named(tree, "Save");
        save.Connected = true;
        tree.TakeRestructured();
        tree.TakeDeparted().Should().BeEmpty();

        page.Save();
        Frame(host, tree);
        tree.TakeDeparted().Should().BeEmpty(
            "nothing read the frame yet, and letting the departed go never reads one: a window nobody listens to "
            + "pays no read for it");

        var saved = Named(tree, "Saved");
        saved.Id.Should().Be(save.Id, "the same position");
        saved.Should().NotBeSameAs(save);
        saved.Serial.Should().NotBe(save.Serial, "a new runtime id: a reader would keep the patterns it read");
        saved.Supports(UiaPattern.ExpandCollapse).Should().BeTrue();
        save.Alive.Should().BeFalse();
        FluentActions.Invoking(() => save.PropertyValue(UiaProperty.Name))
            .Should().Throw<COMException>().Which.HResult.Should().Be(UiaProvider.ElementNotAvailable);
        tree.TakeDeparted().Should().Equal(save);
        tree.TakeRestructured().Should().BeTrue();
        tree.TakeRestructured().Should().BeFalse("told once");
    }

    /// <summary>The element under a point is the smallest node holding it, so a cell is found where its grid is
    /// too; a grid answers its shape and finds the cells the frame built, and each cell its place and grid.</summary>
    [Fact]
    public void AGridFindsItsCells_AndAPointFindsTheCellOverTheGrid()
    {
        var table = new TableView(new UniformTableSpans(1_048_577, 28), new UniformTableSpans(16_385, 96),
            (row, column) => new Text($"{row}:{column}", TypeRole.BodyM))
        {
            PinnedRows = 1,
            PinnedColumns = 1,
            Label = "Ledger",
            Role = TableRole.Grid,
            CellRole = (row, column) => row == 0 ? TableCellRole.ColumnHeader
                : column == 0 ? TableCellRole.RowHeader
                : TableCellRole.Cell,
        };
        var host = new PhotonHost(table, PhotonTheme.Instance, TestSettings.Light, 900, 600) { SmoothScroll = false };
        var tree = new UiaTree(host, () => Screen);
        Frame(host, tree);
        Frame(host, tree);

        var grid = tree.Elements.Single(element => element.Node.Role == SemanticRole.Grid);
        grid.Supports(UiaPattern.Grid).Should().BeTrue();
        grid.RowCount.Should().Be(1_048_577);
        grid.ColumnCount.Should().Be(16_385);
        var cell = grid.Item(3, 2);
        cell.Should().NotBeNull();
        cell!.Node.Label.Should().Be("3:2");
        (cell.Row, cell.Column, cell.RowSpan, cell.ColumnSpan).Should().Be((3, 2, 1, 1));
        cell.ContainingGrid.Should().BeSameAs(grid);
        grid.Item(1_000_000, 2).Should().BeNull("a grid of a million rows builds the ones in view");

        var (left, top, width, height) = cell.BoundingRectangle;
        tree.Root.ElementAt(left + width / 2, top + height / 2).Should().BeSameAs(cell);
        var (gridLeft, gridTop, _, _) = grid.BoundingRectangle;
        tree.Root.ElementAt(gridLeft - 10, gridTop - 10).Should().BeNull("off every node is the window itself");
    }
}
