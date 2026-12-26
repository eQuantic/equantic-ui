namespace eQuantic.UI.Server;

/// <summary>
/// How the visitor's theme choice is remembered, read from <c>Eq:ThemeCookie</c> in configuration and stated in code with
/// <see cref="UIOptions.ConfigureThemeCookie"/>, which stands over it.
/// <para>
/// It is one object because both halves must agree: the browser's controller writes this cookie and the server reads it.
/// Set apart they would drift, and the server would read a name nobody writes: persistence would stop working while every
/// part of it still looked correct.
/// </para>
/// </summary>
public sealed class ThemeCookieOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "Eq:ThemeCookie";

    /// <summary>
    /// Whether the choice is remembered at all. Off, no cookie is written and every visit starts from the mode the app
    /// declares (<see cref="UIOptions.UseInitialThemeMode(eQuantic.UI.Primitives.ThemeMode)"/>) or the operating system's:
    /// for a site that must set no cookie, or one that keeps the choice somewhere of its own. An app that wants to start
    /// remembering the moment a visitor accepts a banner writes the cookie itself.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The cookie's name. Worth stating when two eQuantic apps share a domain and should not inherit each other's theme, or
    /// when an existing site already has a convention.
    /// </summary>
    public string Name { get; set; } = "eq-theme";

    /// <summary>How many days the choice is kept from the last time it was made.</summary>
    public int Days { get; set; } = 365;
}
