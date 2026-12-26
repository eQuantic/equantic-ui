using Microsoft.AspNetCore.Http;

namespace eQuantic.UI.Server;

/// <summary>The cookie the browser's theme controller writes, and the only reason the server can
/// paint a visitor's chosen mode on the first byte.</summary>
internal static class ThemeCookie
{
    public const string Name = "eq-theme";

    /// <summary>
    /// The mode this request should paint in: the visitor's remembered choice, or
    /// <paramref name="declared"/> when they have not made one (null there means "follow the OS",
    /// which the server cannot resolve and must leave to CSS).
    /// <para>
    /// A visitor who handed the mode back to their system (<c>Apply(null)</c>) is remembered as <c>system</c>,
    /// which outranks a declared mode as a chosen one does. An unrecognised cookie value is ignored rather than
    /// trusted — it is user-supplied text.
    /// </para>
    /// <para>
    /// The name is asked for, with no default: read under the default name, a cookie the app had renamed was never
    /// found, and one it had turned off still was (#2613).
    /// </para>
    /// </summary>
    public static eQuantic.UI.Primitives.ThemeMode? Resolve(
        HttpContext? context, eQuantic.UI.Primitives.ThemeMode? declared, string cookieName) =>
        context?.Request.Cookies[cookieName] switch
        {
            "dark" => eQuantic.UI.Primitives.ThemeMode.Dark,
            "light" => eQuantic.UI.Primitives.ThemeMode.Light,
            "system" => null,
            _ => declared,
        };
}
