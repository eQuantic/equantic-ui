using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>Which edge a <see cref="Drawer"/> slides from (logical: Start mirrors in RTL).</summary>
public enum DrawerEdge : byte
{
    Start = 0,
    End = 1,
}

/// <summary>
/// The design system's side Drawer (wave 3b): a full-height E3 Surface panel anchored to the
/// start/end edge over a dismissible scrim — navigation, filters, detail panes. Fully CONTROLLED
/// (the caller owns <see cref="Open"/>; scrim tap fires <see cref="OnDismiss"/>), declarative like
/// Dialog/BottomSheet: build it open, remove it closed. The panel wraps in <see cref="Presence"/>
/// so it fades in through the state-transition system.
/// Focus is trapped in the panel on web while open, and returns to the invoker on close (§10).
/// v1 fences: lateral slide motion (PresenceMotion gains SlideStart with the motion pack),
/// drag-to-close (the DragDismiss horizontal axis), §10's preferred initial focus (the selected
/// item — the trap takes the first focusable today).
/// </summary>
public sealed class Drawer : StatelessComponent
{
    public Drawer(VisualNode content, bool open, Action? onDismiss = null, ModalTheme? style = null,
        DrawerEdge edge = DrawerEdge.Start, float width = 320)
    {
        Edge = edge;
        Width = width;
        Content = content;
        Open = open;
        OnDismiss = onDismiss;
        Style = style;
    }

    public VisualNode Content { get; init; }
    public bool Open { get; init; }
    public Action? OnDismiss { get; init; }
    public DrawerEdge Edge { get; }

    /// <summary>Panel width in dp (spec: 320 fits a nav list with 48dp rows).</summary>
    public float Width { get; }

    /// <summary>
    /// This drawer's own style, member by member ahead of the theme's <see cref="IAppTheme.Modal"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ModalTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = ModalTheme.Merge(theme.Modal, Style);
        // IN THE FLOW there is no open or closed: the panel is placed, therefore it is there.
        // `Open` governs whether the LAYER exists, and in the flow there is no layer.
        if (!Open && !context.InFlow) return new Box();

        var layer = new Stack();
        layer.Add(new Pressable(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Scrim,
        }), OnDismiss,
            label: SdkStrings.Dismiss));

        var panel = new Box(new BoxStyle
        {
            Width = Width,
            // Full height belongs to the EDGE it is pinned to. In the flow it has no edge, so it
            // hugs its content — a panel stretching a documentation section is not the panel.
            Height = context.InFlow ? default : SizeValue.Fill,
            Background = theme.Surface,
            // The drawer's own style over the surfaces' slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either
            // names, or today's.
            Elevation = slot?.DrawerElevation ?? 3,
            Padding = slot?.DrawerPadding ?? EdgeInsets.All(Space.S4),
        }, Content);

        if (context.InFlow) return panel;

        layer.Add(Edge == DrawerEdge.Start
            ? new Positioned(new Presence(panel), top: 0, bottom: 0, start: 0)
            : new Positioned(new Presence(panel), top: 0, bottom: 0, end: 0));

        // Escape closes it, the way every dialog on every platform does. Declared as an ordinary
        // Shortcut rather than taught to each realizer: the node already exists on web and native,
        // and its "last registered wins" dispatch IS the stacking rule — a sheet opened over a
        // dialog takes the key, and closes first.
        var overlay = new Overlay(layer);
        return OnDismiss is { } escape ? new Shortcut(overlay, KeyChord.Escape, escape) : overlay;
    }
}
