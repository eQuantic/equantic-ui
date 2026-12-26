namespace eQuantic.UI.Primitives;

/// <summary>
/// What the person told their system, and every frame a host draws honours: light or dark, more
/// contrast, less motion and larger text. A shell reads them from its platform and builds its host
/// with them, and a change it is told of replaces the record (#499).
/// <para>
/// Every member is <c>required</c>, so a shell that does not state one does not compile (CS9035), and
/// there is no default record and no factory: either would be a way of stating a setting nobody read.
/// Flutter's <c>MediaQueryData</c> gives each of its members a default, and an embedder that hands none
/// answers "no request" for ever, which is what this record exists to refuse.
/// </para>
/// <para>
/// The names are the vocabulary's, never a platform's: <see cref="ReducedMotion"/> is Reduce Motion on
/// Apple's systems, "Remove animations" on Android, animation effects on Windows and
/// <c>prefers-reduced-motion</c> in a browser, and <see cref="TypeScale"/> is what Dynamic Type, the
/// font scale and the text size setting each come to.
/// </para>
/// </summary>
[ServerOnly]
public sealed record SystemSettings
{
    /// <summary>The mode the frame draws in: the system's, or the one the app fixed or switched to
    /// through <see cref="IThemeController"/>.</summary>
    public required ThemeMode Mode { get; init; }

    /// <summary>The contrast the person asked for; every token resolves with it beside <see cref="Mode"/>.</summary>
    public required ContrastLevel Contrast { get; init; }

    /// <summary>Whether the person asked for less motion: a transition draws its target at once, loop
    /// motion rests, and a component reads it as <see cref="ComponentContext.ReducedMotion"/>.</summary>
    public required bool ReducedMotion { get; init; }

    /// <summary>
    /// The person's text size as the platform states it: the factor its body text grows by, 1 at its
    /// default, and the size it sets a text of a given size at (<see cref="Primitives.TypeScale"/>).
    /// Every style grows by it as its own <see cref="TypeStyle.Scaling"/> says, and a component reads
    /// it as <see cref="ComponentContext.TypeScale"/>. A <see cref="Primitives.TypeScale"/> has no
    /// public constructor and no <c>default</c>, so a shell states <c>Proportional</c> or
    /// <c>OfPlatform</c> by name, and one that has read nothing cannot state a factor of 0.
    /// </summary>
    public required TypeScale TypeScale
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(TypeScale));
    }
}
