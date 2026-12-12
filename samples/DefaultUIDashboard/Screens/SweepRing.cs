using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A progress ring of the sample's own (#1559): its sweep and its percentage move to the progress on a curve, built
/// in C# from an <see cref="AnimatedBuilder"/> and a <see cref="Canvas"/>, with no line of JavaScript. Each press of
/// Advance moves the target a quarter on, and the ring sets off from where it is, even mid-run.
/// <para>
/// Written once: the dashboard transpiles this file for its <c>/layout</c> page and the desktop sample compiles the
/// same file for its layout section, so both targets draw one tree.
/// </para>
/// </summary>
public sealed class SweepRing : StatefulComponent
{
    private const float Size = 96;
    private const float Outer = 46;
    private const float Inner = 36;

    private double _progress = 0.25;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var track = theme.SurfaceSubtle;
        var sweepColor = theme.Colors(Variant.Primary).Base;

        return Row(gap: Space.S4, cross: CrossAlign.Center, children: [
            AnimatedBuilder(_progress, shown => Row(gap: Space.S3, cross: CrossAlign.Center, children: [
                Canvas(painter => Draw(painter, shown, track, sweepColor), width: Size, height: Size),
                Text($"{(int)(shown * 100)}%", TypeRole.Title),
            ]), motion: Motion.Enter, from: 0),
            Button("Advance", onPressed: Advance),
        ]);
    }

    private void Advance() => SetState(() => _progress = _progress >= 1 ? 0.25 : _progress + 0.25);

    /// <summary>The track, a full turn, and the sweep over it from twelve o'clock, clockwise.</summary>
    private static void Draw(ICanvasPainter painter, double shown, ColorToken track, ColorToken sweepColor)
    {
        var center = new Point(Size / 2, Size / 2);
        var turn = 2 * (float)Math.PI;
        var start = -(float)Math.PI / 2;
        painter.FillAnnularSector(center, Inner, Outer, 0, turn, track);
        painter.FillAnnularSector(center, Inner, Outer, start, start + (turn * (float)shown), sweepColor);
    }
}
