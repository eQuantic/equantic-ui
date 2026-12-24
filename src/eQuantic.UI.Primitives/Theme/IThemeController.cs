namespace eQuantic.UI.Primitives;

/// <summary>
/// The app's hand on the light/dark switch — a SERVICE, not a node, because the mode belongs to
/// the HOST: the window repaints, the browser restyles the page. A component that offers
/// the toggle asks for this the way it asks for a camera, and never learns which target answered.
/// <para>
/// It says nothing back: a component that SHOWS the mode reads <see cref="ComponentContext.AppMode"/>, which builds
/// it again when the mode changes. A mode kept here was a second answer to the same question, and it was
/// wrong before a window existed and after the system changed (#2613).
/// </para>
/// </summary>
public interface IThemeController
{
    /// <summary>
    /// Chooses the app's mode: the running target draws in <paramref name="mode"/> until the app applies another,
    /// whatever its system does meanwhile. Null ends the choice, and the app follows the system.
    /// </summary>
    void Apply(ThemeMode? mode);
}
