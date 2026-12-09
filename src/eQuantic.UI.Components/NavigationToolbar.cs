using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The row at the top of a bar: a leading slot, the title, and the actions at the end (Flutter's
/// <c>NavigationToolbar</c>). <see cref="AppBar"/> and <c>SliverAppBar</c> draw the same toolbar, so it is written
/// once, from the theme's navigation slot the bar was handed.
/// <para>
/// It is the row and nothing around it: the box that gives the bar its height, its padding and its look belongs to the bar,
/// which differs between a bar that stays and one that collapses.
/// </para>
/// </summary>
internal sealed class NavigationToolbar
{
    private readonly IAppTheme _theme;
    private readonly NavigationTheme? _slot;
    private readonly VisualNode? _leading;
    private readonly IReadOnlyList<VisualNode>? _actions;

    /// <param name="theme">The theme the bar draws in.</param>
    /// <param name="slot">The navigation slot the bar's own style was laid over, or <c>null</c> for the component's
    /// defaults.</param>
    /// <param name="leading">The slot before the title, a back button by convention.</param>
    /// <param name="actions">What stands at the end of the row.</param>
    public NavigationToolbar(IAppTheme theme, NavigationTheme? slot, VisualNode? leading, IReadOnlyList<VisualNode>? actions)
    {
        _theme = theme;
        _slot = slot;
        _leading = leading;
        _actions = actions;
    }

    /// <summary>The screen's heading, set as the bar sets its title: the screen's LEVEL-1 HEADING (spec B3 a11y), not a
    /// size. The bar names where you are, so it is the one level-1 on the page and the anchor a reader jumps to. The level
    /// is independent of the type scale, which is what the override beside it is, so declaring it moves nothing on screen
    /// and gives the web its <c>h1</c> and the bridges their heading trait.</summary>
    /// <param name="content">The title's text.</param>
    public Text Title(string content) =>
        new(content, TypeRole.Title, _slot?.TitleColor ?? _theme.TextPrimary, maxLines: 1)
        {
            HeadingLevel = 1,
            StyleOverride = new TypeStyle(_slot?.TitleSize ?? 20, _slot?.TitleLineHeight ?? 26,
                _slot?.TitleWeight ?? FontWeight.SemiBold, 0, 1.3f),
        };

    /// <summary>The row: the leading slot, the title taking what the actions leave, the actions.</summary>
    /// <param name="title">The title, or <c>null</c> for a toolbar whose title is drawn elsewhere (a collapsing bar's
    /// expanded title lives in its flexible space): the actions still stand at the end.</param>
    public Row Build(VisualNode? title)
    {
        var row = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Cross = CrossAlign.Center,
        };
        if (_leading is { } leading) row.Add(leading);

        if (title is null)
        {
            row.Add(new Spacer());
        }
        else
        {
            var titleGap = _slot?.TitleGap ?? Space.S2;
            var titlePad = new Box(new BoxStyle
            {
                Padding = new EdgeInsets(_leading is null ? _slot?.TitleInset ?? Space.S3 : titleGap, 0, titleGap, 0),
            }, title);
            row.Add(new Flexible(titlePad));
        }

        if (_actions is { } actions)
        {
            foreach (var action in actions) row.Add(action);
        }
        return row;
    }
}
