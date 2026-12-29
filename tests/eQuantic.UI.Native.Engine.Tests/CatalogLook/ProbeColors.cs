using System.Globalization;
using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE COLOURS A PROBE THEME ANSWERS, each a distinct value that names itself (#2567). A colour found in a built
/// tree is named by the role it was read from (<c>TextMuted</c>, <c>Colors(Primary).Base</c>), with its opacity when
/// one was laid over it (<c>FocusRing@0.28</c>), by its legs when it is a mix of two (<c>TextMuted.Dark|Border.Dark</c>),
/// or as a literal (<c>#E02080</c>) when it is none of the table's. Reading what a component wrote from the tree is
/// then reading a name, and an entry of a baseline says which role the component reached for.
/// <para>
/// The table is DERIVED from the SDK's own theme: a name for every <see cref="ColorToken"/> <see cref="IAppTheme"/>
/// answers as a property, and for every member of <see cref="VariantColors"/> of every <see cref="Variant"/> that is not
/// one of those roles already (an outline's text IS the theme's primary text) and is not transparent (an outline's fill
/// stays transparent: a component that tests for it would draw another tree), and for every token of code the theme
/// colours apart from its palette (<c>Code(Function)</c>). Each name's light leg is a colour of its
/// own and its dark leg is the same three bytes turned, so a token built from another's dark leg alone is told from the
/// token itself.
/// </para>
/// </summary>
internal sealed class ProbeColors
{
    private readonly Dictionary<string, ColorToken> _roles = new(StringComparer.Ordinal);
    private readonly Dictionary<Variant, VariantColors> _variants = [];
    private readonly Dictionary<CodeTokenKind, ColorToken> _code = [];
    private readonly Dictionary<(byte R, byte G, byte B), (string Name, string Kind)> _legs = [];
    private int _seed;

    private ProbeColors(IAppTheme basis)
    {
        var originals = new Dictionary<string, ColorToken>(StringComparer.Ordinal);
        foreach (var role in typeof(IAppTheme).GetProperties()
                     .Where(property => property.PropertyType == typeof(ColorToken) && property.GetMethod is { IsAbstract: true }))
        {
            originals[role.Name] = (ColorToken)role.GetValue(basis)!;
            _roles[role.Name] = Add(role.Name);
        }

        foreach (var variant in Enum.GetValues<Variant>())
        {
            var states = basis.Colors(variant);
            ColorToken Of(string member, ColorToken original)
            {
                if (original.Light.A == 0 && original.Dark.A == 0) return original;
                var role = originals.FirstOrDefault(pair => pair.Value == original).Key;
                return role is null ? Add($"Colors({variant}).{member}") : _roles[role];
            }
            var probe = new VariantColors(
                Of(nameof(VariantColors.Base), states.Base), Of(nameof(VariantColors.OnBase), states.OnBase),
                Of(nameof(VariantColors.Pressed), states.Pressed), Of(nameof(VariantColors.Subtle), states.Subtle),
                Of(nameof(VariantColors.OnSubtle), states.OnSubtle));
            _variants[variant] = probe;
            // A state a theme derives, named where it lands: the midpoint of two colours of the table.
            var hover = probe.Hover;
            if (hover.Light.A == 255 && !_legs.ContainsKey((hover.Light.R, hover.Light.G, hover.Light.B)))
            {
                _legs[(hover.Light.R, hover.Light.G, hover.Light.B)] = ($"Colors({variant}).Hover", "Light");
                _legs[(hover.Dark.R, hover.Dark.G, hover.Dark.B)] = ($"Colors({variant}).Hover", "Dark");
            }
        }

        foreach (var kind in Enum.GetValues<CodeTokenKind>())
            if (basis.Code(kind) != CodeInk.Of(basis, kind)) _code[kind] = Add($"Code({kind})");
    }

    /// <summary>The table, derived from the SDK's own theme and read once.</summary>
    public static ProbeColors Instance { get; } = new(PhotonTheme.Instance);

    /// <summary>The probe's colour for a role of the theme.</summary>
    public ColorToken Role(string name) => _roles[name];

    /// <summary>The probe's colours for a variant.</summary>
    public VariantColors Variant(Variant variant) => _variants[variant];

    /// <summary>The probe's colour for a token of code the SDK's own theme colours itself (#1123), or null for one it takes from
    /// its palette.</summary>
    public ColorToken? Code(CodeTokenKind kind) => _code.TryGetValue(kind, out var token) ? token : null;

    /// <summary>The name of a colour as a tree holds it.</summary>
    public string Name(ColorToken token)
    {
        var (light, lightOpacity) = Leg(token.Light);
        var (dark, darkOpacity) = Leg(token.Dark);
        var named = light.Name == dark.Name && light.Kind is "Light" or "" && dark.Kind is "Dark" or ""
            ? light.Name
            : $"{light.Name}{Dotted(light.Kind)}|{dark.Name}{Dotted(dark.Kind)}";
        static string Number(float opacity) => opacity.ToString("0.##", CultureInfo.InvariantCulture);
        if (lightOpacity == darkOpacity) return lightOpacity == 1 ? named : $"{named}@{Number(lightOpacity)}";
        return $"{named}@{Number(lightOpacity)}|{Number(darkOpacity)}";
    }

    private static string Dotted(string kind) => kind.Length == 0 ? "" : "." + kind;

    private ((string Name, string Kind), float Opacity) Leg(Color color)
    {
        if (color.A == 0) return (("Transparent", ""), 1);
        var opacity = MathF.Round(color.A / 255f, 2);
        return _legs.TryGetValue((color.R, color.G, color.B), out var named)
            ? (named, opacity)
            : (($"#{color.R:X2}{color.G:X2}{color.B:X2}", ""), opacity);
    }

    private ColorToken Add(string name)
    {
        // The light leg counts up the red and down the blue, and the dark leg is the same three bytes turned. A seed where
        // the two legs would be one colour is passed over, and no byte is 0 or 255, which the SDK's own palette uses.
        byte a, c;
        do
        {
            var seed = _seed++;
            a = (byte)(16 + seed % 224);
            c = (byte)(240 - seed % 224);
            if (a == c) continue;
            var b = (byte)(24 + seed / 224 * 40);
            var light = Color.FromRgb(a, b, c);
            var dark = Color.FromRgb(c, b, a);
            _legs[(light.R, light.G, light.B)] = (name, "Light");
            _legs[(dark.R, dark.G, dark.B)] = (name, "Dark");
            return new ColorToken(light, dark);
        } while (true);
    }
}
