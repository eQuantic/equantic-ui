using eQuantic.Samples;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.Console;

/// <summary>
/// The scenes of a formula written with help, drawn for the cross-target check (#989, 7.2): five sheets, each put in
/// its state by the C# in <see cref="SheetGoldens"/> when the page is built, on the server and again in the browser,
/// each under the id of the golden it is compared with. <c>scripts/check-cross-target-goldens.cs</c> opens this page
/// in a browser, photographs each scene by its id and holds it to the PNG Photon's Reference backend drew from the same
/// scenes (<c>SpreadsheetGoldenTests</c>).
/// <para>
/// No page links here and the navigation does not list it: its text is set in a face whose characters are boxes, which
/// is how the two targets agree on where text stands, and the page that shows a sheet to a visitor is <c>/sheet</c>.
/// </para>
/// </summary>
[Page("/sheet-goldens", Title = "Sheet goldens — eQuantic Console")]
public sealed class SheetGoldensScreen : StatefulComponent
{
    private readonly SheetController _threeReferences = SheetGoldens.ThreeReferences();
    private readonly SheetController _pointedRange = SheetGoldens.APointedRange();
    private readonly SheetController _hint = SheetGoldens.TheHint();
    private readonly SheetController _list = SheetGoldens.TheList();
    private readonly SheetController _formulaBarsList = SheetGoldens.TheFormulaBarsList();

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S5, cross: CrossAlign.Start, children: [
            Text("The sheet's formula scenes", TypeRole.Heading, context.Theme.TextPrimary),
            Text("Five sheets in the state a formula being written puts them in, in a face as wide as Photon's measurer "
                + "measures. The check photographs each by its id.", TypeRole.BodyM, context.Theme.TextSecondary),
            Scene("sheet-formula-three-references", _threeReferences),
            Scene("sheet-formula-pointed-range", _pointedRange),
            Scene("sheet-formula-hint", _hint),
            Scene("sheet-formula-list", _list),
            Scene("sheet-formula-bar-list", _formulaBarsList),
        ]);

    private static VisualNode Scene(string id, SheetController sheet) =>
        new Box(new BoxStyle(), SheetGoldens.Scene(sheet)) { Bookmark = id };
}
