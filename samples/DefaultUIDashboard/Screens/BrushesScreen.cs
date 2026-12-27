using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A box's fill is a brush (#2528): each scene is a fill whose pixels the browser's readings are known for, at a size
/// of its own on a white page, and under them one brush of each kind is held in a component's state
/// (<see cref="KeptBrushes"/>). <c>tests/e2e/tests/brushes.spec.ts</c> reads both.
/// </summary>
[Page("/brushes", Title = "Brushes — eQuantic Console")]
public sealed class BrushesScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var black = new ColorToken(Color.Black);
        var white = new ColorToken(Color.White);
        var between = Brush.Linear(GradientLine.Between(new Point(0, 0), new Point(1, 1)), black, white);

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = white,
            Padding = EdgeInsets.All(Space.S4),
        },
        Column(gap: Space.S4, children: [
            Scene("scene-five", 400, 240, new BoxStyle
            {
                Background = Brush.Linear(GradientLine.Angle(30), new ColorToken(Color.FromRgb(255, 0, 0)),
                    new GradientStop(new ColorToken(Color.FromRgb(255, 255, 0)), 0.2f),
                    new GradientStop(new ColorToken(Color.FromRgb(0, 255, 0)), 0.5f),
                    new GradientStop(new ColorToken(Color.FromRgb(0, 0, 255)), 0.8f), black),
            }),
            Scene("scene-wide", 400, 240, new BoxStyle { Background = between }),
            Scene("scene-tall", 240, 400, new BoxStyle { Background = between }),
            Scene("scene-circle", 400, 240, new BoxStyle
            {
                Background = Brush.Radial(new Point(0.25f, 0.5f), RadialExtent.ClosestSideCircle, black, white),
            }),
            Scene("scene-over", 400, 40, new BoxStyle
            {
                Background = Brush.Layered(Brush.Linear(GradientDirection.ToRight, black, white),
                    new ColorToken(new Color(255, 0, 0, 128))),
            }),
            Scene("scene-border", 200, 60, new BoxStyle
            {
                Background = Brush.Linear(GradientDirection.ToRight, black, white),
                BorderWidth = 20,
                BorderColor = new ColorToken(Color.Transparent),
            }),
            KeptBrushes(),
        ]));
    }

    private static VisualNode Scene(string name, float width, float height, BoxStyle fill) =>
        new Box(fill with { Width = width, Height = height })
        {
            Bookmark = name,
        };
}
