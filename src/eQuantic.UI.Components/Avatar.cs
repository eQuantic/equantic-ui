using System;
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
/// from the name, else from the words of a string child (the spec's 2-stop gradient hash upgrades this when gradient tokens land); the
/// image tier joins with the Image primitive, the status dot with Stack.
/// </summary>
public sealed class Avatar : StatelessComponent
{
    private static readonly Variant[] TintPalette =
    [
        Variant.Primary, Variant.Success, Variant.Info, Variant.Warning, Variant.Destructive,
    ];

    public Avatar(VisualNode? child = null, SizeVariant size = SizeVariant.Medium, string? name = null,
        BadgeTheme? style = null, ImageSource? imageSource = null, PresenceStatus status = PresenceStatus.None)
    {
        ImageSource = imageSource;
        Status = status;
        Child = child;
        Size = size;
        Name = name;
        Style = style;
    }

    /// <summary>
    /// What the circle shows: the initials as words, or a node of the developer's own (#1613), Flutter's
    /// <c>CircleAvatar.child</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is
    /// drawn in the avatar's label style, in the tint's colour, on ONE line inside the circle: it is drawn whole, never
    /// clipped to two characters, and a longer text is cut by the line's ellipsis. No child, or a string with no
    /// initials in it, draws the person glyph
    /// on the neutral fill. A photo goes in <see cref="ImageSource"/>.
    /// </summary>
    public VisualNode? Child { get; init; }

    /// <summary>Photo tier (top of the B6 fallback chain) — center-crop cover, circle-clipped.</summary>
    public ImageSource? ImageSource { get; }

    public SizeVariant Size { get; init; }

    /// <summary>Tint source (deterministic hash) and the photo's accessible name — the tint falls back to the words
    /// of a string <see cref="Child"/> when omitted, then to the palette's first tint.</summary>
    public string? Name { get; init; }

    /// <summary>Presence dot (spec B6): size/3.3, Success/TextMuted fill, 2dp Surface ring,
    /// bottom-end anchor — realized through Stack + Positioned.</summary>
    public PresenceStatus Status { get; }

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
        var labelSize = slot?.AvatarLabelSize?.Of(Size) ?? Sizing.AvatarInitials(Size);

        if (ImageSource is { } source)
        {
            var photo = new Image(source, side, side, ImageFit.Cover, Name ?? "",
                cornerRadius: new CornerRadii(theme.Shape(ShapeScale.Full)));
            return Status == PresenceStatus.None ? photo : WithStatusDot(photo, side, theme);
        }

        // The seed is the name, else the words of a plain string child: the one node a string converts to, read
        // here for a COLOUR, never for a name a reader hears. Any other node has no words to read at this build and
        // takes the palette's first tint (#1613).
        var seed = Name ?? (Child is Text text ? text.PlainContent : "");
        var tint = theme.Colors(TintPalette[seed.Length % TintPalette.Length]);

        // Spec B6 fallback chain (v1, no Image yet): the child → person glyph on SurfaceSubtle. A string with no
        // initials in it (a person whose initials are missing) converts to an empty Text, and falls back as it
        // always did, rather than drawing an empty circle in a tint.
        var drawn = Child is Text { PlainContent.Length: 0 } ? null : Child;
        var hasInitials = drawn is not null;
        var glyphSize = slot?.AvatarGlyphSize?.Of(Size) ?? Size switch
        {
            SizeVariant.XSmall => IconSize.Sm,
            SizeVariant.Small => IconSize.Sm,
            SizeVariant.Medium => IconSize.Dense,
            SizeVariant.Large => IconSize.Md,
            SizeVariant.XLarge => IconSize.Lg,
            _ => throw new ArgumentOutOfRangeException(nameof(Size), Size, "A size an avatar has no glyph for."),
        };
        // The child's look is stated on the box around it, for whatever the developer handed: a string or a bare
        // Text is drawn as the initials always were, in one line. The box is never wider than the circle, so the line's
        // ellipsis cuts a longer text there on the web too, where the box would otherwise keep the text's width (#2596).
        VisualNode face = drawn is { } child
            ? new Box(new BoxStyle
            {
                MaxWidth = side,
                Foreground = tint.OnSubtle,
                Content = new ContentStyle
                {
                    Role = TypeRole.Caption,
                    Type = new TypeStyle(labelSize, labelSize, slot?.AvatarLabelWeight ?? FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f)),
                    MaxLines = 1,
                },
            }, child)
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
        BadgeTheme.Merge(theme.Badge, Style)?.AvatarSize?.Of(Size) ?? Sizing.Avatar(Size);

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
            Border = new Border(slot?.RingWidth ?? 2f, slot?.RingColor ?? theme.Surface),
        });

        // The face's size, which the dot is anchored in: a line that stretches the avatar widens a stack with none.
        var stack = new Stack { Width = side, Height = side };
        stack.Add(face);
        stack.Add(new Positioned(dot, bottom: 0, end: 0));
        return stack;
    }
}
