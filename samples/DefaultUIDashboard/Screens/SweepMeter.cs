using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A meter as wide as its room (#2751): a bar that moves to its progress on a curve, drawn on a <c>Canvas</c> that fills
/// the width it is given, inside an <c>AnimatedBuilder</c>. The canvas is painted once the browser has laid its box out,
/// on every frame of the run, and the percentage beside it says the value the same frame drew.
/// </summary>
public sealed class SweepMeter : StatefulComponent
{
    private const float Thickness = 12;

    private double _progress = 0.25;

    public override VisualNode Build(ComponentContext context)
    {
        var track = context.Theme.SurfaceSubtle;
        var bar = context.Theme.Colors(Variant.Primary).Base;

        return Column(gap: Space.S3, cross: CrossAlign.Start, children: [
            Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 480 }, AnimatedBuilder(_progress, shown =>
                Column(gap: Space.S2, children: [
                    Text($"Filled {(int)(shown * 100)}%", TypeRole.Label),
                    Canvas(painter => Draw(painter, shown, track, bar), width: SizeValue.Fill, height: Thickness,
                        label: "Meter"),
                ]), motion: Motion.Enter, from: 0)),
            Button("Fill more", onPressed: () => SetState(() => _progress = _progress >= 1 ? 0.25 : _progress + 0.25)),
        ]);
    }

    private static void Draw(ICanvasPainter painter, double shown, ColorToken track, ColorToken bar)
    {
        var width = painter.Size.Width;
        painter.FillRect(new Rect(0, 0, width, Thickness), track, Thickness / 2);
        painter.FillRect(new Rect(0, 0, width * (float)shown, Thickness), bar, Thickness / 2);
    }
}
