using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// An app bar that collapses into its toolbar (Flutter's <c>SliverAppBar</c>, #1558). It occupies
/// <see cref="ExpandedHeight"/>, or its toolbar's height when that is greater, and collapses to the toolbar as the view
/// scrolls: the toolbar (the leading slot and the actions) stays at the viewport's start, the title shrinks from
/// <see cref="FlexibleSpaceBar.ExpandedTitleScale"/> into it, and the flexible space's background fades and moves by its
/// <see cref="CollapseMode"/>. Pinned, it stays at the viewport's start once collapsed, under the headers before it; not
/// pinned, it collapses and then scrolls away with the content.
/// <para>
/// The toolbar's height, the bar's fill and elevation and its title's look are the theme's navigation slot, laid under
/// <see cref="Style"/> as <see cref="AppBar"/>'s are: the view hands the sliver its theme beside its constraints, so its
/// geometry and the bar it draws agree under any theme. Its geometry is a <see cref="SliverPersistentHeader"/>'s.
/// </para>
/// <para>
/// There is no builder of the shrink offset, where Flutter has one: the look of the collapse is declared on the boxes the
/// bar writes as <see cref="BoxStyle.Collapsed"/>, and the realizers follow it with nothing built again. The toolbar is a
/// <see cref="Pinned"/> header nested in the bar's, so it stays at the top by geometry, and its accessibility frame with
/// it, and not by a look that would leave the frame where it was.
/// </para>
/// </summary>
public sealed class SliverAppBar : Sliver
{
    // Flutter pads a flexible space's title from the bottom start: 72 when the bar has a leading slot, 16 when it has none,
    // and 16 from the bottom.
    private const float TitleInsetWithLeading = 72;
    private const float TitleInset = 16;
    private const float TitleBottom = 16;

    /// <param name="title">The bar's title, the screen's name: any node, set as <see cref="AppBar"/> sets its title, in the
    /// slot's title look and as one heading, the screen's level 1 unless <paramref name="headingLevel"/> says another, a
    /// <see cref="MergeSemantics"/> around it.</param>
    /// <param name="leading">The slot before the title, a back button by convention.</param>
    /// <param name="actions">What stands at the end of the toolbar.</param>
    /// <param name="flexibleSpace">The background, and how the title and the background move as the bar collapses; with
    /// none, the title stays in the toolbar.</param>
    /// <param name="expandedHeight">The height the bar occupies expanded; the toolbar's when it is less. A bar with
    /// nothing to collapse (this at or below the toolbar's height, zero by default) is drawn collapsed, as Flutter draws it:
    /// the title is the toolbar's and the flexible space's background is not drawn.</param>
    /// <param name="pinned">Whether the bar stays at the viewport's start once collapsed.</param>
    /// <param name="style">This bar's own look, laid over the theme's <see cref="IAppTheme.Navigation"/> slot with
    /// <see cref="NavigationTheme.Merge"/>.</param>
    /// <param name="headingLevel">The level of the heading the title is, 1 to 6, as <see cref="AppBar"/> takes it.</param>
    /// <exception cref="ArgumentOutOfRangeException">An <paramref name="expandedHeight"/> below zero, or not a number, or a
    /// <paramref name="headingLevel"/> outside 1 to 6.</exception>
    public SliverAppBar(VisualNode? title = null, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null,
        FlexibleSpaceBar? flexibleSpace = null, float expandedHeight = 0, bool pinned = false, NavigationTheme? style = null,
        int headingLevel = 1)
    {
        // Compared so that NaN, which is greater than nothing and less than nothing, is refused as well: it would make the
        // bar's height and the extent it collapses by NaN, and the view's arithmetic with them.
        if (!(expandedHeight >= 0))
            throw new ArgumentOutOfRangeException(nameof(expandedHeight), expandedHeight, "A bar's height is zero or more.");
        Title = title;
        Leading = leading;
        Actions = actions;
        FlexibleSpace = flexibleSpace;
        ExpandedHeight = expandedHeight;
        Pinned = pinned;
        Style = style;
        HeadingLevel = NavigationToolbar.Level(headingLevel);
    }

    public VisualNode? Title { get; }

    public VisualNode? Leading { get; }

    public IReadOnlyList<VisualNode>? Actions { get; }

    public FlexibleSpaceBar? FlexibleSpace { get; }

    /// <summary>The height the bar occupies expanded.</summary>
    public float ExpandedHeight { get; }

    /// <summary>Whether the bar stays at the viewport's start once it has collapsed.</summary>
    public bool Pinned { get; }

    /// <summary>This bar's own look, laid over the theme's navigation slot.</summary>
    public NavigationTheme? Style { get; }

    /// <summary>The level of the heading the title is, 1 to 6: 1, the screen's own, unless the bar was given another.</summary>
    public int HeadingLevel { get; }

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
    {
        var toolbar = ToolbarHeight(Slot(context));
        return SliverPersistentHeader.GeometryFor(Math.Max(ExpandedHeight, toolbar), toolbar, Pinned, constraints);
    }

