using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's AppBar (spec B3): a 56dp bar — title 20/600 single-line ellipsis, optional
/// leading (48×48 back IconButton by convention), trailing actions (Standard IconButtons by convention:
/// spec B3 says THREE, then an overflow ActionSheet, Phase C). Horizontal padding 4dp; the title gets
/// 12dp when there is no leading slot. v1 fences: the scrolled Surface+E2 elevation swap joins the
/// scroll-linking system; safe-area top painting joins the host insets; titleAlign Platform (iOS
/// center) joins the platform services — v1 renders leading-aligned.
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

    /// <summary>Scrolled state (owner-driven until scroll linking): Surface fill under the content.</summary>
    public bool Scrolled { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Navigation slot, then the component's own (§3.10).
        var slot = NavigationTheme.Merge(theme.Navigation, Style);
        var row = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Cross = CrossAlign.Center,
        };
        if (Leading is { } leading) row.Add(leading);

        // The SCREEN's heading (spec B3 a11y), not a size: the bar names where you are, so it is the
        // one level-1 on the page and the anchor a reader jumps to. The heading is a semantics node
        // around the title, never a property of a text inside it (Flutter's Semantics(header: true)):
        // it is named by whatever the title holds, and gives the web its `h1` where the title is text
        // and the bridges their heading trait. The title's look is what its box states.
        var titleType = new TypeStyle(slot?.TitleSize ?? 20, slot?.TitleLineHeight ?? 26,
            slot?.TitleWeight ?? FontWeight.SemiBold, 0, 1.3f);
        var titleGap = slot?.TitleGap ?? Space.S2;
        var titlePad = new Box(new BoxStyle
        {
            Padding = new EdgeInsets(Leading is null ? slot?.TitleInset ?? Space.S3 : titleGap, 0, titleGap, 0),
            Content = new ContentStyle { Role = TypeRole.Title, Type = titleType, MaxLines = 1 },
        }, new MergeSemantics(Title, headingLevel: 1));
        row.Add(new Flexible(titlePad));

        if (Actions is { } actions)
        {
            foreach (var action in actions) row.Add(action);
        }

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = slot?.AppBarHeight ?? 56,
            Padding = EdgeInsets.Symmetric(slot?.AppBarPaddingX ?? 4, 0),
            // The bar's ink and its icon size, handed down to everything it draws (Flutter's IconTheme of
            // the foreground colour): the title inherits the colour, and a glyph beside it or in an action
            // that names neither takes these. An IconButton names its own tint, so it keeps it.
            Foreground = slot?.TitleColor ?? theme.TextPrimary,
            Content = new ContentStyle { IconSize = IconSize.Md },
            Background = Scrolled ? slot?.Background ?? theme.Surface : null,
            Elevation = Scrolled ? slot?.ScrolledElevation ?? 2 : 0,
        }, row);
    }
}
