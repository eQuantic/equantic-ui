using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>Presence tiers (spec B6): Online = Success fill, Offline = TextMuted.</summary>
public enum PresenceStatus : byte
{
    None = 0,
    Online = 1,
    Offline = 2,
}

/// <summary>
/// The design system's Avatar (spec B6): sizes 24/32/40/56 (S/M/L/XL), Radius.Full — never square
/// for people. v1 renders the INITIALS fallback tier: a Subtle variant pair tinted deterministically
/// from the name (the spec's 2-stop gradient hash upgrades this when gradient tokens land); the
/// image tier joins with the Image primitive, the status dot with Stack.
/// </summary>
public sealed class Avatar : StatelessComponent
{
    private static readonly Variant[] TintPalette =
    [
        Variant.Primary, Variant.Success, Variant.Info, Variant.Warning, Variant.Destructive,
    ];

    public Avatar(string initials, SizeVariant size = SizeVariant.Medium, string? name = null, BadgeTheme? style = null)
    {
        Initials = initials;
        Size = size;
        Name = name;
        Style = style;
    }

    /// <summary>Up to 2 characters (clipped per spec).</summary>
    public string Initials { get; init; }

    /// <summary>Photo tier (top of the B6 fallback chain) — center-crop cover, circle-clipped.</summary>
    public string? ImageSource { get; init; }

    public SizeVariant Size { get; init; }

    /// <summary>Tint source (deterministic hash) — falls back to the initials when omitted.</summary>
    public string? Name { get; init; }

    /// <summary>Presence dot (spec B6): size/3.3, Success/TextMuted fill, 2dp Surface ring,
    /// bottom-end anchor — realized through Stack + Positioned.</summary>
    public PresenceStatus Status { get; init; }

    /// <summary>
    /// This avatar's own style, member by member ahead of the theme's <see cref="IAppTheme.Badge"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public BadgeTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The avatar's own style over the theme's Badge slot, then the component's own (§3.10).
        var slot = BadgeTheme.Merge(theme.Badge, Style);
        var side = SideIn(theme);
        // Off the ladder, like the side above it: a number that moves with SizeVariant does not
        // live in a component, or the handoff cannot hold it and two components can disagree.
        var labelSize = ControlMetrics.AtSize(slot?.AvatarLabelSize, Size) ?? Sizing.AvatarInitials(Size);

        if (ImageSource is { } source)
        {
            var photo = new Image(source, side, side, ImageFit.Cover, Name ?? Initials)
            {
                CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
            };
            return Status == PresenceStatus.None ? photo : WithStatusDot(photo, side, theme);
        }

        var seed = Name ?? Initials;
        var tint = theme.Colors(TintPalette[seed.Length % TintPalette.Length]);
        var clipped = Initials.Length > 2 ? Initials.Substring(0, 2) : Initials;

        // Spec B6 fallback chain (v1, no Image yet): initials → person glyph on SurfaceSubtle.
        var hasInitials = clipped.Length > 0;
        var glyphSize = ControlMetrics.AtSize(slot?.AvatarGlyphSize, Size) ?? Size switch
        {
            SizeVariant.Small => IconSize.Sm,
            SizeVariant.Medium => IconSize.Dense,
            SizeVariant.Large => IconSize.Md,
            _ => IconSize.Lg,
        };
        VisualNode face = hasInitials
            ? new Text(clipped, TypeRole.Caption, tint.OnSubtle, maxLines: 1)
            {
                StyleOverride = new TypeStyle(labelSize, labelSize, slot?.AvatarLabelWeight ?? FontWeight.SemiBold, 0, 1.3f),
            }
            : new Icon(Icons.Person, glyphSize, slot?.AvatarGlyphColor ?? theme.TextMuted);
        var content = face.Centered();

        var circle = new Box(new BoxStyle
        {
            Width = side,
            Height = side,
            Background = hasInitials ? tint.Subtle : slot?.AvatarFill ?? theme.SurfaceSubtle,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
        }, content);

        return Status == PresenceStatus.None ? circle : WithStatusDot(circle, side, theme);
    }

    /// <summary>This avatar's side: the rung its own style names over the theme's Badge slot's, then
    /// <see cref="Sizing.Avatar"/>. A list row whose leading slot is an avatar reads it too, to start its
    /// divider where its text does, so an avatar sized by its own style moves the divider with it.</summary>
    internal float SideIn(IAppTheme theme) =>
        ControlMetrics.AtSize(BadgeTheme.Merge(theme.Badge, Style)?.AvatarSize, Size) ?? Sizing.Avatar(Size);

    private VisualNode WithStatusDot(VisualNode face, float side, IAppTheme theme)
    {
        var slot = BadgeTheme.Merge(theme.Badge, Style);
        var dotSide = MathF.Round(side / 3.3f);
        var dotFill = Status == PresenceStatus.Online
            ? theme.Colors(Variant.Success).Base
            : slot?.OfflineColor ?? theme.TextMuted;
        var dot = new Box(new BoxStyle
        {
            Width = dotSide,
            Height = dotSide,
            Background = dotFill,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
            BorderWidth = slot?.RingWidth ?? 2f,
            BorderColor = slot?.RingColor ?? theme.Surface,
        });

        var stack = new Stack();
        stack.Add(face);
        stack.Add(new Positioned(dot, bottom: 0, end: 0));
        return stack;
    }
}
