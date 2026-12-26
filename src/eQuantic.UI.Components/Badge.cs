using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Badge (spec B7): a non-interactive count/dot annotation. Dot 8dp; count pill
/// 16dp min height, Radius.Full, 10/700 label, 4dp X padding, "99+" past <see cref="Max"/>.
/// Destructive pair = attention (default), neutral SurfaceSubtle = passive counts, status pairs
/// allowed. v1 renders INLINE — the −4/−4 overlay attach composes via Stack + Positioned when the
/// Stack primitive lands; the 2dp Surface ring applies only to that overlay case.
/// </summary>
public sealed class Badge : StatelessComponent
{
    public Badge(int count = 0, int max = 99, Variant variant = Variant.Destructive, BadgeTheme? style = null,
        bool neutral = false, bool dot = false, bool ring = false)
    {
        Neutral = neutral;
        Dot = dot;
        Ring = ring;
        Count = count;
        Max = max;
        Variant = variant;
        Style = style;
    }

    public int Count { get; init; }
    public int Max { get; init; }
    public Variant Variant { get; init; }

    /// <summary>Neutral passive-count styling (SurfaceSubtle pair) instead of a variant pair.</summary>
    public bool Neutral { get; }

    /// <summary>The 8dp presence dot — no count.</summary>
    public bool Dot { get; }

    /// <summary>The 2dp Surface ring the spec requires when the badge overlays content
    /// (attach via Stack + Positioned(top: −4, end: −4)).</summary>
    public bool Ring { get; }

    public static Badge AsDot(Variant variant = Variant.Destructive, string? key = null) =>
        new(0, 99, variant, dot: true) { Key = key };

    /// <summary>
    /// The badge OVERLAY of spec B7: the count pins to the content's top-end corner, ringed so it
    /// reads against whatever it sits on. Lives here rather than in either navigation component
    /// because both draw it, and a rule drawn twice is a rule that drifts.
    /// </summary>
    internal static VisualNode Over(VisualNode content, int count)
    {
        var stack = new Stack();
        stack.Add(content);
        stack.Add(new Positioned(new Badge(count, ring: true), top: -4, end: -8));
        return stack;
    }

    /// <summary>
    /// This badge's own style, member by member ahead of the theme's <see cref="IAppTheme.Badge"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public BadgeTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The badge's own style over the theme's Badge slot, then the component's own (§3.10). A ring grows
        // the badge on every side, so a ringed size is the plain one plus the ring twice.
        var slot = BadgeTheme.Merge(theme.Badge, Style);
        var fill = Neutral ? slot?.NeutralFill ?? theme.SurfaceSubtle : theme.Colors(Variant).Base;
        var textColor = Neutral ? slot?.NeutralColor ?? theme.TextSecondary : theme.Colors(Variant).OnBase;
        var ring = Ring ? slot?.RingWidth ?? 2f : 0f;
        var ringColor = slot?.RingColor ?? theme.Surface;

        if (Dot)
        {
            var dot = (slot?.DotSize ?? 8) + ring * 2;
            return new Box(new BoxStyle
            {
                Width = dot,
                Height = dot,
                Background = fill,
                CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
                BorderWidth = ring,
                BorderColor = ringColor,
            });
        }

        var label = Count > Max ? $"{Max}+" : $"{Count}";
        var text = new Text(label, TypeRole.Caption, textColor, maxLines: 1)
        {
            StyleOverride = new TypeStyle(slot?.CountLabelSize ?? 10, slot?.CountLabelLineHeight ?? 12,
                slot?.CountLabelWeight ?? FontWeight.Bold, 0, TypeScaling.Linear(1, 1.3f)),
        };

        var content = text.Centered();
        var height = (slot?.CountHeight ?? 16) + ring * 2;

        return new Box(new BoxStyle
        {
            Height = height,
            MinWidth = height,
            Padding = EdgeInsets.Symmetric(slot?.CountPaddingX ?? Space.S1, 0),
            Background = fill,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
            BorderWidth = ring,
            BorderColor = ringColor,
        }, content);
    }
}
