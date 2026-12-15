using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A live dot that pulses and a typing line whose dots fade in turn (#713), each a few <c>LoopMotion</c> nodes, with no
/// controller and no line of JavaScript. The ring around the dot is a <c>Scale</c> loop inside a <c>Fade</c> loop on one
/// period and curve, and hides under Reduce Motion, which leaves the dot. The three dots fade back and forth a third of
/// a period apart.
/// <para>
/// Written once: the dashboard transpiles this file for its <c>/layout</c> page and the desktop sample compiles the
/// same file for its layout section, so both targets draw one tree.
/// </para>
/// </summary>
public sealed class LiveIndicators : StatelessComponent
{
    private const float LiveDotSize = 10;
    private const float TypingDotSize = 6;
    private const int PulseMs = 1600;
    private const int TypingMs = 900;

    public override VisualNode Build(ComponentContext context)
    {
        var live = context.Theme.Colors(Variant.Success).Base;
        var typing = context.Theme.TextSecondary;
        return Row(gap: Space.S6, cross: CrossAlign.Center, children: [
            Row(gap: Space.S2, cross: CrossAlign.Center, children: [
                Stack(align: Alignment.Center, width: 28, height: 28, children: [
                    LoopMotion(
                        LoopMotion(Dot(live, LiveDotSize), LoopEffect.Scale, 1, 2.6f, PulseMs, Curve.Decelerate,
                            hideAtRest: true),
                        LoopEffect.Fade, 0.6f, 0, PulseMs, Curve.Decelerate, hideAtRest: true),
                    Dot(live, LiveDotSize),
                ]),
                Text("Live", TypeRole.Label),
            ]),
            Row(gap: Space.S2, cross: CrossAlign.Center, children: [
                Text("Someone is typing", TypeRole.Label),
                Row(gap: Space.S1, cross: CrossAlign.Center, children: [
                    TypingDot(typing, 0), TypingDot(typing, 1f / 3), TypingDot(typing, 2f / 3),
                ]),
            ]),
        ]);
    }

    /// <summary>One dot of the typing line, <paramref name="phase"/> of the period ahead of the first.</summary>
    private static VisualNode TypingDot(ColorToken color, float phase) =>
        LoopMotion(Dot(color, TypingDotSize), LoopEffect.Fade, 0.3f, 1, TypingMs, repeat: AnimationRepeat.Reverse,
            phase: phase);

    private static VisualNode Dot(ColorToken color, float size) =>
        Box(new BoxStyle { Width = size, Height = size, Background = color, CornerRadius = new CornerRadii(Radius.Full) });
}
