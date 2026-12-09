using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's AppBar (spec B3): a 56dp bar — title 20/600 single-line ellipsis, optional
/// leading (48×48 back IconButton by convention), up to THREE trailing Standard IconButtons
/// (overflow goes to an ActionSheet, Phase C — more than 3 throws). Horizontal padding 4dp; the
/// title gets 12dp when there is no leading slot. The scrolled Surface+E2 elevation swap is
/// declared in the bar's <see cref="BoxStyle.Scrolled"/>, so a bar inside a header follows that header's scroll. v1
/// fences: safe-area top painting joins the host insets; titleAlign Platform (iOS center) joins the platform
/// services — v1 renders leading-aligned.
/// <para>
/// The title is the screen's LEVEL-1 HEADING (spec B3 a11y). Nothing checks that a screen has only
/// one — that assert is the handoff's and is still missing — but the bar is the screen's name, so a
/// second level-1 beside it is the mistake, not this.
/// </para>
/// </summary>
public sealed class AppBar : StatelessComponent
{
    public AppBar(string title, NavigationTheme? style = null)
    {
        Title = title;
        Style = style;
    }

    public string Title { get; init; }

    /// <summary>This component's own look, laid over the theme's <see cref="IAppTheme.Navigation"/> slot with
    /// <see cref="NavigationTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public NavigationTheme? Style { get; init; }

    /// <summary>Leading slot — a back IconButton by convention (48×48).</summary>
    public VisualNode? Leading { get; init; }

    /// <summary>
    /// Up to three Standard IconButtons (spec) — more must overflow to an ActionSheet. Checked
    /// HERE, where the fourth one is written, and not inside Build: a contract enforced mid-render
    /// throws once per frame, on a thread far from the mistake, and the boundary that keeps a
    /// component's failure from taking the page down would (correctly) contain it into a red panel
    /// instead of telling the author what they typed. Dialog and TextInput already validate this way.
    /// </summary>
    public IReadOnlyList<IconButton>? Actions
    {
        get;
        init => field = value is { Count: > 3 }
            ? throw new ArgumentException("AppBar takes at most 3 actions (spec B3) — overflow belongs in an ActionSheet.", nameof(Actions))
            : value;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Navigation slot, then the component's own (§3.10).
        var slot = NavigationTheme.Merge(theme.Navigation, Style);
        var toolbar = new NavigationToolbar(theme, slot, Leading, Actions);
        var row = toolbar.Build(toolbar.Title(Title));

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = slot?.AppBarHeight ?? 56,
            Padding = EdgeInsets.Symmetric(slot?.AppBarPaddingX ?? 4, 0),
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
