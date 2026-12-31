using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's EmptyState (spec B17): a centered Column — icon Xl 32 in a 64dp Radius.Full
/// SurfaceSubtle well → 16 → title 20/600 → 6 → body (15, TextSecondary, ≤ 2 lines) → 20 → one
/// Medium Button (+ optional Ghost secondary). Vertical padding S12; it centers in the space the
/// missing content would occupy. Three flavors share the anatomy: first-use, no-results, error.
/// </summary>
public sealed class EmptyState : StatelessComponent
{
    public EmptyState(VisualNode icon, VisualNode title, VisualNode? content = null, BadgeTheme? style = null,
        Button? action = null, Button? secondaryAction = null)
    {
        Action = action;
        SecondaryAction = secondaryAction;
        Icon = icon;
        Title = title;
        Content = content;
        Style = style;
    }

    /// <summary>The picture in the well, as a NODE of the developer's own (#1613) — <c>Icon(Icons.Search)</c>,
    /// <c>Icon(MaterialSymbolsIcons.FolderOffRounded)</c> so a pack's 16,284 glyphs are reachable, or an
    /// <see cref="Image"/>. It is centred in the well, and an <see cref="Icon"/> that names no size or colour is
    /// drawn at the well's (a muted <see cref="IconSize.Lg"/>); one that names its own keeps them.</summary>
    public VisualNode Icon { get; init; }

    /// <summary>The line under the well: its words, or a node of the developer's own (#1613). A <c>string</c>
    /// converts to a node, and a <see cref="Text"/> that names nothing is drawn at 20/26 semibold on up to two
    /// lines, in the primary text colour.</summary>
    public VisualNode Title { get; init; }

    /// <summary>The line under the title, the content Flutter names <c>content</c>: its words, or a node of the developer's
    /// own (#1613), drawn in <see cref="TypeRole.BodyM"/> on up to two lines, in the secondary colour.</summary>
    public VisualNode? Content { get; init; }
    public Button? Action { get; }
    public Button? SecondaryAction { get; }

    /// <summary>
    /// This empty state's own style, member by member ahead of the theme's <see cref="IAppTheme.Badge"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public BadgeTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The empty state's own style over the theme's Badge slot, then the component's own (§3.10).
        var slot = BadgeTheme.Merge(theme.Badge, Style);
        var wellSize = slot?.WellSize ?? 64;

        // The well states the icon's size and colour for whatever the developer handed (#1613): an Icon that names
        // none is drawn as the component always drew it, and one that names its own keeps them.
        var wellContent = new Box(new BoxStyle
        {
            Foreground = slot?.WellIconColor ?? theme.TextMuted,
            Content = new ContentStyle { IconSize = slot?.WellIconSize ?? IconSize.Lg },
        }, Icon).Centered();
        var well = new Box(new BoxStyle
        {
            Width = wellSize,
            Height = wellSize,
            Background = slot?.WellFill ?? theme.SurfaceSubtle,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
        }, wellContent);

        var column = new Column(gap: 0)
        {
            Width = SizeValue.Fill,
            Cross = CrossAlign.Center,
            Padding = EdgeInsets.Symmetric(slot?.EmptyPaddingX ?? Space.S4, slot?.EmptyPaddingY ?? Space.S12),
        };
        column.Add(well);
        column.Add(Spacer.Fixed(slot?.WellGap ?? Space.S4));
        column.Add(new Box(new BoxStyle
        {
            Foreground = slot?.EmptyTitleColor ?? theme.TextPrimary,
            Content = new ContentStyle
            {
                Role = TypeRole.Title,
                Type = new TypeStyle(slot?.EmptyTitleSize ?? 20, slot?.EmptyTitleLineHeight ?? 26,
                    slot?.EmptyTitleWeight ?? FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f)),
                MaxLines = 2,
            },
        }, Title));
        if (Content is { } content)
        {
            column.Add(Spacer.Fixed(slot?.BodyGap ?? 6));
            column.Add(new Box(new BoxStyle
            {
                Foreground = slot?.EmptyBodyColor ?? theme.TextSecondary,
                Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 2 },
            }, content));
        }
        if (Action is not null || SecondaryAction is not null)
        {
            column.Add(Spacer.Fixed(slot?.ActionsGap ?? Space.S5));
            var actions = new Row(gap: slot?.ActionSpacing ?? Space.S2) { Main = MainAlign.Center };
            if (Action is { } action) actions.Add(action);
            if (SecondaryAction is { } secondary) actions.Add(secondary);
            column.Add(actions);
        }
        return column;
    }
}