    public override VisualNode Build(SliverConstraints constraints, SliverContext context)
    {
        var slot = Slot(context);
        var toolbarHeight = ToolbarHeight(slot);
        var height = Math.Max(ExpandedHeight, toolbarHeight);
        var collapse = height - toolbarHeight;
        var geometry = SliverPersistentHeader.GeometryFor(height, toolbarHeight, Pinned, constraints);
        if (geometry.LastBuilt < geometry.FirstBuilt) return SliverPersistentHeader.Gap(height);

        var theme = context.Theme;
        var toolbar = new NavigationToolbar(theme, slot, Leading, Actions, HeadingLevel);
        // A bar with nothing to collapse has collapsed already. Flutter's FlexibleSpaceBar takes the fraction
        // clampDouble(1 - (current - min) / delta, 0, 1), and clampDouble answers the maximum for the NaN a delta of zero makes
        // of the quotient: the bar is drawn fully collapsed. Its title is then the toolbar's, at its own size and as the
        // one heading, there is no flexible region for a title to stand in, and the background is left out: the collapsed look
        // of a background has an opacity of 0 in every mode, so drawing it would paint a layer nothing ever shows.
        var flexibleSpace = collapse > 0 ? FlexibleSpace : null;

        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        if (flexibleSpace is not null && flexibleSpace.Background is { } background)
        {
            // The background moves down inside the bar as it collapses, past the bar's end, so it is cut at the bar's edges,
            // as Flutter's ClipRect cuts it: drawn over the rows below, it would also take their presses, once transparent
            // as well (#2774). The cut is a box around the background and not the bar's own: the bar draws its shadow
            // outside its edges, and its toolbar pins against the view, which a bar that clips would stand in for.
            stack.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Clip = true },
                new Box(new BoxStyle
                {
                    Width = SizeValue.Fill,
                    Height = SizeValue.Fill,
                    Collapsed = BackgroundLook(flexibleSpace.CollapseMode, collapse),
                }, background)));
        }

        var column = new Column { Width = SizeValue.Fill, Height = SizeValue.Fixed(height) };
        // The toolbar is a header nested in the bar: it pins inside it, at the viewport's start while the bar collapses
        // (under the headers before the bar, as the bar is), and leaves with the bar's end. It collapses nothing itself,
        // so the boxes in it still follow the bar's fraction.
        column.Add(new Pinned(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(toolbarHeight),
            Padding = EdgeInsets.Symmetric(slot?.AppBarPaddingX ?? 4, 0),
        }, toolbar.Build(flexibleSpace is null ? Title : null)), constraints.Overlap));
        if (flexibleSpace is not null && Title is { } title)
            column.Add(new Flexible(ExpandedTitle(toolbar, title, flexibleSpace.ExpandedTitleScale)));
        stack.Add(column);

        var bar = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(height),
            // The bar's ink and its icon size, handed down to everything it draws, as AppBar's are.
            Foreground = toolbar.Ink,
            Content = toolbar.Contents,
            Background = slot?.Background ?? theme.Surface,
            Collapsed = new StyleDiff { Elevation = slot?.ScrolledElevation ?? 2 },
        }, stack);
        return SliverPersistentHeader.Hold(bar, height, toolbarHeight, Pinned, constraints);
    }

    /// <summary>The bar's slot: the theme's navigation slot with this bar's own style laid over it.</summary>
    private NavigationTheme? Slot(SliverContext context) => NavigationTheme.Merge(context.Theme.Navigation, Style);

    private static float ToolbarHeight(NavigationTheme? slot) => slot?.AppBarHeight ?? 56;

    /// <summary>The title as the expanded bar draws it: at the bottom start, padded, <paramref name="scale"/> times its
    /// size and shrinking to its own as the bar collapses. The scale is about the box's centre, so a translate by half the
    /// growth brings the bottom-start corner back; both are linear in the collapse, so the corner stays put at every
    /// fraction and not only at the ends.</summary>
    private VisualNode ExpandedTitle(NavigationToolbar toolbar, VisualNode title, float scale)
    {
        var shift = (scale - 1) / 2;
        // The title's look and its heading are the toolbar's, as in the bar that does not collapse: the bar's one
        // heading is here when the toolbar holds none, at every fraction.
        var scaled = new Box(new BoxStyle
        {
            Transform = Transform2D.Scale(scale).WithFractionalTranslate(shift, -shift),
            Collapsed = new StyleDiff { Transform = Transform2D.Scale(1) },
            Content = toolbar.TitleLook,
        }, toolbar.Heading(title));
        var padded = new Box(new BoxStyle
        {
            Padding = new EdgeInsets(Leading is null ? TitleInset : TitleInsetWithLeading, 0, 0, TitleBottom),
        }, scaled);
        var region = new Stack(Alignment.BottomStart) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        region.Add(padded);
        return region;
    }

    /// <summary>How the background looks once the bar has collapsed by <paramref name="collapse"/> points. The bar's top
    /// has gone up by that much, so each mode adds back what Flutter's <c>_getCollapsePadding</c> does not take: <c>Pin</c>
    /// goes up with the bar and moves by nothing, <c>None</c> stays where the viewport starts and moves down by all of it,
    /// <c>Parallax</c> trails at a quarter of it and moves down by the other three. It fades to nothing in every mode.</summary>
    private static StyleDiff BackgroundLook(CollapseMode mode, float collapse) =>
        mode switch
        {
            CollapseMode.Pin => new StyleDiff { Opacity = 0 },
            CollapseMode.None => new StyleDiff { Opacity = 0, Transform = Transform2D.Translate(0, collapse) },
            _ => new StyleDiff { Opacity = 0, Transform = Transform2D.Translate(0, collapse * 0.75f) },
        };
}
