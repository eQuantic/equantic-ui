namespace eQuantic.UI.Primitives;

/// <summary>
/// A partial style applied OVER the base while an interaction state is active (spec S5) — the
/// declarative twin of CSS pseudo-classes: no event handlers in app code, each realizer implements
/// the state natively (pseudo-class rules on web — zero JS; the interaction system on Photon).
/// Only the set members override; everything else keeps the base value.
/// <para>
/// A CLASS, where most of the style vocabulary is structs, because of where it lives: a
/// <see cref="BoxStyle"/> carries two of them (<see cref="BoxStyle.Hover"/> and
/// <see cref="BoxStyle.Focus"/>) and every box carries a <c>BoxStyle</c>, rebuilt each frame. As a
/// struct the pair was 184 of a <c>BoxStyle</c>'s 504 bytes, paid by the boxes that declare no state
/// as much as by the ones that do, and adding <see cref="Transform"/> and <see cref="Shadows"/> took
/// it to 256 (measured with <c>Unsafe.SizeOf</c>, #507). As a reference the pair is 16 bytes, and
/// only a box that declares a state pays for one, so a member added here costs nothing to the boxes
/// that never use it.
/// </para>
/// </summary>
public sealed record StyleDiff
{
    /// <summary>The fill while active, REPLACING the base's <see cref="BoxStyle.Background"/> whole: a state that
    /// keeps a layer of the base restates it. One colour that becomes another glides over the box's
    /// <see cref="BoxStyle.Transition"/>; any other change of fill swaps at once. <c>null</c> = keep the base.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A tile with neither a width, a height nor a fit.</exception>
    public Brush? Background
    {
        get => _background;
        init => _background = Brush.Sized(value);
    }

    private readonly Brush? _background;

    /// <summary>The <see cref="BoxStyle.Foreground"/> while active: what the text and icons inside
    /// that name no colour are drawn in, a label brightening under the pointer. <c>null</c> = keep
    /// the base (#614).</summary>
    public ColorToken? Foreground { get; init; }

    public ColorToken? BorderColor { get; init; }
    /// <summary><c>null</c> = keep the base border width.</summary>
    public float? BorderWidth { get; init; }
    /// <summary><c>null</c> = keep the base elevation.</summary>
    public int? Elevation { get; init; }
    /// <summary><c>null</c> = keep the base opacity.</summary>
    public float? Opacity { get; init; }
    /// <summary>Backdrop blur radius while active (the scrolled header's frosted veil).
    /// <c>null</c> = keep the base.</summary>
    public float? BackdropBlur { get; init; }

    /// <summary>
    /// The transform while active, REPLACING the base's <see cref="BoxStyle.Transform"/> the way a
    /// CSS rule replaces <c>transform</c>: a box rotated at rest and lifted on hover says both here.
    /// Center-anchored and paint-only, like the base's. <c>null</c> = keep the base (#504).
    /// </summary>
    public Transform2D? Transform { get; init; }

    /// <summary>
    /// The box's own shadows while active, REPLACING the base's <see cref="BoxStyle.Shadows"/> whole: a glow that deepens
    /// under the pointer. The elevation's shadows stay under them either way. <c>null</c> = keep the base (#504).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A shadow whose blur is below zero, naming <c>Shadows</c>.</exception>
    public IReadOnlyList<ShadowSpec>? Shadows
    {
        get => _shadows;
        init => _shadows = ShadowSpec.Drawable(value, nameof(Shadows));
    }

    private readonly IReadOnlyList<ShadowSpec>? _shadows;

    public bool IsEmpty =>
        Background is null && Foreground is null && BorderColor is null && BorderWidth is null
        && Elevation is null && Opacity is null && BackdropBlur is null
        && Transform is null && Shadows is null;
}
