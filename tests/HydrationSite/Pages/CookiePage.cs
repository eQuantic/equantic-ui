using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page drawn for a browser that holds a cookie (#2102), as a site's pages are drawn for an editor behind a preview
/// link: its prefetch reads the cookie into the word it draws, and once mounted it asks the server, through a server
/// action, which word the request it sends carries. It says an error when it was drawn with no word, or when its server
/// action carries another, so a test that does not hold the browser's cookies, or whose page loses them on its later
/// requests, cannot pass.
/// </summary>
[Page("/cookie")]
public sealed class CookiePage : StatefulComponent, IServerPrefetch
{
    /// <summary>The cookie the page is drawn for.</summary>
    public const string CookieName = "hydration-word";

    /// <summary>The same cookie under the `__Host-` prefix, which a browser keeps only when it is Secure, on the root
    /// path and bound to its host, as a site names a cookie it binds to its host.</summary>
    public const string HostCookieName = "__Host-" + CookieName;

    /// <summary>The word the cookie held when the server drew the page.</summary>
    public string Word { get; private set; } = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        Word = Heard(services);
        return Task.CompletedTask;
    }

    /// <summary>The word the request the page sends now carries, as the server reads it.</summary>
    [ServerAction]
    public Task<string> WordTheServerHears() => Task.FromResult(Heard(GetService<IServiceProvider>()!));

    [ServerOnly]
    private static string Heard(IServiceProvider services)
    {
        var cookies = ((IHttpContextAccessor?)services.GetService(typeof(IHttpContextAccessor)))?.HttpContext?.Request.Cookies;
        return cookies?[CookieName] ?? cookies?[HostCookieName] ?? "";
    }

    protected override void OnMount() => _ = AskTheServer();

    private async Task AskTheServer()
    {
        if (Word.Length == 0) throw new InvalidOperationException("The page was drawn with no cookie.");
        var heard = await WordTheServerHears();
        if (heard != Word) throw new InvalidOperationException($"The server action heard '{heard}', and the page was drawn with '{Word}'.");
    }

    public override VisualNode Build(ComponentContext context) =>
        Text(Word.Length == 0 ? "No cookie" : Word, TypeRole.Heading);
}
