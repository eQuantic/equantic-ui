namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="ThemeColor"/> is made of: a literal, a role or another colour, taken at an opacity and laid over a
/// colour. A record, so two colours that were stated the same are equal.
/// </summary>
internal sealed record ThemeColorNode(ColorToken? Token, ColorRole? Role, Variant? RoleVariant, ThemeColorNode? Layer,
    float Opacity, ThemeColorNode? Under, ThemeColorNode? Midpoint = null)
{
    public static ThemeColorNode OfToken(ColorToken token) => new(token, null, null, null, 1f, null);

    public static ThemeColorNode OfRole(ColorRole role, Variant? variant) => new(null, role, variant, null, 1f, null);

    /// <summary>A literal takes the opacity into its legs, so a token stated at an opacity and one made of it are the same
    /// value; anything else keeps the opacity beside what it scales.</summary>
    public ThemeColorNode WithOpacity(float opacity) => this switch
    {
        { Token: { } token, Under: null } => this with { Token = token.WithOpacity(opacity) },
        { Under: null } => this with { Opacity = Opacity * opacity },
        _ => new ThemeColorNode(null, null, null, this, opacity, null),
    };

    public ThemeColorNode Over(ThemeColorNode under) => this switch
    {
        { Token: { } token, Under: null } when under is { Token: { } beneath, Under: null } =>
            OfToken(token.Over(beneath)),
        { Under: null } => this with { Under = under },
        _ => new ThemeColorNode(null, null, null, this, 1f, under),
    };

    public ThemeColorNode MidpointWith(ThemeColorNode other) => (this, other) switch
    {
        ({ Token: { } token, Under: null }, { Token: { } halfway, Under: null }) => OfToken(token.MidpointWith(halfway)),
        _ => new ThemeColorNode(null, null, null, this, 1f, null, other),
    };

    public ColorToken Resolve(IAppTheme theme, Variant variant)
    {
        var colour = Token ?? (Role is { } role ? role.Resolve(theme, RoleVariant ?? variant) : Layer!.Resolve(theme, variant));
        if (Midpoint is { } halfway) colour = colour.MidpointWith(halfway.Resolve(theme, variant));
        if (Opacity != 1f) colour = colour.WithOpacity(Opacity);
        return Under is { } under ? colour.Over(under.Resolve(theme, variant)) : colour;
    }
}
