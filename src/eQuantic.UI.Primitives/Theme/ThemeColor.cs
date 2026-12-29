namespace eQuantic.UI.Primitives;

/// <summary>
/// A colour a part of a component states, resolved where the component builds (#2568): a <see cref="ColorToken"/> of its
/// own, a role of the theme named by a <see cref="ColorRole"/>, or no colour. Either of the first two may be taken at an
/// opacity (<see cref="WithOpacity"/>), laid over another (<see cref="Over"/>) and taken half way to another
/// (<see cref="MidpointWith"/>).
/// <code>
/// Background = ColorRole.Base                                            // the fill of the variant the part is drawn in
/// Border = new ThemeBorder(1, ColorRole.BorderStrong)                    // a role of the theme
/// Foreground = ThemeColor.Of(ColorRole.Base, Variant.Primary)            // a role of a variant it names
/// Background = ColorRole.TextPrimary.WithOpacity(0.1f)                   // Material's disabled container
/// Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base)  // Material's hovered state layer
/// Background = ColorRole.Subtle.MidpointWith(ColorRole.Base)             // Photon's hover on a tinted surface
/// Background = brand                                                     // a ColorToken converts: a literal
/// Background = ThemeColor.None                                           // no fill, over a look that states one
/// </code>
/// <para>
/// <see cref="Resolve"/> reads the theme in hand, so a recipe is the same value under every theme and a theme that
/// recolours a role recolours it. It is called where the component builds, by <see cref="PartStyle.ApplyTo"/>, and what it
/// answers is a token: no node ever holds a <c>ThemeColor</c>, so no realizer learns of it.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> Its <c>Color</c> is a number, frozen when a theme is built; Jetpack Compose's
/// Material 3 tokens are keys resolved against the scheme in effect where the component is composed, with an opacity
/// applied to the resolved role, which is the shape this value has, public and in one place. .NET MAUI's word for it is a
/// <c>DynamicResource</c>.
/// </para>
/// </summary>
public readonly record struct ThemeColor
{
    // A reference, so a.Over(b) nests without the struct holding itself, and a reader that walks a record by reflection
    // meets one leaf. Null is no colour: default(ThemeColor) is None.
    private readonly ThemeColorNode? _node;

    internal ThemeColor(ThemeColorNode? node) => _node = node;

    /// <summary>
    /// The colour whose members are these: what <see cref="Token"/>, <see cref="Role"/>, <see cref="RoleVariant"/>,
    /// <see cref="Layer"/>, <see cref="Opacity"/>, <see cref="Under"/> and <see cref="Midpoint"/> read back, so a colour crosses a typed boundary (a
    /// part look in a theme's own record, in a page's state, in a Server Action's result or argument) and comes back equal.
    /// Exactly one of the token, the role and the layer is stated, or none for no colour. A colour is written with the
    /// operations that make one (<see cref="WithOpacity"/>, <see cref="Over"/>, the conversions), never with this, which is
    /// the mold a serializer reads (the constructor System.Text.Json builds an immutable value through).
    /// </summary>
    /// <exception cref="ArgumentException">More than one of the token, the role and the layer is stated, or none is and an
    /// opacity or a colour beneath is.</exception>
    [System.Text.Json.Serialization.JsonConstructor]
    public ThemeColor(ColorToken? token, ColorRole? role, Variant? roleVariant, ThemeColor? layer, float opacity = 1f,
        ThemeColor? under = null, ThemeColor? midpoint = null)
    {
        var layered = layer is { IsNone: false };
        var stated = (token is null ? 0 : 1) + (role is null ? 0 : 1) + (layered ? 1 : 0);
        if (stated > 1) throw new ArgumentException("A colour is a token, a role or a layer, not several of them.", nameof(token));
        if (stated == 0 && (opacity != 1f || under is { IsNone: false } || midpoint is { IsNone: false } || roleVariant is not null))
            throw new ArgumentException("A colour with no token, role or layer has no opacity, variant or colour beneath it.", nameof(token));
        _node = stated == 0 ? null : new ThemeColorNode(token, role, roleVariant, layered ? layer!.Value._node : null, opacity, under is { IsNone: false } ? under.Value._node : null, midpoint is { IsNone: false } ? midpoint.Value._node : null);
    }

    /// <summary>No colour. Stated in a look, it erases what a look under it states (a fill, an outline); left null, a look
    /// states nothing and keeps what is under it.</summary>
    public static ThemeColor None => default;

    /// <summary>The role of the variant <paramref name="variant"/>, whichever variant the part is drawn in.</summary>
    public static ThemeColor Of(ColorRole role, Variant variant) => new(ThemeColorNode.OfRole(role, variant));

    /// <summary>A literal: a colour the theme does not answer. How a brand's own colour is stated.</summary>
    public static implicit operator ThemeColor(ColorToken token) => new(ThemeColorNode.OfToken(token));

    /// <summary>A role of the theme (or of the variant the part is drawn in) by its name.</summary>
    public static implicit operator ThemeColor(ColorRole role) => new(ThemeColorNode.OfRole(role, null));

    /// <summary>Whether this is no colour.</summary>
    public bool IsNone => _node is null;

    /// <summary>This colour with every leg's alpha scaled by <paramref name="opacity"/>, as <see cref="ColorToken.WithOpacity"/>
    /// does. None stays none.</summary>
    public ThemeColor WithOpacity(float opacity) => _node is null || opacity == 1f ? this : new(_node.WithOpacity(opacity));

    /// <summary>
    /// This colour laid over <paramref name="under"/>: source-over compositing of straight alpha in sRGB, leg by leg
    /// (<see cref="ColorToken.Over"/>), the More legs from the under colour's More legs. Over no colour it is itself, and
    /// no colour over a colour is that colour.
    /// </summary>
    public ThemeColor Over(ThemeColor under) =>
        under._node is null ? this : _node is null ? under : new(_node.Over(under._node));

    /// <summary>
    /// The colour half way between this one and <paramref name="other"/>, leg by leg at each contrast level as
    /// <see cref="ColorToken.MidpointWith"/> computes it (spec §10). A midpoint with no colour is the other colour.
    /// </summary>
    public ThemeColor MidpointWith(ThemeColor other) =>
        other._node is null ? this : _node is null ? other : new(_node.MidpointWith(other._node));

    /// <summary>
    /// The token this colour is under <paramref name="theme"/>: a role read from the theme in hand, from the
    /// <see cref="IAppTheme.Colors"/> of <paramref name="variant"/> for a role of a variant unless the colour names
    /// another, each leg's alpha scaled by the opacity and the result composited over what it is laid over. Null for
    /// none.
    /// </summary>
    public ColorToken? Resolve(IAppTheme theme, Variant variant = Variant.Primary) => _node?.Resolve(theme, variant);

    // What the browser's twin is written from: the value as it is stated, one member at a time. Exactly one of Token, Role
    // and Layer is set on a colour that is not none, and Midpoint, Opacity and Under are the operations on it, in that order.

    /// <summary>The literal this colour is, when it states one.</summary>
    public ColorToken? Token => _node?.Token;

    /// <summary>The role this colour names, when it names one.</summary>
    public ColorRole? Role => _node?.Role;

    /// <summary>The variant the role is read for, when the colour names one: otherwise the variant the part is drawn in.</summary>
    public Variant? RoleVariant => _node?.RoleVariant;

    /// <summary>The colour this one scales or lays over another, when it was made by an operation on a colour that already
    /// held one.</summary>
    public ThemeColor? Layer => _node?.Layer is { } layer ? new(layer) : null;

    /// <summary>The opacity the colour is taken at: 1 unless <see cref="WithOpacity"/> scaled it.</summary>
    public float Opacity => _node?.Opacity ?? 1f;

    /// <summary>The colour this one is laid over, when <see cref="Over"/> laid it.</summary>
    public ThemeColor? Under => _node?.Under is { } under ? new(under) : null;

    /// <summary>The colour this one is taken half way to, when <see cref="MidpointWith"/> did.</summary>
    public ThemeColor? Midpoint => _node?.Midpoint is { } midpoint ? new(midpoint) : null;
}
