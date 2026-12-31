using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>Card surfaces (spec B1).</summary>
public enum CardKind : byte
{
    /// <summary>E1 shadow; dark mode ALSO gets a 1dp Border (§05).</summary>
    Elevated = 0,
    /// <summary>E0 + Border — quiet container for dense grids.</summary>
    Outlined = 1,
    /// <summary>SurfaceSubtle fill, E0 — inset grouping inside other surfaces.</summary>
    Filled = 2,
}

/// <summary>
/// The design system's Card (spec B1): Radius.Lg surface, S4 padding (S5 for hero cards),
/// header/body composition owned by the caller (compose a <see cref="Column"/> with gap S3).
/// Don't nest Elevated in Elevated — inner containers go Outlined/Filled (spec B1).
/// </summary>
public sealed class Card : StatelessComponent
{
    public Card(VisualNode child, CardKind kind = CardKind.Elevated, CardTheme? style = null, EdgeInsets? padding = null,
        SizeValue width = default)
    {
        Child = child;
        Kind = kind;
        Style = style;
        Padding = padding ?? EdgeInsets.All(Space.S4);
        Width = width;
    }

    public VisualNode Child { get; init; }
    public CardKind Kind { get; }

    /// <summary>S4 by default; S5 for hero cards (spec B1).</summary>
    public EdgeInsets Padding { get; }

    /// <summary>Hug by default; Fill for full-width list cards.</summary>
    public SizeValue Width { get; }

    /// <summary>
    /// This card's own style, member by member ahead of the theme's <see cref="IAppTheme.Card"/> slot: a member
    /// left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public CardTheme? Style { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The card's own style over the Card slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either names, or
        // today's.
        var slot = CardTheme.Merge(theme.Card, Style);
        var background = Kind == CardKind.Filled ? slot?.FilledColor ?? theme.SurfaceSubtle : theme.Surface;
        var borderWidth = Kind is CardKind.Outlined or CardKind.Elevated ? slot?.BorderWidth ?? 1f : 0f;
        // §05: Elevated = E1 shadow, and DARK mode also wants the 1dp border — a mode-free token
        // with a transparent light side realizes exactly that on every target.
        var borderColor = Kind == CardKind.Elevated
            ? slot?.ElevatedBorderColor ?? new ColorToken(Color.Transparent, theme.Border.Dark)
            : theme.Border;

        return new Box(new BoxStyle
        {
            Width = Width,
            Padding = Padding,
            Background = background,
            CornerRadius = new CornerRadii(theme.Shape(slot?.Shape ?? ShapeScale.Large)),
            Border = new Border(borderWidth, borderColor),
            Elevation = Kind == CardKind.Elevated ? slot?.Elevation ?? 1 : 0,
        }, Child);
    }
}
