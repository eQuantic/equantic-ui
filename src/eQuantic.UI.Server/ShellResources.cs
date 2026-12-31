using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Assets;
using eQuantic.UI.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace eQuantic.UI.Server;

/// <summary>
/// What every page of an app carries and no request changes, served once beside the document instead of
/// inside it (#2283): the stylesheet a page is drawn from (the shell's frame, the faces the theme and the
/// app's catalogs ship, and the theme's sheet in the mode the request paints in), for a theme the runtime does not
/// already carry, the theme's data, and for a named format culture, that culture's format data (#2292).
/// <para>
/// Each is linked from the document by the hash of its text and answered from that address compressed and
/// immutable, as the runtime's set is, so a browser reads it once for every page it visits. Written into
/// every document, it was read again on every page, and uncompressed for every visitor whose request carries a
/// credential, since a document answers one visitor and may hold their secret beside text they put there (#2333).
/// These hold neither: they are the same for every visitor.
/// </para>
/// <para>
/// The stylesheet is written into every document by default (#2298). A link in the head blocks the first paint until the
/// file arrives, which costs a round trip after the document's first byte, and on a slow link its bytes cross beside every
/// module the head preloads: linked on every page, the first paint of a cold load came twice as late. An app that would
/// rather save the sheet's bytes on every page after the first opts in (<see cref="UIOptions.LinkedShellStylesheet"/>):
/// the document of a browser that does not have the file carries its text and fetches the file after its content without
/// waiting for it, the response's cookie names the file, and a browser whose cookie names the file the page paints from
/// is sent the link. The cookie names one file and nothing about the visitor, and an app's consent policy decides whether
/// it is written: without it every page carries the sheet.
/// </para>
/// <para>
/// Every text is a function of the app's options, or of a culture its address names, so any instance of the app answers
/// any address another instance wrote, and a hash nothing here writes is not found. A culture's text is also a function of
/// the ICU data .NET reads it from, which instances on different images may not share: a culture's address under a hash
/// this instance does not write is answered with this instance's file for that culture, and never kept (<see cref="CultureStandIn"/>).
/// </para>
/// </summary>
internal sealed class ShellResources
{
    /// <summary>The URL folder the resources are answered from.</summary>
    public const string Route = "/_equantic/shell";

    /// <summary>The cookie that names the stylesheet a browser was sent the file of.</summary>
    public const string CookieName = "eq-shell";

    /// <summary>How long the cookie is kept: as long as the file is cached, which is <c>immutable</c> for a year.</summary>
    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(365);

    /// <summary>
    /// The shell's own frame, before every other rule so an app can override it: the app root is the web
    /// mirror of the native window, a determinate frame at least one viewport tall whose single child, the
    /// page root, stretches to it.
    /// <para>
    /// The frame is exactly one viewport, and the ROW is pinned to it, so a percentage height inside resolves
    /// against the viewport and not against whatever the content came to. An APP page (root
    /// <c>Height=Fill</c>, <c>height:100%</c>) is exactly one viewport and scrolls inside; a DOCUMENT page
    /// (auto-height root) grows past the frame and the body scrolls.
    /// </para>
    /// <para>
    /// The root is START-aligned and given <c>min-height:100%</c> rather than stretched: at least the frame,
    /// and free to be taller. A stretched root cannot exceed the frame, so its children absorbed its content,
    /// and a child whose overflow is not visible (<c>Clip=true</c>) has an automatic minimum size of zero and
    /// was crushed to nothing: the site lost its whole hero to a 0px-tall box (<c>AppFrameCssTests</c>).
    /// </para>
    /// </summary>
    internal const string FrameRules =
        "#app { height: 100vh; height: 100dvh; display: grid; grid-template-rows: 100vh; grid-template-rows: 100dvh; align-items: start; }\n"
        + "#app > * { min-height: 100%; }\n";

    private readonly IAppTheme _theme;
    private readonly bool _linksStylesheet;
    private readonly ServedFonts _fonts;
    private readonly Lazy<Resource>[] _sheets;
    private readonly Lazy<Resource?> _themeData;

    /// <summary>A file per format culture a page was rendered or asked in. Only a culture .NET knows has one, so the set is
    /// bounded by .NET's own list.</summary>
    private readonly ConcurrentDictionary<string, (Resource File, string Format)> _cultures = new(StringComparer.Ordinal);

