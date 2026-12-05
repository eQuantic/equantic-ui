using System.Text.Json;

namespace eQuantic.UI.Server.Client;

/// <summary>
/// The configuration the shell hands the client as <c>window.__EQ_CONFIG</c>, read by the boot
/// (<c>Resources/boot.ts</c>): the page this document drew, the module of the app's layout when it
/// declared one (<see cref="UIOptions.UseLayout{TLayout}"/>), the build it came from, whether it was
/// rendered on the server, whether the server streams rebuilds (<see cref="UIOptions.HotReloads(Microsoft.Extensions.Hosting.IHostEnvironment)"/>),
/// the density it was rendered at (which hydration lowers at before it switches to the browser's own,
/// #623), the theme cookie, the language-prefix policy, the route table, whether the server serves
/// events, the origins of the pages allowed to frame this one and talk to it (#2078) and, in
/// Development alone, the SDK's version, which the error overlay's report names (#1108).
/// Written by System.Text.Json alone (<see cref="Json"/>), so no string in it is quoted by hand.
/// </summary>
internal sealed record ClientConfig(
    string? Page,
    // Written when the app declared a layout alone: a page of an app without one carries no member for it.
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? Layout,
    string Version,
    bool Ssr,
    bool HotReload,
    string Density,
    object ThemeCookie,
    ClientCultureRoutes? CultureRoutes,
    IReadOnlyList<ClientRoute> Routes,
    bool ServerEvents,
    // The origins of the pages allowed to frame this one and talk to it (IFrameHost, #2078). Written when
    // the app allowed any: a page of an app that allowed none carries no member for it.
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? FrameHosts,
    // Written in Development alone: a page anywhere else carries no member for it.
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? SdkVersion)
{
    /// <summary>
    /// camelCase names, as the boot reads them, and the default encoder, which escapes every code
    /// unit a script element cannot carry raw: a line terminator, a control, a quote, and the
    /// <c>&lt;</c> of a <c>&lt;/script&gt;</c>.
    /// </summary>
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };
}
