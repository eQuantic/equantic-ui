using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server;

/// <summary>
/// The light/dark hand DURING SERVER RENDERING: what a component that offers the switch is handed while its page is
/// drawn, so a constructor that asks for <see cref="IThemeController"/> resolves on both sides.
/// <para>
/// <see cref="Apply"/> is inert. There is no document to restyle on the server, the browser's controller takes the
/// switch over at hydration, and remembering a change HERE would be actively wrong: this is a singleton, so it would
/// hand one visitor's choice to the next visitor's first paint. The mode a page is drawn in is the request's
/// (<see cref="UIOptions.UseInitialThemeMode(ThemeMode)"/> and the theme cookie), and a component reads it as
/// <see cref="ComponentContext.AppMode"/>.
/// </para>
/// </summary>
internal sealed class SsrThemeController : IThemeController
{
    /// <summary>Intentionally does nothing — see the type's remarks.</summary>
    public void Apply(ThemeMode? mode)
    {
    }
}
