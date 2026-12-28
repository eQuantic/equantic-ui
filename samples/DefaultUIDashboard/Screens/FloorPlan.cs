using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The venue's floor, which two fingers carry, scale and turn (#1663): a <c>Scalable</c> around a window that shows the plan
/// where the fingers put it. One finger over it scrolls the page and presses a room, and with the keyboard on it plus and
/// minus zoom. The plan never grows past four times its size nor shrinks under half of it: the reading's scale is held there
/// before it is applied.
/// <para>
/// It says what it is under it, which <c>tests/e2e/tests/gestures.spec.ts</c> reads, and it is the same component on the web
/// and on Photon.
/// </para>
/// </summary>
public sealed class FloorPlan : StatefulComponent
{
    private const float Smallest = 0.5f;
    private const float Largest = 4f;
    private static readonly Rect Window = new(0, 0, 320, 200);

    /// <summary>Where the plan is now, and where it was as the gesture began.</summary>
    private Transform2D _plan = Transform2D.Scale(1);
    private Transform2D _before = Transform2D.Scale(1);

    private string _room = "no room";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        return Column(gap: Space.S2, children: [
            Scalable(
                Box(new BoxStyle
                {
                    Width = Window.Width,
                    Height = Window.Height,
                    Clip = true,
                    Background = theme.SurfaceSubtle,
                    BorderWidth = 1,
                    BorderColor = theme.Border,
                    CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
                },
                Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Transform = _plan },
                    Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [
                        Positioned(Room(context, "Hall", 150, 100), top: 24, start: 24),
                        Positioned(Room(context, "Stage", 90, 60), top: 24, start: 190),
                        Positioned(Room(context, "Bar", 90, 60), top: 104, start: 190),
                    ]))),
                onUpdate: fingers => SetState(() => _plan = Held(fingers).ApplyTo(_before, Window)),
                onStart: _ => _before = _plan,
                label: "Floor plan"),
            Group(Text(Said(), TypeRole.BodyL, theme.TextPrimary), "Plan"),
        ]);
    }

    /// <summary>The reading, with the scale the plan has room for.</summary>
    private ScaleReading Held(ScaleReading fingers) => fingers with
    {
        Scale = Math.Clamp(fingers.Scale, Smallest / _before.ScaleX, Largest / _before.ScaleX),
    };

    private string Said() => string.Create(CultureInfo.InvariantCulture,
        $"{_plan.ScaleX:0.00} times its size, at {Whole(_plan.TranslateX)}, {Whole(_plan.TranslateY)}, turned {Whole(_plan.RotationDegrees)}°, {_room} chosen");

    private static int Whole(float value) => (int)MathF.Round(value);

    private VisualNode Room(ComponentContext context, string name, float width, float height)
    {
        var theme = context.Theme;
        return Pressable(
            Box(new BoxStyle
            {
                Width = width,
                Height = height,
                Padding = EdgeInsets.All(Space.S2),
                Background = _room == name ? theme.Colors(Variant.Primary).Base : theme.Surface,
                BorderWidth = 1,
                BorderColor = theme.Border,
            },
            Text(name, TypeRole.BodyM, _room == name ? theme.Colors(Variant.Primary).OnBase : theme.TextPrimary)),
            onPressed: () => SetState(() => _room = name));
    }
}
