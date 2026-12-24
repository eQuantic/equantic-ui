using System.Runtime.CompilerServices;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The colours a theme answers, as the web declares them: the ONE list behind the variables of <c>:root</c>
/// (<see cref="ThemeStylesheet"/>), the variable a literal is read back to (<see cref="ThemeVarMap"/>) and the block a
/// section's scope declares (#2310, #2311). A colour a theme grows is added to <see cref="Slots"/> and reaches the three.
/// The TypeScript twin is <c>theme-colors.ts</c>, and a fixture both sides read pins <see cref="Block"/>.
/// </summary>
internal sealed class ThemeColors
{
    /// <summary>The variants, in the order their colours are declared in.</summary>
    private static readonly Variant[] Variants =
    [
        Variant.Primary, Variant.Secondary, Variant.Destructive,
        Variant.Success, Variant.Warning, Variant.Info, Variant.Tertiary,
    ];

    /// <summary>The colours a theme answers by a member of its own, in the order they are declared in.</summary>
    private static readonly Slot[] Members =
    [
        // Surfaces, text tiers, interaction chrome (§01).
        new("background", theme => theme.Background),
        new("surface", theme => theme.Surface),
        new("surface-subtle", theme => theme.SurfaceSubtle),
        new("surface-highlight", theme => theme.SurfaceHighlight),
        new("border", theme => theme.Border),
        new("border-strong", theme => theme.BorderStrong),
        new("text-primary", theme => theme.TextPrimary),
        new("text-secondary", theme => theme.TextSecondary),
        new("text-muted", theme => theme.TextMuted),
        new("text-inverse", theme => theme.TextInverse),
        new("focus", theme => theme.FocusRing),
        new("link", theme => theme.LinkColor),
        new("scrim", theme => theme.Scrim),

        // The document's chrome (#1038): what the page draws around the components, which no component writes as a
        // literal of its own, so no literal is read back to it.
        new("selection", theme => theme.Selection, Chrome: true),
        new("on-selection", theme => theme.OnSelection, Chrome: true),
        new("placeholder", theme => theme.Placeholder, Chrome: true),
        new("scrollbar-thumb", theme => theme.ScrollbarThumb, Chrome: true),
        new("scrollbar-track", theme => theme.ScrollbarTrack, Chrome: true),
    ];

    /// <summary>Every colour, in the order it is declared in.</summary>
    internal static readonly IReadOnlyList<Slot> Slots =
    [
        .. Members,
        // Interactive variants: the five sub-tokens each (§01), and the derived hover (§10) as a variable of its own, so
        // a filled control's hover steps up with its fill, the midpoint of Base and Pressed at each contrast level.
        .. Variants.SelectMany(variant =>
        {
            var name = variant.ToString().ToLowerInvariant();
            return new Slot[]
            {
                new($"{name}-base", theme => theme.Colors(variant).Base),
                new($"{name}-on", theme => theme.Colors(variant).OnBase),
                new($"{name}-pressed", theme => theme.Colors(variant).Pressed),
                new($"{name}-subtle", theme => theme.Colors(variant).Subtle),
                new($"{name}-on-subtle", theme => theme.Colors(variant).OnSubtle),
                new($"{name}-hover", theme => theme.Colors(variant).Hover),
            };
        }),
    ];

    private static readonly ConditionalWeakTable<IAppTheme, ThemeColors> Cache = new();

    private ThemeColors(IAppTheme theme)
    {
        Variables = ThemeVarMap.For(theme);
        TextPrimary = TokenCss.Value(theme.TextPrimary);
        // The page's own scrollbars only when the theme has an opinion on them. `scrollbar-color` is inherited by every
        // element, and Chromium ignores `::-webkit-scrollbar` wherever it is set, so writing the defaults would switch
        // off an app's own scrollbar CSS for a colour the platform's scrollbars already follow through `color-scheme`.
        // The SDK's own drawn scrollbars (a table's) take the slots either way.
        StatesScrollbars = theme.ScrollbarThumb != theme.TextMuted.WithOpacity(0.55f)
            || theme.ScrollbarTrack != theme.SurfaceSubtle;
        var block = new StringBuilder();
        foreach (var slot in Slots)
        {
            if (block.Length > 0) block.Append(';');
            block.Append(Variable(slot.Name)).Append(':')
                .Append(slot.Read(theme) is { } token ? TokenCss.Value(token) : "initial");
        }
        Block = block.ToString();
    }

    /// <summary>The page's scrollbars, in the theme's two colours: written where <see cref="StatesScrollbars"/>.</summary>
    internal const string Scrollbars = "var(--eq-color-scrollbar-thumb) var(--eq-color-scrollbar-track)";

    /// <summary>The colours of <paramref name="theme"/>, read once for each theme object.</summary>
    public static ThemeColors Of(IAppTheme theme) => Cache.GetValue(theme, static read => new ThemeColors(read));

    /// <summary>
    /// Whether two themes answer the same colours at every level, read token by token: a list wraps every styled row in a
    /// theme of its own that changes a slot of the row's and no colour, so asking allocates nothing.
    /// </summary>
    public static bool Same(IAppTheme one, IAppTheme other)
    {
        if (ReferenceEquals(one, other)) return true;
        foreach (var slot in Members)
            if (slot.Read(one) != slot.Read(other)) return false;
        // The five a variant answers. Its hover is derived from two of them.
        foreach (var variant in Variants)
            if (one.Colors(variant) != other.Colors(variant)) return false;
        return true;
    }

    /// <summary>The declarations a section's scope makes, WHOLE and as one text, which names its class. A colour the theme
    /// answers none of is <c>initial</c>, so the block never depends on what stands around the section.</summary>
    public string Block { get; }

    /// <summary>The variable each of the theme's literals is read back to.</summary>
    public ThemeVarMap Variables { get; }

    /// <summary>The theme's ink, as the realizer writes a token.</summary>
    public string TextPrimary { get; }

    /// <summary>Whether the theme states its scrollbars, rather than leaving them the platform's.</summary>
    public bool StatesScrollbars { get; }

    /// <summary>The custom property of the colour named <paramref name="name"/>.</summary>
    internal static string Variable(string name) => $"--eq-color-{name}";

    /// <summary>One colour of a theme: its name in the page, how a theme answers it, null where it may answer none, and
    /// whether it is the document's chrome, which no literal is read back to.</summary>
    internal sealed record Slot(string Name, Func<IAppTheme, ColorToken?> Read, bool Chrome = false);
}
