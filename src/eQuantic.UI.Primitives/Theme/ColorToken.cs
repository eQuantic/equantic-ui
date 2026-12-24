
namespace eQuantic.UI.Primitives;

/// <summary>Active theme mode. Every <see cref="ColorToken"/> carries both; resolution is a field pick,
/// with the <see cref="ContrastLevel"/> beside it.</summary>
public enum ThemeMode : byte
{
    Light = 0,
    Dark = 1,
}

/// <summary>
/// A paired light/dark color (design spec §01) — components never hold raw colors, only tokens,
/// resolved once per build pass by the active <see cref="ThemeMode"/> and <see cref="ContrastLevel"/>.
/// <para>
/// A token holds a leg per mode at each contrast level. It states a pair at the levels its design
/// language defines, <see cref="WithMore"/> and <see cref="WithMedium"/>, in either order, and a level it
/// states no pair for answers the nearest one it does: <see cref="ContrastLevel.Medium"/> its More pair,
/// <see cref="ContrastLevel.More"/> its Medium pair, and the Standard pair where it states neither. So a
/// theme that never heard of contrast levels paints the same at all three, and Photon's own palette steps
/// up where the handoff's "More" values say (<c>docs/design/tokens.json</c>, <c>moreLight</c> and
/// <c>moreDark</c>).
/// </para>
/// <para>
/// A token is what it paints: two tokens are equal when they answer the same colour in both modes at every
/// level, whichever pairs each states.
/// </para>
/// </summary>
public readonly record struct ColorToken(Color Light, Color Dark)
{
    // The pairs the token STATES, each both of its legs or neither: a leg equal to its Standard one is
    // kept, since dropping it would make the pair stated after it answer the level it was stated for
    // (a token that steps up at More alone states a Medium pair equal to Standard). What a level answers
    // is read through the accessors, never from these.
    private readonly Color? _moreLight;
    private readonly Color? _moreDark;
    private readonly Color? _mediumLight;
    private readonly Color? _mediumDark;

    /// <summary>Same color in both modes.</summary>
    public ColorToken(Color both) : this(both, both) { }

    /// <summary>The token <paramref name="from"/> states, with the pairs it is handed in place of its own.</summary>
    private ColorToken(ColorToken from, Color? moreLight, Color? moreDark, Color? mediumLight, Color? mediumDark)
        : this(from.Light, from.Dark)
    {
        _moreLight = moreLight;
        _moreDark = moreDark;
        _mediumLight = mediumLight;
        _mediumDark = mediumDark;
    }

    /// <summary>The token that answers these six legs, stating the fewest pairs that do: the one place a
    /// token derived from another's legs is built, so a derivation names every level or none.</summary>
    internal ColorToken(Color light, Color dark, Color moreLight, Color moreDark, Color mediumLight, Color mediumDark)
        : this(light, dark)
    {
        var differsAtMedium = mediumLight != moreLight || mediumDark != moreDark;
        if (differsAtMedium)
        {
            _mediumLight = mediumLight;
            _mediumDark = mediumDark;
        }
        if (differsAtMedium || moreLight != light || moreDark != dark)
        {
            _moreLight = moreLight;
            _moreDark = moreDark;
        }
    }

    /// <summary>The light leg at <see cref="ContrastLevel.More"/>: the token's More pair, else its Medium
    /// pair, else <see cref="Light"/>.</summary>
    public Color MoreLight => _moreLight ?? _mediumLight ?? Light;

    /// <summary>The dark leg at <see cref="ContrastLevel.More"/>: the token's More pair, else its Medium
    /// pair, else <see cref="Dark"/>.</summary>
    public Color MoreDark => _moreDark ?? _mediumDark ?? Dark;

    /// <summary>This token with its pair at <see cref="ContrastLevel.More"/>: what a theme states for the
    /// person who turned their system's contrast all the way up. The pair is kept as stated, a leg equal to
    /// its Standard one included, and the Medium pair, if any, stays as it was.</summary>
    public ColorToken WithMore(Color light, Color dark) => new(this, light, dark, _mediumLight, _mediumDark);

    /// <summary>Whether either More leg differs from its Standard one: the tokens the web switches
    /// under <c>prefers-contrast: more</c>.</summary>
    public bool DiffersAtMore => MoreLight != Light || MoreDark != Dark;

    /// <summary>The light leg at <see cref="ContrastLevel.Medium"/>: the token's Medium pair, else its More
    /// pair, else <see cref="Light"/>.</summary>
    public Color MediumLight => _mediumLight ?? _moreLight ?? Light;

    /// <summary>The dark leg at <see cref="ContrastLevel.Medium"/>: the token's Medium pair, else its More
    /// pair, else <see cref="Dark"/>.</summary>
    public Color MediumDark => _mediumDark ?? _moreDark ?? Dark;

    /// <summary>This token with its pair at <see cref="ContrastLevel.Medium"/>: the middle level Material's
    /// contrast setting selects on Android. The pair is kept as stated, and the More pair, if any, stays as
    /// it was, so the two calls give the same token in either order.</summary>
    public ColorToken WithMedium(Color light, Color dark) => new(this, _moreLight, _moreDark, light, dark);

    /// <summary>Whether either Medium leg differs from its More one: the tokens whose middle level has a
    /// pair of its own, for a target that tells the two apart.</summary>
    public bool DiffersAtMedium => MediumLight != MoreLight || MediumDark != MoreDark;

    public Color Resolve(ThemeMode mode, ContrastLevel contrast) => (mode, contrast) switch
    {
        (ThemeMode.Dark, ContrastLevel.More) => MoreDark,
        (ThemeMode.Dark, ContrastLevel.Medium) => MediumDark,
        (ThemeMode.Dark, _) => Dark,
        (_, ContrastLevel.More) => MoreLight,
        (_, ContrastLevel.Medium) => MediumLight,
        _ => Light,
    };

    /// <summary>The same colour in both modes at every level: the six legs the token answers.</summary>
    public bool Equals(ColorToken other) =>
        Light == other.Light && Dark == other.Dark
        && MoreLight == other.MoreLight && MoreDark == other.MoreDark
        && MediumLight == other.MediumLight && MediumDark == other.MediumDark;

    public override int GetHashCode() => HashCode.Combine(Light, Dark, MoreLight, MoreDark, MediumLight, MediumDark);

    /// <summary>Every leg with alpha scaled by <paramref name="opacity"/> — e.g. the disabled 38% group
    /// applied at the token level by components that author mode-free trees.</summary>
    public ColorToken WithOpacity(float opacity) =>
        new(Light.WithOpacity(opacity), Dark.WithOpacity(opacity),
            MoreLight.WithOpacity(opacity), MoreDark.WithOpacity(opacity),
            MediumLight.WithOpacity(opacity), MediumDark.WithOpacity(opacity));

    /// <summary>This token laid over <paramref name="under"/>, leg by leg: <see cref="Color.Over"/> of each of the six
    /// legs, the More and Medium legs from the under token's. What a translucent state layer paints over its
    /// container, computed once where it is resolved, so both realizers paint the identical colour (#2568).</summary>
    public ColorToken Over(ColorToken under) =>
        new(Light.Over(under.Light), Dark.Over(under.Dark),
            MoreLight.Over(under.MoreLight), MoreDark.Over(under.MoreDark),
            MediumLight.Over(under.MediumLight), MediumDark.Over(under.MediumDark));

    /// <summary>Per-leg channel midpoint with <paramref name="other"/> — the §10 hover derivation
    /// ("hover fill = midpoint of Base → Pressed"), the same color the interim
    /// <c>color-mix(in srgb, A 50%, B)</c> produced, now computed once at the token level so both
    /// realizers paint the identical value. At each contrast level, from that level's legs.</summary>
    public ColorToken MidpointWith(ColorToken other) =>
        new(Light.MidpointWith(other.Light), Dark.MidpointWith(other.Dark),
            MoreLight.MidpointWith(other.MoreLight), MoreDark.MidpointWith(other.MoreDark),
            MediumLight.MidpointWith(other.MediumLight), MediumDark.MidpointWith(other.MediumDark));
}

/// <summary>
/// The five sub-tokens every interactive variant resolves (spec §01): Base fill, OnBase content,
/// Pressed fill (a REAL token, not an overlay — the engine swaps the fill on the same rrect),
/// Subtle tinted-container fill, and OnSubtle content.
/// </summary>
public readonly record struct VariantColors(
    ColorToken Base,
    ColorToken OnBase,
    ColorToken Pressed,
    ColorToken Subtle,
    ColorToken OnSubtle)
{
    /// <summary>The DERIVED pointer-only hover fill for a filled control (spec §10): the midpoint
    /// of <see cref="Base"/> → <see cref="Pressed"/>, text staying <see cref="OnBase"/>. Derived,
    /// never a sixth slot — the five-tuple is the contract, and quiet variants (Outline/Ghost)
    /// hover on SurfaceSubtle instead, per the same section.</summary>
    public ColorToken Hover => Base.MidpointWith(Pressed);
}