    /// <summary>The name a culture's file starts with, before the culture's own name and the hash.</summary>
    private const string CulturePrefix = "culture.";

    public ShellResources(UIOptions options, ServedFonts fonts)
    {
        _theme = options.Theme ?? PhotonTheme.Instance;
        _linksStylesheet = options.LinkedShellStylesheet;
        _fonts = fonts;
        _sheets = [Sheet(null), Sheet(ThemeMode.Light), Sheet(ThemeMode.Dark)];
        _themeData = new Lazy<Resource?>(() => ThemeData(_theme));
    }

    /// <summary>
    /// How the document of <paramref name="context"/> carries the stylesheet a page painting in <paramref name="mode"/> is
    /// drawn from: written into the head, unless the app links it. Then it is linked when the request's cookie names that
    /// file, and otherwise written into the head, with the file fetched after the content and the cookie set to name it,
    /// when the app's consent policy lets the cookie be written.
    /// </summary>
    public ShellStyle StyleFor(HttpContext context, ThemeMode? mode)
    {
        var sheet = _sheets[Slot(mode)].Value;
        var inline = new ShellStyle(StyleElementText.Of(sheet.Text), null, null);
        if (!_linksStylesheet) return inline;
        if (context.Request.Cookies[CookieName] == sheet.Hash) return new ShellStyle(null, sheet.Url, null);
        if (context.Features.Get<ITrackingConsentFeature>() is { CanTrack: false }) return inline;

        context.Response.Cookies.Append(CookieName, sheet.Hash, new CookieOptions
        {
            Path = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : "/",
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = CookieLifetime,
        });
        return new ShellStyle(StyleElementText.Of(sheet.Text), null, sheet.Url);
    }

    /// <summary>
    /// The address of the script that hands the browser the app's theme before the page hydrates, or null when
    /// the runtime already carries that theme: Photon's is the runtime's own, generated from the same tokens
    /// (<c>theme-bridge.photon.json</c> pins the two), so a page drawn from it sends no data for it.
    /// </summary>
    public string? ThemeDataUrl => _themeData.Value?.Url;

    /// <summary>
    /// How a page hands the browser its format culture's data before it hydrates (#2292): the address of a script that
    /// sets <c>window.__EQ_CULTURE_FORMAT__</c> to the culture's name and its format, from .NET's own data
    /// (<see cref="CultureFormatBridge"/>), or the data itself, for the document to write. Neither for the invariant
    /// culture, whose format the runtime boots in.
    /// <para>
    /// The file is .NET's own culture of that name, the same for every page and visitor in it, so it is linked rather than
    /// written into every document. A request's culture whose data is not that culture's (one the app changed, the server
    /// account's where the app asks for it (<see cref="UIOptions.ServerAccountFormats"/>), a culture .NET does not ship)
    /// has no file, and the document carries its data, as every document did
    /// before. The data is serialized once for the request, for the comparison and for the document alike.
    /// </para>
    /// </summary>
    public CultureFormatLink FormatOf(CultureInfo culture)
    {
        if (culture.Name.Length == 0) return default;
        var format = CultureFormatBridge.SerializeJson(culture);
        return Predefined(culture.Name) is { } predefined && CultureData(predefined) is var linked && linked.Format == format
            ? new CultureFormatLink(linked.File.Url, null)
            : new CultureFormatLink(null, format);
    }

    /// <summary>The resource a file name under <see cref="Route"/> names, or null when none has that name.</summary>
    public Resource? Find(string file) =>
        _sheets.Select(sheet => sheet.Value).Append(_themeData.Value)
            .Append(CultureAddress(file) is { } address ? CultureData(address.Culture).File : null)
            .FirstOrDefault(resource => resource is not null && resource.File == file);

    /// <summary>
    /// This instance's file for the culture <paramref name="file"/> names, when the address is a culture's under a hash this
    /// instance does not write, or null. Another instance wrote it, from the ICU data of its own image: the browser is
    /// handed this instance's data for the culture the address names, which boot installs, rather than a page left to
    /// format through <c>Intl</c>. The answer is not the address's text, so it is never kept as immutable.
    /// </summary>
    public Resource? CultureStandIn(string file) =>
        CultureAddress(file) is { } address && IsHash(address.Hash) && CultureData(address.Culture).File is var own
        && own.Hash != address.Hash
            ? own
            : null;

