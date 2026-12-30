namespace eQuantic.UI.Primitives;

/// <summary>
/// What a theme says its motion roles are (<see cref="IAppTheme.MotionRoles"/>): for each role a theme can state, how
/// long it takes and the curve it runs on. The defaults are the design system's own (<see cref="Motion"/>), so a theme
/// that states nothing moves as it always did, and one whose design language times a movement differently states it
/// once: <c>new MotionRoles { Flight = new MotionSpec(500, Curve.Standard) }</c>.
/// <para>
/// A record, so two themes' roles compare with <c>==</c>, and so it crosses to the browser in the theme's JSON as the
/// spacing scale does.
/// </para>
/// </summary>
public sealed record MotionRoles
{
    /// <summary>An element flying between two places. <see cref="Motion.Flight"/> by default.</summary>
    public MotionSpec Flight { get; init; } = Motion.Flight;

    /// <summary>The design system's own roles, which a theme that states none answers.</summary>
    public static readonly MotionRoles Default = new();
}
