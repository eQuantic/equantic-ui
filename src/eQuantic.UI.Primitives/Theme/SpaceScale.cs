namespace eQuantic.UI.Primitives;

/// <summary>
/// What a theme says its spacing rungs are, in dp (<see cref="IAppTheme.Spacing"/>): one value for each
/// <see cref="SpaceStep"/>. The default is the 4dp grid every screen of the SDK is drawn on, so a theme that states
/// nothing draws as it always did, and a design on another grid states it once (<c>SpaceScale.OnGrid(6)</c>) and
/// every gap, padding, inset and offset written with a step follows it, on every target.
/// <para>
/// A record, so the web and Photon compare two scales with <c>==</c> to decide whether a section needs a scope of its
/// own, and so it crosses to the browser in the theme's JSON as the slot records do.
/// </para>
/// </summary>
public sealed record SpaceScale
{
    public float S1 { get; init; } = 4;
    public float S2 { get; init; } = 8;
    public float S3 { get; init; } = 12;
    public float S4 { get; init; } = 16;
    public float S5 { get; init; } = 20;
    public float S6 { get; init; } = 24;
    public float S8 { get; init; } = 32;
    public float S10 { get; init; } = 40;
    public float S12 { get; init; } = 48;
    public float S16 { get; init; } = 64;

    /// <summary>The 4dp grid: today's ten values.</summary>
    public static readonly SpaceScale Default = new();

    /// <summary>
    /// The scale on a grid of <paramref name="unit"/> dp: each rung is its <see cref="SpaceStep"/> number times the
    /// unit, so <c>OnGrid(4)</c> is <see cref="Default"/> and <c>OnGrid(6)</c> makes <see cref="SpaceStep.S4"/> 24dp.
    /// </summary>
    public static SpaceScale OnGrid(float unit) => new()
    {
        S1 = (int)SpaceStep.S1 * unit,
        S2 = (int)SpaceStep.S2 * unit,
        S3 = (int)SpaceStep.S3 * unit,
        S4 = (int)SpaceStep.S4 * unit,
        S5 = (int)SpaceStep.S5 * unit,
        S6 = (int)SpaceStep.S6 * unit,
        S8 = (int)SpaceStep.S8 * unit,
        S10 = (int)SpaceStep.S10 * unit,
        S12 = (int)SpaceStep.S12 * unit,
        S16 = (int)SpaceStep.S16 * unit,
    };

    /// <summary>The dp of one rung. <paramref name="at"/> is where it is resolved: a scale that states a rung one way
    /// everywhere ignores it, as every scale does today.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="SpaceStep.None"/> is no rung, or a value no step has.</exception>
    public float Of(SpaceStep step, LayoutMetrics at = default) => step switch
    {
        SpaceStep.S1 => S1,
        SpaceStep.S2 => S2,
        SpaceStep.S3 => S3,
        SpaceStep.S4 => S4,
        SpaceStep.S5 => S5,
        SpaceStep.S6 => S6,
        SpaceStep.S8 => S8,
        SpaceStep.S10 => S10,
        SpaceStep.S12 => S12,
        SpaceStep.S16 => S16,
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, "A spacing scale has a value for each rung of the scale."),
    };

    /// <summary>The dp a distance is on this scale: a literal is itself, a step is its rung times the factor.
    /// <paramref name="at"/> is where it is resolved (<see cref="LayoutMetrics"/>), ignored by the two cases that exist.</summary>
    public float Resolve(Space space, LayoutMetrics at = default) =>
        space.IsLiteral ? space.Value : Of(space.Step, at) * space.Value;
}