    /// <summary>The culture and the hash a culture's address names, <c>culture.&lt;name&gt;.&lt;hash&gt;.js</c>, for a culture
    /// .NET ships under exactly that name, or null for any other file.</summary>
    private static (CultureInfo Culture, string Hash)? CultureAddress(string file)
    {
        if (!file.StartsWith(CulturePrefix, StringComparison.Ordinal) || !file.EndsWith(".js", StringComparison.Ordinal))
            return null;
        var named = file[CulturePrefix.Length..^".js".Length];
        var dot = named.LastIndexOf('.');
        if (dot <= 0) return null;
        var name = named[..dot];
        return Predefined(name) is { } culture && culture.Name == name ? (culture, named[(dot + 1)..]) : null;
    }

    /// <summary>Whether <paramref name="text"/> has the shape of the hash an address carries: 16 lowercase hex digits.</summary>
    private static bool IsHash(string text) => text.Length == 16 && text.All(char.IsAsciiHexDigitLower);

    /// <summary>The culture .NET ships under <paramref name="name"/>, or null when it ships none.</summary>
    private static CultureInfo? Predefined(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name, predefinedOnly: true);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The file of a culture .NET ships, and the format data it holds, which a request's culture is compared with.</summary>
    private (Resource File, string Format) CultureData(CultureInfo culture) => _cultures.GetOrAdd(culture.Name, _ =>
    {
        var format = CultureFormatBridge.SerializeJson(culture);
        // The serializer's encoder escapes every code unit a script cannot carry, `<` among them, as the theme's does.
        return (Resource.Of($"window.__EQ_CULTURE_FORMAT__ = {{\"name\":{JsonSerializer.Serialize(culture.Name)},"
            + $"\"format\":{format}}};\n", "js", "text/javascript; charset=utf-8", CulturePrefix + culture.Name + "."), format);
    });

    private static int Slot(ThemeMode? mode) => mode switch { ThemeMode.Light => 1, ThemeMode.Dark => 2, _ => 0 };

    private Lazy<Resource> Sheet(ThemeMode? mode) => new(() =>
        Resource.Of(FrameRules + _fonts.Rules + ThemeStylesheet.Generate(_theme, mode), "css", "text/css; charset=utf-8"));

    private static Resource? ThemeData(IAppTheme theme)
    {
        // A record of the theme's own values is written as a Server Action's result is, which the browser revives
        // with the record's hydration spec; its encoder escapes `<` there too.
        var json = ThemeBridge.SerializeJson(theme, ThemeRecord);
        return json == ThemeBridge.SerializeJson(PhotonTheme.Instance)
            ? null
            // The serializer's encoder escapes every code unit a script cannot carry, `<` among them.
            : Resource.Of($"window.__EQ_THEME__ = {json};\n", "js", "text/javascript; charset=utf-8");
    }

    /// <summary>One record of a theme's values, in the wire a Server Action's result crosses in (<see cref="Json.TwinWire"/>), with every
    /// member: the page reads the theme's records before it reads any bundle's list.</summary>
    private static string ThemeRecord(object record) =>
        JsonSerializer.Serialize(record, record.GetType(), Json.TwinWire.Of(null).For(record.GetType()));

    /// <summary>How a page's format culture travels: the address of its file, or its data written into the document.</summary>
    /// <param name="Url">The script the shell links, for a culture whose data is .NET's own.</param>
    /// <param name="Written">The data the document writes, for a culture whose data no file holds.</param>
    public readonly record struct CultureFormatLink(string? Url, string? Written);

    /// <summary>One resource: its text, the hash of it, the file name the hash gives it and its media type.</summary>
    public sealed record Resource(string Text, string Hash, string File, string ContentType)
    {
        /// <summary>Where a page links it.</summary>
        public string Url => $"{Route}/{File}";

        internal static Resource Of(string text, string extension, string contentType, string prefix = "")
        {
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
            return new Resource(text, hash, $"{prefix}{hash}.{extension}", contentType);
        }
    }
}
