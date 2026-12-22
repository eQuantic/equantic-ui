using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A list row that reveals ONE action when swiped towards the end (spec B21). One, deliberately: a
/// hidden action is already hard to find, and a drawer of three is a menu nobody can aim at — if
/// there are several, the row belongs in a long-press menu instead.
/// <para>
/// The action is a REAL button behind the row, not a painted hint, so it is reachable by keyboard
/// and by assistive tech even when nobody ever swipes. That is what makes the gesture an
/// accelerator rather than the only way in.
/// </para>
/// <para>
/// CONTROLLED, like the gesture it sits on: <see cref="Open"/> is the caller's state, and
/// <see cref="OnOpenChanged"/> fires when a release crosses half the action's width. A list that
/// allows one open row at a time is a caller that closes the others — the row does not police it.
/// </para>
/// </summary>
public sealed class SwipeableRow : StatelessComponent
{
    public SwipeableRow(VisualNode child, VisualNode actionTitle, VisualNode actionIcon,
        Action? onAction = null, ListTheme? style = null)
    {
        Child = child;
        ActionTitle = actionTitle;
        ActionIcon = actionIcon;
        OnAction = onAction;
        Style = style;
    }

    public VisualNode Child { get; init; }
    /// <summary>
    /// What the revealed action shows under its icon: its words, or a node of the developer's own (#1615). A
    /// <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is drawn as a caption on one line,
    /// in the action's colour. The action is named by the words inside it, on both targets.
    /// </summary>
    public VisualNode ActionTitle { get; init; }
    /// <summary>
    /// What the revealed action shows above its title: <c>Icon(Icons.Trash)</c>, or a node of the developer's own
    /// (#2091). It is drawn in a box that states the slot's icon size and the action's colour, as the box around the
    /// title states its colour, so an <see cref="Icon"/> that names neither is drawn as the action's glyph always was.
    /// </summary>
    public VisualNode ActionIcon { get; }
    public Action? OnAction { get; init; }

    public Variant ActionVariant { get; init; } = Variant.Destructive;

    public bool Open { get; init; }
    public Action<bool>? OnOpenChanged { get; init; }

    /// <summary>
    /// This row's own style, member by member ahead of the theme's <see cref="IAppTheme.List"/> slot: a member left
    /// null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ListTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var colors = theme.Colors(ActionVariant);
        // The row's own style over the theme's List slot (§3.10). The action's width is a comfortable thumb
        // target, not a whole screen, and it is also how far the row slides open.
        var slot = ListTheme.Merge(theme.List, Style);
        var actionWidth = slot?.SwipeActionWidth ?? 96;

        var actionContent = new Column(gap: slot?.SwipeActionGap ?? 3)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        // The action's look, stated on the box around its icon for whatever it is (#2091).
        actionContent.Add(new Box(new BoxStyle
        {
            Foreground = colors.OnBase,
            Content = new ContentStyle { IconSize = slot?.SwipeIconSize ?? IconSize.Dense },
        }, ActionIcon));
        // The action's look, stated on the box around its title for whatever it is (#1615).
        actionContent.Add(new Box(new BoxStyle
        {
            Foreground = colors.OnBase,
            Content = new ContentStyle { Role = TypeRole.Caption, MaxLines = 1 },
        }, ActionTitle));

        var action = new Pressable(new Box(new BoxStyle
        {
            Width = actionWidth,
            Height = SizeValue.Fill,
            Background = colors.Base,
        }, actionContent), OnAction);
        // No Label: the action is named by the words of its title, as both targets name a control that states none
        // (#1615).

        var surface = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = slot?.SwipeSurface ?? theme.Surface,
        }, Child);

        // The action sits BEHIND, pinned to the end; the row slides over it.
        var revealed = new Stack();
        revealed.Add(new Positioned(action, top: 0, bottom: 0, end: 0));
        // Past half the action's width the row stays open; short of it it springs back.
        revealed.Add(new Draggable(surface, offset => OnOpenChanged?.Invoke(offset <= -actionWidth / 2))
        {
            Axis = DragAxis.Horizontal,
            Min = -actionWidth,
            Max = 0,
            RestOffset = Open ? -actionWidth : 0,
        });

        return new Box(new BoxStyle { Width = SizeValue.Fill, Clip = true }, revealed);
    }
}
