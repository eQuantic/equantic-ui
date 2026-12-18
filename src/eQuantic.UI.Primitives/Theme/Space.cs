namespace eQuantic.UI.Primitives;

/// <summary>
/// A distance between things — a gap, a padding, an inset, an offset — as the theme's SPACING SCALE states it
/// (spec §03: Photon has NO margin property, so parents own spacing through gap and padding).
/// <para>
/// It is one of two things. A STEP (<see cref="Step"/> is not <see cref="SpaceStep.None"/>) names a rung of the
/// scale, <see cref="Value"/> times over, and means whatever dp the theme drawn in gives that rung: the scale of
/// the nearest <see cref="Theme"/> above the node, the app's at the root (<see cref="SpaceScale.Resolve"/>). A
/// LITERAL (<see cref="SpaceStep.None"/>) is <see cref="Value"/> dp on every scale, which is what a bare number
/// converts to, so <c>Row(gap: 12)</c> keeps meaning twelve.
/// </para>
/// <para>
/// The resolution is the layout's, as Flutter resolves an <c>EdgeInsetsDirectional</c> against the ambient
/// <c>Directionality</c> in the render object: the node carries the unresolved value and never learns its parent. On
/// the web a step is written <c>var(--eq-space-s4)</c> and the browser resolves it where the cascade puts it; Photon
/// and email resolve it where they measure and write.
/// </para>
/// <para>
/// The operators are written as <c>with</c> expressions, so a member the type gains later survives them.
/// There is no conversion to <c>float</c> and no <c>+</c>: two steps do not sum without a theme. A component that
/// needs the number resolves it against the theme it draws in, <c>context.Theme.Spacing.Resolve(space)</c>.
/// </para>
/// </summary>
[ZeroConstructs("value-types.ts: `constructor(step = 'none', value = 0)`.")]
public readonly record struct Space(SpaceStep Step, float Value)
{
    public const float S1 = 4;    // icon↔text micro-gap, badge padding
    public const float S2 = 8;    // gap inside controls, chip gaps
    public const float S3 = 12;   // compact control padding, list gaps
    public const float S4 = 16;   // screen gutter, card padding, list inset
    public const float S5 = 20;   // roomy card padding, sheet gutter
    public const float S6 = 24;   // between content groups
    public const float S8 = 32;   // section breaks
    public const float S10 = 40;  // hero padding
    public const float S12 = 48;  // empty-state breathing room
    public const float S16 = 64;  // large vertical rhythm

    /// <summary>The screen gutter — the inset every full-width surface keeps from the edge. An
    /// alias for <see cref="S4"/> that says WHY, so a screen reads `Space.Gutter` and a card's own
    /// padding reads `Space.S4`.</summary>
    public const float Gutter = S4;

    /// <summary>Whether this is a literal number of dp (<see cref="SpaceStep.None"/>) and no rung of a scale. What the
    /// resolver and the writers ask, rather than comparing <see cref="Step"/>: a distance gained later (one that
    /// follows the window, #1039) arrives as init-only members outside the primary constructor, never a positional
    /// parameter, and is no literal.</summary>
    public bool IsLiteral => Step == SpaceStep.None;

    /// <summary>A bare number is a LITERAL distance, the same dp on every scale: <c>Gap(12)</c>.</summary>
    [ConversionPassesThrough("The twin's nodes normalize a number through Space.from, so a distance "
        + "crosses as the number it is and every `Gap(12)` stays a plain 12; code eqc writes calls Space.fromFloat.")]
    public static implicit operator Space(float dp) => new(SpaceStep.None, dp);

    /// <summary>The distance <paramref name="factor"/> times over, on the same rung: two of a step stay a step
    /// (<c>calc(var(--eq-space-s2) * 2)</c> on the web), and a literal stays a literal.</summary>
    public static Space operator *(Space space, float factor) => space with { Value = space.Value * factor };

    /// <summary>The distance <paramref name="factor"/> times over, on the same rung (the other order of the operands).</summary>
    public static Space operator *(float factor, Space space) => space with { Value = space.Value * factor };

    /// <summary>The distance the other way, on the same rung: an offset that pulls a node past its edge.</summary>
    public static Space operator -(Space space) => space with { Value = -space.Value };
}
