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
/// The title is the screen's LEVEL-1 HEADING (spec B3 a11y) unless the bar says another level, whatever it
/// holds: the bar puts it inside a <see cref="MergeSemantics"/> with a heading level, so the whole title is ONE heading named by what it
/// says (a row of two texts, or a logo's label) and no <see cref="Text"/> of it is a heading of its own.
/// Nothing checks that a screen has only one — that assert is the handoff's and is still missing. A bar that
/// stands beside the one naming the screen, over a second pane, takes its own <see cref="HeadingLevel"/>, a 2.
/// The leading and the actions stay outside the heading.
/// </para>
/// </summary>
public sealed class AppBar : StatelessComponent
{
    /// <param name="title">The screen's name, drawn in the title's look and heard as one heading, the screen's level 1 unless
    /// <paramref name="headingLevel"/> says another.</param>
    /// <param name="leading">Leading slot — a back IconButton by convention (48×48).</param>
    /// <param name="actions">The trailing actions, in order. Spec B3 says three, more overflowing to an
    /// ActionSheet, as Material's guidance does: it is guidance and the bar caps nothing.</param>
    /// <param name="style">This component's own look, laid over the theme's <see cref="IAppTheme.Navigation"/> slot with
    /// <see cref="NavigationTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</param>
    /// <param name="headingLevel">The level of the heading the title is, 1 to 6: 1 for the bar that names the screen, and
    /// the next one down for a bar over a part of it. It changes nothing that is drawn.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">A <paramref name="headingLevel"/> outside 1 to 6.</exception>
    public AppBar(VisualNode title, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null,
        NavigationTheme? style = null, int headingLevel = 1)
    {
        Title = title;
        Leading = leading;
        Actions = actions;
        Style = style;
        HeadingLevel = NavigationToolbar.Level(headingLevel);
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

    /// <summary>The level of the heading the title is, 1 to 6: 1, the screen's own, unless the bar was given another.</summary>
    public int HeadingLevel { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Navigation slot, then the component's own (§3.10).
        var slot = NavigationTheme.Merge(theme.Navigation, Style);
        var toolbar = new NavigationToolbar(theme, slot, Leading, Actions, HeadingLevel);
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
