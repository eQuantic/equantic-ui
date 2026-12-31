using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose bar asks for nodes further down it to be brought into view (#676): a step the press adds, a line already on
/// screen, a tab in a strip read each way, and a row of a panel under a header of its own.
/// <c>tests/e2e/tests/node-in-view.spec.ts</c> reads where each one lands.
/// </summary>
[Page("/in-view")]
public sealed class InViewPage : StatefulComponent
{
    /// <summary>How tall the page's floating bar is, and the panel's pinned header.</summary>
    public const float Bar = 56, Header = 40;

    private readonly GlobalKey _step = new("step");
    private readonly GlobalKey _intro = new("intro");
    private readonly GlobalKey _tab = new("tab");
    private readonly GlobalKey _arabic = new("arabic");
    private readonly GlobalKey _row = new("row");
    private readonly GlobalKey _last = new("last");
    private bool _more;

    public override VisualNode Build(ComponentContext context) => Column(children: [
        new Pinned(Box(new BoxStyle { Height = Bar, Background = context.Theme.Surface }, Row(gap: Space.S2, children: [
            Button("Next step", onPressed: Next),
            Button("Intro", onPressed: () => _intro.EnsureVisible()),
            Button("Tab", onPressed: () => _tab.EnsureVisible(horizontal: ScrollAlignment.Center)),
            Button("Arabic", onPressed: () => _arabic.EnsureVisible(horizontal: ScrollAlignment.Start)),
            Button("Row", onPressed: () => _row.EnsureVisible(vertical: ScrollAlignment.Start)),
            Button("Row at once", onPressed: () => _row.EnsureVisible(vertical: ScrollAlignment.Start, animated: false)),
            Button("Last", onPressed: () => _last.EnsureVisible()),
            Button("There and back", onPressed: ThereAndBack),
        ])),
            @float: true),
        Gap(100),
        new Box(new BoxStyle { Height = 30 }, Text("The intro")) { GlobalKey = _intro },
        Gap(20),
        Strip(TextDirection.LeftToRight, _tab, "Tab"),
        Strip(TextDirection.RightToLeft, _arabic, "Arabic"),
        Gap(900),
        _more ? new InViewStep { GlobalKey = _step } : Text("One step so far"),
        Gap(900),
        ScrollView(Column(children: [
            Pinned(Box(new BoxStyle { Height = Header, Background = context.Theme.Surface }, Text("The panel's header"))),
            .. Enumerable.Range(0, 30).Select(i => new Box(new BoxStyle { Height = 50 }, Text($"Row {i}"))
            {
                GlobalKey = i == 15 ? _row : null,
            }),
        ]), height: 300),
        Gap(900),
        new Box(new BoxStyle { Height = 30 }, Text("The last line")) { GlobalKey = _last },
        Gap(900),
    ]);

    /// <summary>Asks before it sets the state: the step is not in the tree yet.</summary>
    private void Next()
    {
        _step.EnsureVisible(vertical: ScrollAlignment.Start);
        SetState(() => _more = true);
    }

    /// <summary>The last line, and then the intro, which is above where the first ask leaves the page.</summary>
    private void ThereAndBack()
    {
        _last.EnsureVisible();
        _intro.EnsureVisible();
    }

    private static VisualNode Strip(TextDirection direction, GlobalKey key, string name) =>
        Directionality(direction, ScrollView(Row(children: Enumerable.Range(0, 20)
            .Select(i => new Box(new BoxStyle { Width = 100, Height = 40 }, Text($"{name} {i}")) { GlobalKey = i == 12 ? key : null })
            .ToArray()), ScrollAxis.Horizontal, width: 500));
}
