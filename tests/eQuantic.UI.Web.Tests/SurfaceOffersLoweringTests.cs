using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The C# web producer's half of what a formula written with help needs from the realizers (#989, 7d; its TypeScript
/// twin is in <c>anchored.spec.ts</c> and <c>sheet-surface-web.spec.ts</c>): a sheet surface's options and notes lowered
/// as a code surface's are, its door naming the list and pointing at its highlighted option, and a code surface a
/// listbox hangs from (a formula bar's field, whose list stands outside its clip) a textbox that completes from it.
/// </summary>
public class SurfaceOffersLoweringTests
{
    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, PhotonTheme.Instance).Render();

    private static Column Options()
    {
        var list = new Column(gap: 0);
        foreach (var name in new[] { "SUM", "SUMIF" })
            list.Add(new Pressable(new Text(name, TypeRole.BodyM), () => { },
                role: PressableRole.Option,
                label: name));
        return list;
    }

    [Fact]
    public void ASheetSurfacesDoor_NamesItsList_AndPointsAtTheHighlightedOption()
    {
        var sheet = new SheetController(20, 6);
        var tree = Render(new SheetSurface(new Box(), sheet)
        {
            Label = "Sheet",
            Options = Options(),
            OptionsOrigin = new Point(96, 56),
            HighlightedOption = 0,
            Notes = [new Positioned(new Text("SUM(number1, ...)", TypeRole.BodyM), top: 120, start: 96)],
        });

        var door = Walk(tree).Single(node => node.Tag == "textarea");
        var list = Walk(tree).Single(node => node.Attributes.GetValueOrDefault("role") == "listbox");
        door.Attributes.GetValueOrDefault("aria-autocomplete").Should().Be("list");
        door.Attributes.GetValueOrDefault("aria-controls").Should().Be(list.Attributes["id"]);
        door.Attributes.GetValueOrDefault("aria-activedescendant").Should().Be(list.Attributes["id"] + "-0");
        // A textbox does not name the list it controls, so the list carries its field's name (axe: aria-input-field-name).
        list.Attributes.GetValueOrDefault("aria-label").Should().Be("Sheet");
        Walk(tree).Should().Contain(node => node.Attributes.GetValueOrDefault("class") == "eq-code-note");
    }

    [Fact]
    public void ASheetSurfaceThatOffersNothing_SaysNoList()
    {
        var tree = Render(new SheetSurface(new Box(), new SheetController(20, 6)) { Label = "Sheet" });

        var door = Walk(tree).Single(node => node.Tag == "textarea");
        door.Attributes.Should().NotContainKey("aria-autocomplete");
        door.Attributes.Should().NotContainKey("aria-controls");
    }

    /// <summary>
    /// A formula bar's door is a textarea, which HTML allows no role but the textbox it is: it never takes the combobox
    /// role nor the aria-expanded only a combobox takes (axe's aria-allowed-role failed the page on it), and names the
    /// list, points at its option and says it completes from it, as a code surface's own options make its door say.
    /// </summary>
    [Fact]
    public void ACodeSurfaceAListboxHangsFrom_StaysATextboxThatCompletesFromIt()
    {
        var field = new CodeSurface(new Box(), new CodeEditorController("=co")) { Label = "Formula bar" };
        var open = Walk(Render(new Anchored(field, Options(),
            open: true,
            panelRole: AnchorPanelRole.Listbox,
            activeIndex: 0))).Single(node => node.Tag == "textarea");

        open.Attributes.Should().NotContainKey("role");
        open.Attributes.GetValueOrDefault("aria-haspopup").Should().Be("listbox");
        open.Attributes.Should().NotContainKey("aria-expanded");
        open.Attributes.GetValueOrDefault("aria-activedescendant").Should().Be(open.Attributes["aria-controls"] + "-0");
        open.Attributes.GetValueOrDefault("aria-autocomplete").Should().Be("list");
        open.Attributes.GetValueOrDefault("aria-multiline").Should().Be("true");
        // A textbox does not name the list it controls, as a combobox would, so the list carries the field's name.
        var list = Walk(Render(new Anchored(field, Options(),
            open: true,
            panelRole: AnchorPanelRole.Listbox,
            activeIndex: 0)))
            .Single(node => node.Attributes.GetValueOrDefault("role") == "listbox");
        list.Attributes.GetValueOrDefault("aria-label").Should().Be("Formula bar");

        var closed = Walk(Render(new Anchored(new CodeSurface(new Box(), new CodeEditorController("=")) { Label = "Formula bar" },
            Options(),
            open: false,
            panelRole: AnchorPanelRole.Listbox))).Single(node => node.Tag == "textarea");
        closed.Attributes.Should().NotContainKey("role");
        closed.Attributes.Should().NotContainKey("aria-expanded");
        closed.Attributes.Should().NotContainKey("aria-controls");
        closed.Attributes.Should().NotContainKey("aria-autocomplete");
    }

    [Fact]
    public void ACodeSurfaceNoListboxHangsFrom_StaysAMultilineTextbox()
    {
        var door = Walk(Render(new CodeSurface(new Box(), new CodeEditorController("x")) { Label = "Code" }))
            .Single(node => node.Tag == "textarea");

        door.Attributes.Should().NotContainKey("role");
        door.Attributes.GetValueOrDefault("aria-multiline").Should().Be("true");
    }
}
