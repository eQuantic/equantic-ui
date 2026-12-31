using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A canvas that listens, standing in ordinary layout under a column that draws one word (#97): a sunburst under its hub, a
/// chart under its labels. The canvas drew and never heard, because what paints nothing takes no pointer and the
/// canvas inherited that. The page says where it was pressed, in the canvas's own points.
/// <c>tests/e2e/tests/canvas-pointer.spec.ts</c> presses it.
/// </summary>
[Page("/dial")]
public sealed class DialPage : StatefulComponent
{
    private string _heard = "nothing";

    public override VisualNode Build(ComponentContext context)
    {
        var fill = context.Theme.Colors(Variant.Primary).Base;
        return Column(gap: Space.S4, children: [
            Text($"The dial heard {_heard}."),
            Row(children: [
                Stack(width: 240, height: 160, children: [
                    Canvas(painter => painter.FillRect(new Rect(0, 0, 240, 160), fill), width: 240, height: 160,
                        onPointerDown: at => SetState(() => _heard = $"{at.X:0}, {at.Y:0}"),
                        label: "The dial"),
                    Column(width: SizeValue.Fill, height: SizeValue.Fill, children: [Text("Over the dial")]),
                ]),
            ]),
        ]);
    }
}