/// <summary>Skeleton shapes (spec B16).</summary>
public enum SkeletonShape : byte
{
    /// <summary>A line of text (<see cref="ProgressTheme.SkeletonLine"/>).</summary>
    Line = 0,
    /// <summary>Avatar-sized circle (<see cref="ProgressTheme.SkeletonCircle"/>).</summary>
    Circle = 1,
    /// <summary>A block (<see cref="ProgressTheme.Skeleton"/>).</summary>
    Block = 2,
}

/// <summary>
/// The design system's Skeleton (spec B16): placeholders that mirror the real layout's dimensions —
/// content must replace them with ZERO shift — under the translating shimmer: a split 2-stop gradient
/// layer (transparent→glint | glint→transparent) sweeping -100%→100% on the slot's
/// <see cref="ProgressTheme.Shimmer"/>, clipped by the placeholder's own rrect. Each shape's look and the
/// glint are the progress slot's. Reduce Motion hides the decorative layer entirely (HideAtRest), which
/// leaves the placeholder whole.
/// </summary>
public sealed class Skeleton : StatelessComponent
{
    public Skeleton(SkeletonShape shape, float width, float height = 0, ProgressTheme? style = null)
    {
        Shape = shape;
        Width = width;
        Height = height;
        Style = style;
    }

    public SkeletonShape Shape { get; init; }
    public float Width { get; init; }
    public float Height { get; init; }

    /// <summary>
    /// This placeholder's own style, member by member ahead of the theme's <see cref="IAppTheme.Progress"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ProgressTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // Its own style over the progress slot over the SDK's (docs/ELEMENT-TREE-PLAN.md §3.10).
        var slot = ProgressTheme.Merge(ProgressTheme.Merge(ProgressTheme.Default, theme.Progress), Style)!;
        var look = Shape switch
        {
            SkeletonShape.Line => slot.SkeletonLine,
            SkeletonShape.Circle => slot.SkeletonCircle,
            _ => slot.Skeleton,
        } ?? new PartStyle();
        // A line is as high as its look says, a circle as high as it is wide, a block as its caller says, or square.
        var placeholder = look.ApplyTo(new BoxStyle
        {
            Width = Width,
            Height = Shape switch
            {
                SkeletonShape.Line => SizeValue.Hug,
                SkeletonShape.Circle => Width,
                _ => Height > 0 ? Height : Width,
            },
            Clip = true,
        }, theme);
        var height = placeholder.Height;
        var highlight = slot.SkeletonGlint?.Resolve(theme) ?? new ColorToken(Color.Transparent);

        // The glint: two mirrored gradients, one per half, make the symmetric highlight band. The layer is
        // full-size, so LoopMotion's own-width fractions equal placeholder fractions.
        var glint = new Row(gap: 0) { Width = SizeValue.Fill, Height = height };
        glint.Add(new Flexible(new Box(new BoxStyle
        {
            Height = height,
            Background = Brush.Linear(GradientDirection.ToRight, new ColorToken(Color.Transparent), highlight),
        }), 1));
        glint.Add(new Flexible(new Box(new BoxStyle
        {
            Height = height,
            Background = Brush.Linear(GradientDirection.ToRight, highlight, new ColorToken(Color.Transparent)),
        }), 1));

        var shimmer = slot.Shimmer!.Value;
        return new Box(placeholder, new LoopMotion(glint, LoopEffect.SlideX, -1f, 1f, shimmer.DurationMs,
            shimmer.Curve == Curve.Linear ? null : shimmer.Curve, hideAtRest: true));
    }
}
