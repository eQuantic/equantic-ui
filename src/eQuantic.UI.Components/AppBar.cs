using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's AppBar (spec B3): a 56dp bar — title 20/600 single-line ellipsis, optional
/// leading (48×48 back IconButton by convention), trailing actions (Standard IconButtons by convention:
/// spec B3 says THREE, then an overflow ActionSheet, Phase C). Horizontal padding 4dp; the title gets
/// 12dp when there is no leading slot. The scrolled Surface+E2 elevation swap is declared in the bar's
/// <see cref="BoxStyle.Scrolled"/>, so a bar inside a header follows that header's scroll. v1 fences:
/// safe-area top painting joins the host insets; titleAlign Platform (iOS center) joins the platform
/// services — v1 renders leading-aligned.
/// <para>
/// The title, the leading slot and the actions are NODES, as Flutter's <c>AppBar(leading:, title:,
/// actions:)</c> takes its <c>Widget</c>s: a string is one, and so are a logo, a row of a glyph and a word, an
/// avatar or a button. The bar draws them in its own chrome and hands them the look it used to stamp
/// on its own text: the title the title's role, type and one line, and the bar's contents their ink
/// and the 24dp icon size (Flutter's <c>DefaultTextStyle</c> and <c>IconTheme</c>). It never inspects
/// what it was handed.
/// </para>
/// <para>
/// The title is the screen's LEVEL-1 HEADING (spec B3 a11y), whatever it holds: the bar puts it inside a
/// <see cref="MergeSemantics"/> with a heading level, so the whole title is ONE heading named by what it
/// says (a row of two texts, or a logo's label) and no <see cref="Text"/> of it is a heading of its own.
/// Nothing checks that a screen has only one — that assert is the handoff's and is still missing — but the
/// bar is the screen's name, so a second level-1 beside it is the mistake, not this. The leading and the
/// actions stay outside the heading.
/// </para>
/// </summary>
public sealed class AppBar : StatelessComponent
{
    /// <param name="title">The screen's name, drawn in the title's look and heard as the screen's one level-1 heading.</param>
    /// <param name="leading">Leading slot — a back IconButton by convention (48×48).</param>
    /// <param name="actions">The trailing actions, in order. Spec B3 says three, more overflowing to an
    /// ActionSheet, as Material's guidance does: it is guidance and the bar caps nothing.</param>
    /// <param name="style">This component's own look, laid over the theme's <see cref="IAppTheme.Navigation"/> slot with
    /// <see cref="NavigationTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</param>
    public AppBar(VisualNode title, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null,
        NavigationTheme? style = null)
    {
        Title = title;
        Leading = leading;
        Actions = actions;
        Style = style;
    }

    public VisualNode Title { get; init; }

    /// <summary>This component's own look, laid over the theme's <see cref="IAppTheme.Navigation"/> slot with
    /// <see cref="NavigationTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public NavigationTheme? Style { get; init; }

    /// <summary>Leading slot — a back IconButton by convention (48×48).</summary>
    public VisualNode? Leading { get; }

    /// <summary>The trailing actions, drawn after the title in the order given: Standard IconButtons by
    /// convention. Spec B3 says three and overflow to an ActionSheet, as Material's guidance does; the bar
    /// caps nothing.</summary>
    public IReadOnlyList<VisualNode>? Actions { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Navigation slot, then the component's own (§3.10).
        var slot = NavigationTheme.Merge(theme.Navigation, Style);
        var toolbar = new NavigationToolbar(theme, slot, Leading, Actions);
        var row = toolbar.Build(Title);

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = slot?.AppBarHeight ?? 56,
            Padding = EdgeInsets.Symmetric(slot?.AppBarPaddingX ?? 4, 0),
            // The bar's ink and its icon size, handed down to everything it draws (Flutter's IconTheme of
            // the foreground colour): the title inherits the colour, and a glyph beside it or in an action
            // that names neither takes these. An IconButton names its own tint, so it keeps it.
            Foreground = toolbar.Ink,
            Content = toolbar.Contents,
            // The scrolled look is the bar's to declare, not an owner's to flip: inside a header (a Pinned, or the bar
            // of a SliverAppBar) it follows that header's scroll by itself (#1770).
            Scrolled = new StyleDiff
            {
                Background = slot?.Background ?? theme.Surface,
                Elevation = slot?.ScrolledElevation ?? 2,
            },
        }, row);
    }
}
