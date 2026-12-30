using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// Pull a list past its top to refresh it (spec B22). The indicator is REVEALED by the pull rather
/// than pushed by it: the content slides down over a spinner that was always there, which is why
/// the gesture reads as uncovering something instead of stretching it.
/// <para>
/// CONTROLLED: <see cref="Refreshing"/> is the caller's state. While it is true the content stays
/// held down at the indicator's height — the work is visibly in flight — and the caller lowers it
/// when the fetch returns. <see cref="OnRefresh"/> fires once, on the release that passed the
/// threshold; a pull that falls short springs back and asks for nothing.
/// </para>
/// </summary>
public sealed class PullToRefresh : StatelessComponent
{
    public PullToRefresh(VisualNode child, Action? onRefresh = null, ProgressTheme? style = null)
    {
        Child = child;
        OnRefresh = onRefresh;
        Style = style;
    }

    public VisualNode Child { get; init; }
    public Action? OnRefresh { get; init; }

    public bool Refreshing { get; init; }

    /// <summary>
    /// This refresh's own style, member by member ahead of the theme's <see cref="IAppTheme.Progress"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ProgressTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // Its own style over the progress slot over the SDK's (docs/ELEMENT-TREE-PLAN.md §3.10).
        var slot = ProgressTheme.Merge(ProgressTheme.Merge(ProgressTheme.Default, theme.Progress), Style)!;
        // How far the content must travel before the release counts as a request.
        var threshold = slot.RefreshThreshold ?? 0;

        var indicator = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = threshold,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        var look = slot.RefreshSpinner!.ApplyTo(new BoxStyle(), theme, Variant.Primary);
        VisualNode spinner = new Spinner(look.Content?.IconSize ?? IconSize.Dense, look.Foreground);
        // The size and the ink are the spinner's own to draw; anything else its look states is a box around it.
        if (SelectionParts.NeedsABox(look)) spinner = Framed(look, spinner);
        if (slot.RefreshSurface is { } surface && !surface.StatesNothing())
            spinner = Framed(surface.ApplyTo(new BoxStyle(), theme, Variant.Primary), spinner);
        indicator.Add(spinner);

        var content = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = theme.Background,
        }, Child);

        var stack = new Stack();
        stack.Add(new Positioned(indicator, top: 0, start: 0, end: 0));
        stack.Add(new Draggable(content, offset =>
            {
                if (offset >= threshold) OnRefresh?.Invoke();
            },
            axis: DragAxis.Vertical,
            min: 0,
            max: threshold,
            // Held down while the work is in flight — the spinner stays uncovered until it lands.
            // IN THE FLOW nothing can be pulled, so the resting state is the one that SHOWS what
            // this component is: the indicator, uncovered (see InFlow).
            restOffset: Refreshing || context.InFlow ? threshold : 0));

        return new Box(new BoxStyle { Width = SizeValue.Fill, Clip = true }, stack);
    }

    /// <summary><paramref name="child"/> in the box <paramref name="look"/> states: in its middle where the look states a
    /// size, and spaced by the look's padding alone where the box hugs it.</summary>
    private static VisualNode Framed(BoxStyle look, VisualNode child)
    {
        var wide = look.Width.Kind != SizeKind.Hug;
        var high = look.Height.Kind != SizeKind.Hug;
        if (!wide && !high) return new Box(look, child);
        var middle = new Row(gap: 0)
        {
            Width = wide ? SizeValue.Fill : SizeValue.Hug,
            Height = high ? SizeValue.Fill : SizeValue.Hug,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        middle.Add(child);
        return new Box(look, middle);
    }
}
