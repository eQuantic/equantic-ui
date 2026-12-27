namespace eQuantic.UI.Server;

/// <summary>
/// The document every page is written into, as an app states it in <c>ConfigureHtmlShell</c>: one value is a property, a list
/// is added to with <c>Add…</c>, and an object of settings is configured with <c>Configure…</c>, the rule of
/// <see cref="UIOptions"/> (#2367).
/// </summary>
public class HtmlShellOptions
{
    /// <summary>The title of a page that names none of its own.</summary>
    public string Title { get; set; } = "eQuantic.UI App";

    /// <summary>The class of the document's root element, for CSS of the app's own.</summary>
    public string HtmlClass { get; set; } = "";

    /// <summary>
    /// The head elements every page carries, as DATA. They are rendered per request, so the shell
    /// stamps each script and style with that request's nonce (#1266). There is no raw-markup
    /// overload: text the shell did not build is text it cannot stamp. A package reads them to leave out a
    /// script the app already brings, its own copy of a chart library among them.
    /// </summary>
    public IReadOnlyList<HtmlTag> HeadTags => _headTags;

    private readonly List<HtmlTag> _headTags = new();

    /// <summary>The app's own CSS, in the order <see cref="AddStyles"/> added it.</summary>
    internal IReadOnlyList<string> Styles => _styles;

    private readonly List<string> _styles = new();

    /// <summary>
    /// Adds a head element as DATA — <see cref="HtmlTag"/> owns the quoting, encoding and closing.
    /// This is the authoring API: app code never types markup. An element identical to one already added is written
    /// once: the same <c>AddUI</c> lambda run by an app and by a library would otherwise write it twice (#2366).
    /// </summary>
    public HtmlShellOptions AddHeadTag(HtmlTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (!_headTags.Exists(added => added.IsIdenticalTo(tag))) _headTags.Add(tag);
        return this;
    }

    /// <summary>
    /// App-wide metadata DEFAULTS — a description, a fallback share image, a Twitter card type:
    /// whatever every page should say unless it says otherwise,
    /// <c>shell.ConfigureMetadata(seo =&gt; seo.Description("…"))</c>.
    /// <para>
    /// These seed the same collection a page's <c>IHandleMetadata</c> writes into, so a page
    /// overrides them BY KEY rather than adding a second tag. That is the whole point: these used
    /// to be raw head HTML, which shares no key with anything, so an app that set a description
    /// here and a page that set its own shipped two <c>&lt;meta name="description"&gt;</c> — a
    /// crawler being told the page cannot make up its mind — and there was no way for a page to
    /// win. The only way out was to leave the global empty, which made it useless for exactly the
    /// things a global is for.
    /// </para>
    /// </summary>
    public HtmlShellOptions ConfigureMetadata(Action<Metadata.SeoBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new Metadata.SeoBuilder(DefaultMetadata));
        return this;
    }

    /// <summary>
    /// The metadata every page starts from; a page's own overrides it BY KEY.
    /// </summary>
    internal Metadata.MetadataCollection DefaultMetadata { get; } = new();

    /// <summary>A <c>&lt;link rel="preconnect"&gt;</c> to an origin the page will fetch from,
    /// <c>https://fonts.gstatic.com</c>.
    /// <paramref name="crossOrigin"/> matters for font/CORS fetches (fonts.gstatic.com wants it).</summary>
    public HtmlShellOptions AddPreconnect(string origin, bool crossOrigin = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(origin);
        if (!IsOfASite(origin))
            throw new ArgumentException($"'{origin}' names no site: write the origin whole, https://fonts.gstatic.com.", nameof(origin));
        var tag = HtmlTag.Link("preconnect", origin);
        if (crossOrigin) tag.Attr("crossorigin");
        return AddHeadTag(tag);
    }

    /// <summary>A stylesheet the page links, by its address: one of the app's own files (<c>/css/app.css</c>) or another
    /// site's. A component states the ones it needs the same way, in <see cref="Assets.AssetBuilder"/>.</summary>
    public HtmlShellOptions AddStylesheet(string href)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(href);
        return AddHeadTag(HtmlTag.Link("stylesheet", FromAnyPage(href, nameof(href))));
    }

    /// <summary>A script the page loads, by its address (deferred by default — head scripts must not
    /// block parsing). A component states the ones it needs the same way, in <see cref="Assets.AssetBuilder"/>.</summary>
    public HtmlShellOptions AddScript(string src, bool defer = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(src);
        return AddHeadTag(HtmlTag.Script(src: FromAnyPage(src, nameof(src)), defer: defer));
    }

    /// <summary>
    /// <paramref name="address"/>, refused when a browser would read it from the page it stands in: the shell is every
    /// page's, so <c>css/app.css</c> is found from <c>/</c> and is <c>/blog/css/app.css</c> on <c>/blog/post</c>.
    /// </summary>
    private static string FromAnyPage(string address, string parameter) =>
        address.StartsWith('/') || address.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || IsOfASite(address)
            ? address
            : throw new ArgumentException($"'{address}' is read from the page it stands in, and the shell is every page's: write a "
                + $"file of the app's from its root, /{address.TrimStart('~', '.', '/')}, and another site's whole, https://….", parameter);

    /// <summary>Whether <paramref name="address"/> names its site, in the page's own scheme or in one it says.</summary>
    private static bool IsOfASite(string address) =>
        address.StartsWith("//", StringComparison.Ordinal)
        || (Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));

    /// <summary>
    /// ESCAPE HATCH: CSS of the app's own, for what the theme cannot say yet. The document's surface,
    /// text, faces, selection, placeholder and scrollbars are the theme's (<c>IAppTheme</c>), written
    /// in the theme's stylesheet; this CSS comes after it in the head, so a rule here wins every tie
    /// with the SDK's. Each call appends, and nothing an app adds replaces the SDK's rules.
    /// </summary>
    public HtmlShellOptions AddStyles(string css)
    {
        ArgumentNullException.ThrowIfNull(css);
        _styles.Add(css);
        return this;
    }
}
