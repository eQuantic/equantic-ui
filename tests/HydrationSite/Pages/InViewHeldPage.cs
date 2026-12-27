using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose nodes stand in what does not simply scroll (#676): a tab in a header the page pins, asked for with a step
/// further down, a cell of a table, which scrolls its own grid, and a line of a list drawn at half its size.
/// <c>tests/e2e/tests/node-in-view.spec.ts</c> reads where each one lands.
/// </summary>
[Page("/in-view/held")]
public sealed class InViewHeldPage : StatefulComponent
{
    /// <summary>How tall the page's pinned header is, and a row of its table.</summary>
    public const float Header = 48, Line = 28;

    private readonly GlobalKey _step = new("step");
    private readonly GlobalKey _tab = new("tab");
    private readonly GlobalKey _cell = new("cell");
    private readonly GlobalKey _half = new("half");

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Pinned(Box(new BoxStyle { Height = Header, Background = context.Theme.Surface }, Row(gap: Space.S2, children: [
            Button("Step and tab", onPressed: StepAndTab),
            Button("Tab", onPressed: () => _tab.EnsureVisible(vertical: ScrollAlignment.Center, horizontal: ScrollAlignment.Center)),
            Button("Cell", onPressed: () => _cell.EnsureVisible()),
            Button("Half", onPressed: () => _half.EnsureVisible(vertical: ScrollAlignment.Start)),
            ScrollView(Row(children: Enumerable.Range(0, 20)
                .Select(i => new Box(new BoxStyle { Width = 100, Height = 40 }, Text($"Tab {i}")) { GlobalKey = i == 12 ? _tab : null })
                .ToArray()), ScrollAxis.Horizontal, width: 300),
        ]))),
        Gap(100),
        // A window of 300 over 40 rows: three rows past its end are built, and the last of them carries the key.
        TableView(new UniformTableSpans(40, Line), new UniformTableSpans(3, 100), Cell, pinnedRows: 1, width: 400, height: 300),
        Gap(900),
        new Box(new BoxStyle { Height = 30 }, Text("The step")) { GlobalKey = _step },
        Gap(900),
        Box(new BoxStyle { Height = 300, Transform = Transform2D.Scale(0.5f) }, ScrollView(Column(children: [
            .. Enumerable.Range(0, 60).Select(i => new Box(new BoxStyle { Height = 50 }, Text($"Half {i}"))
            {
                GlobalKey = i == 30 ? _half : null,
            }),
        ]), height: 300)),
        Gap(900),
    ]);

    private VisualNode Cell(int row, int column) => new Box(new BoxStyle { Height = Line }, Text($"Cell {row}:{column}"))
    {
        GlobalKey = row == 13 && column == 1 ? _cell : null,
    };

    /// <summary>The step, and then the tab, whose header is on screen wherever the page goes.</summary>
    private void StepAndTab()
    {
        _step.EnsureVisible(vertical: ScrollAlignment.Start);
        _tab.EnsureVisible(horizontal: ScrollAlignment.Center);
    }
}
