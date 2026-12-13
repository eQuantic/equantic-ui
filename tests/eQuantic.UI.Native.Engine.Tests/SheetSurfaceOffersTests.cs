using eQuantic.UI.Code;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a sheet's surface offers and explains over its grid while a formula is typed (#989, 7d), on Photon: the list's
/// options are read with the one the keyboard is on selected, a press on an option or on a note is theirs and never the
/// grid's, whose press would commit the entry, and a code surface a listbox hangs from (a formula bar's field) is the
/// combobox its list is said from, as a text entry is.
/// </summary>
public class SheetSurfaceOffersTests
{
    private static PhotonHost Host(VisualNode root) => new(root, PhotonTheme.Instance, ThemeMode.Light, 600, 400);

    /// <summary>A sheet editing B2, its surface offering two options over its grid at (100, 60) and a note under
    /// them, a press on an option recorded.</summary>
    private sealed class Offering(SheetController sheet, List<string> picked, float noteTop = 120) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var list = new Column(gap: 0);
            foreach (var name in new[] { "SUM", "SUMIF" })
            {
                list.Add(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(24) },
                    new Text(name, TypeRole.BodyM)), () => picked.Add(name))
                {
                    Role = PressableRole.Option,
                    Label = name,
                    Selected = name == "SUM",
                    CanRequestFocus = false,
                });
            }
            var note = new Box(new BoxStyle { Width = SizeValue.Fixed(160), Height = SizeValue.Fixed(24) },
                new Text("SUM(number1, ...)", TypeRole.BodyM));
            return new SheetSurface(new Box(new BoxStyle { Width = SizeValue.Fixed(600), Height = SizeValue.Fixed(400) }), sheet)
            {
                Label = "Sheet",
                Options = list,
                OptionsOrigin = new Point(100, 60),
                HighlightedOption = 0,
                Notes = [new Positioned(note, top: noteTop, start: 100)],
            };
        }
    }

    private static (SheetController Sheet, PhotonHost Host, List<string> Picked) Offered(float noteTop = 120)
    {
        var sheet = new SheetController(40, 12);
        SheetScrolls.Place(sheet);
        sheet.Selection = new SheetRange(new CellRef(1, 1));
        sheet.HandleText("=");
        var picked = new List<string>();
        var host = Host(new Offering(sheet, picked, noteTop));
        host.RenderFrame(new DisplayListBuilder());
        return (sheet, host, picked);
    }

    [Fact]
    public void TheSemanticsTree_HoldsTheOptions_TheHighlightedOneSelected()
    {
        var (_, host, _) = Offered();

        host.Semantics().Where(node => node.Role == SemanticRole.Option).Select(node => (node.Label, node.Selected))
            .Should().Equal([("SUM", (bool?)true), ("SUMIF", (bool?)false)]);
    }

    [Fact]
    public void APressOnAnOption_IsTheOptions_AndNotTheGrids()
    {
        var (sheet, host, picked) = Offered();
        var selection = sheet.Selection;

        // The second row, 24 tall under the first, which stands at (100, 60).
        host.PressDown(150, 60 + 24 + 12);
        host.PressUp(150, 60 + 24 + 12);

        picked.Should().Equal("SUMIF");
        sheet.Editing.Should().BeTrue("the cell is still being edited");
        sheet.Selection.Should().Be(selection);
    }

    [Fact]
    public void APressOnANote_ReachesNoCell()
    {
        var (sheet, host, picked) = Offered();

        host.PressDown(150, 130);
        host.PressUp(150, 130);

        sheet.Editing.Should().BeTrue("a press over what the sheet explains commits nothing");
        picked.Should().BeEmpty();
    }

    /// <summary>The pointer over what the sheet offers or explains is the list's and the note's, as a press there is: the
    /// grid under them answers the beam of the cell being edited, or the cross of its fill handle, where a code surface's
    /// note over its code says the arrow (#989).</summary>
    [Fact]
    public void ThePointerOverAnOption_IsTheOptions_AndOverANote_IsTheNotes()
    {
        // The same sheet with nothing offered: the grid answers a beam at the point, so a list that stands there and
        // still says it is the grid's is the defect, and not a cursor the grid never had.
        var sheet = new SheetController(40, 12);
        SheetScrolls.Place(sheet);
        sheet.Selection = new SheetRange(new CellRef(1, 1));
        sheet.HandleText("=");
        var bare = Host(new SheetSurface(new Box(new BoxStyle { Width = SizeValue.Fixed(600), Height = SizeValue.Fixed(400) }), sheet));
        bare.RenderFrame(new DisplayListBuilder());
        // B2 is the cell being edited, at (140, 54) and 96 by 28. The list stands over it from y 60, 120 wide from x 100,
        // and in a second sheet a note stands there too, 160 wide, so x 230 is the note's and no row's.
        var (_, listed, _) = Offered();
        var (_, noted, _) = Offered(noteTop: 60);

        bare.CursorAt(150, 72).Should().NotBe(CursorShape.Default, "without offers the grid answers there");
        bare.CursorAt(230, 70).Should().NotBe(CursorShape.Default, "and there");
        listed.CursorAt(150, 72).Should().Be(CursorShape.Pointer, "over an option the pointer is the option's, a press");
        noted.CursorAt(230, 70).Should().Be(CursorShape.Default, "over a note the pointer is the note's");
    }

    [Fact]
    public void WithoutOffers_APressOnTheSameCell_CommitsTheEntry()
    {
        // The press above lands on a cell when nothing is offered there: the entry is committed, so the swallow above
        // is the offers' and not a press the sheet ignores.
        var sheet = new SheetController(40, 12);
        sheet.Selection = new SheetRange(new CellRef(1, 1));
        sheet.HandleText("=");
        var host = Host(new SheetSurface(new Box(new BoxStyle { Width = SizeValue.Fixed(600), Height = SizeValue.Fixed(400) }), sheet));
        host.RenderFrame(new DisplayListBuilder());

        host.PressDown(150, 130);
        host.PressUp(150, 130);

        sheet.Editing.Should().BeFalse();
    }

    /// <summary>A formula bar's field in small: a code surface in a box, its list of names the panel of an anchored
    /// listbox around it, the row the keyboard is on its active one.</summary>
    private sealed class Bar : StatefulComponent
    {
        private static readonly string[] Names = ["CONCAT", "CONCATENATE", "COUNT"];
        private readonly CodeEditorController _entry = new("=co");
        private int _active;

        public void Move(int to) => SetState(() => _active = to);

        public override VisualNode Build(ComponentContext context)
        {
            var list = new Column(gap: 0);
            for (var i = 0; i < Names.Length; i++)
            {
                list.Add(new Pressable(new Text(Names[i], TypeRole.BodyM), () => { })
                {
                    Role = PressableRole.Option,
                    Label = Names[i],
                    Selected = i == _active,
                    CanRequestFocus = false,
                });
            }
            var field = new CodeSurface(new Box(new BoxStyle { Width = SizeValue.Fixed(240), Height = SizeValue.Fixed(28) }), _entry)
            {
                Label = "Formula bar",
            };
            return new Anchored(new Box(new BoxStyle { Width = SizeValue.Fixed(240) }, field), list)
            {
                Open = true,
                PanelRole = AnchorPanelRole.Listbox,
                ActiveIndex = _active,
            };
        }
    }

    [Fact]
    public void ACodeSurfaceAListboxHangsFrom_IsAnEditableComboBox_AndItsActiveRowIsSaid()
    {
        var bar = new Bar();
        var host = Host(bar);
        host.RenderFrame(new DisplayListBuilder(), 0);

        var field = host.Semantics().Single(node => node.Label == "Formula bar");
        field.Role.Should().Be(SemanticRole.EditableComboBox);
        field.Expanded.Should().Be(true);
        host.TakeAnnouncements();

        bar.Move(1);
        host.RenderFrame(new DisplayListBuilder(), 2000);

        host.TakeAnnouncements().Should().ContainSingle().Which.Should().BeEquivalentTo(
            new LiveAnnouncement(field.Id, "", "CONCATENATE", LiveRegionUrgency.Polite),
            "the option the arrows reach is said from the field that keeps the keyboard, as a Select's is");
    }

    [Fact]
    public void ACodeSurfaceNoListboxHangsFrom_StaysACodeField()
    {
        var host = Host(new CodeSurface(new Box(new BoxStyle { Width = SizeValue.Fixed(240), Height = SizeValue.Fixed(28) }),
            new CodeEditorController("x")) { Label = "Code" });
        host.RenderFrame(new DisplayListBuilder());

        host.Semantics().Single(node => node.Label == "Code").Role.Should().Be(SemanticRole.CodeField);
    }
}
