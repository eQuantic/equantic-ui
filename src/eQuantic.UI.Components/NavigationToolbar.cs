using System;
using System.Collections.Generic;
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
    private readonly int _headingLevel;

    /// <param name="theme">The theme the bar draws in.</param>
    /// <param name="slot">The navigation slot the bar's own style was laid over, or <c>null</c> for the component's
    /// defaults.</param>
    /// <param name="leading">The slot before the title, a back button by convention.</param>
    /// <param name="actions">What stands at the end of the row.</param>
    /// <param name="headingLevel">The level of the heading the title is.</param>
    public NavigationToolbar(IAppTheme theme, NavigationTheme? slot, VisualNode? leading, IReadOnlyList<VisualNode>? actions,
        int headingLevel)
    {
        _theme = theme;
        _slot = slot;
        _leading = leading;
        _actions = actions;
        _headingLevel = headingLevel;
    }

    /// <summary>The level a bar was given, refused where it is no heading's, at the bar the app wrote and not in the
    /// build of the <see cref="MergeSemantics"/> it draws.</summary>
    /// <param name="headingLevel">The level, 1 to 6.</param>
    public static int Level(int headingLevel) => headingLevel is >= 1 and <= 6
        ? headingLevel
        : throw new ArgumentOutOfRangeException(nameof(headingLevel), headingLevel, "A bar's title is a heading of level 1 to 6.");

    /// <summary>The bar's ink, handed down to everything it draws (Flutter's <c>IconTheme</c> of the foreground colour):
    /// the title inherits it, and a glyph beside it or in an action that names no tint takes it.</summary>
    public ColorToken Ink => _slot?.TitleColor ?? _theme.TextPrimary;

    /// <summary>What the bar hands the nodes it draws: the 24dp icon size (Flutter's <c>IconTheme</c>).</summary>
    public ContentStyle Contents => new() { IconSize = IconSize.Md };

    /// <summary>The title's look, stated as the bar's box states it and not stamped on a text: the title role, the slot's
    /// size, line height and weight, on one line. It is what <see cref="Heading"/> inherits, whatever the title
    /// holds.</summary>
    public ContentStyle TitleLook =>
        new()
        {
            Role = TypeRole.Title,
            Type = new TypeStyle(_slot?.TitleSize ?? 20, _slot?.TitleLineHeight ?? 26,
                _slot?.TitleWeight ?? FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f)),
            MaxLines = 1,
        };

    /// <summary>The bar's heading (spec B3 a11y), not a size: the bar names where you are, so its title is the level-1 on
    /// the page and the anchor a reader jumps to, unless the bar was given another level, as one beside the bar that names
    /// the screen is. The heading is a semantics node around the title, never a
    /// property of a text inside it (Flutter's <c>Semantics(header: true)</c>): it is named by whatever the title holds, and
    /// gives the web its <c>h1</c> where the title is text and the bridges their heading trait. The level is independent of
    /// the type scale, so declaring it moves nothing on screen.</summary>
    /// <param name="title">The title, any node.</param>
    public MergeSemantics Heading(VisualNode title) => new(title, _headingLevel);

    /// <summary>The row: the leading slot, the title taking what the actions leave, the actions.</summary>
    /// <param name="title">The title, which the row sets as a <see cref="Heading"/> in its <see cref="TitleLook"/>, or
    /// <c>null</c> for a toolbar whose title is drawn elsewhere (a collapsing bar's expanded title lives in its flexible
    /// space): the actions still stand at the end.</param>
    public Row Build(VisualNode? title)
    {
        // No gap, and centred on the cross axis: a Row's own defaults.
        var row = new Row { Width = SizeValue.Fill, Height = SizeValue.Fill };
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
                Content = TitleLook,
            }, Heading(title));
            row.Add(new Flexible(titlePad));
        }

        if (_actions is { } actions)
        {
            foreach (var action in actions) row.Add(action);
        }
        return row;
    }
}
