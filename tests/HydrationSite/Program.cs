using eQuantic.UI.Primitives;
using eQuantic.UI.Server;

var builder = WebApplication.CreateBuilder(args);

// Photon, or a theme the runtime does not carry when the configuration asks for one (#2283).
IAppTheme theme = builder.Configuration["HydrationSite:Theme"] == "tinted" ? new HydrationSite.TintedTheme() : PhotonTheme.Instance;
builder.Services.AddUI(options => options.ScanAssembly(typeof(Program).Assembly).UseTheme(theme));
// CookiePage reads the request's cookies, in its prefetch and in its server action.
builder.Services.AddHttpContextAccessor();
// The site answers the consent question itself, on the server and in the browser (#2967).
builder.Services.AddSingleton<IConsent, HydrationSite.HouseConsent>();

var app = builder.Build();

app.UseRequestLocalization(options =>
{
    options.SetDefaultCulture("en");
    options.AddSupportedUICultures("en", "pt-BR");
    options.AddSupportedCultures("en", "pt-BR");
});

// What a real site did to serve its catalogue at another path (#1778): the server draws CataloguePage for
// /promo, while the browser's router gives /promo to PromoPage.
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/promo") context.Request.Path = "/catalogue";
    await next();
});
// A redirect, which a page's test follows to where the page is served: the home page's path, asked with
// `go`, sends the browser to the catalogue.
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/" && context.Request.Query.ContainsKey("go"))
    {
        context.Response.Redirect("/catalogue");
        return;
    }
    await next();
});
// After the rewrite, as a rewrite has to be: the routing a minimal host adds by itself runs first otherwise.
app.UseRouting();

// The page FramePage frames, counted: a frame the harness keeps empty never asks for it.
app.MapGet("/framed", () =>
{
    Interlocked.Increment(ref Program.FramedAsked);
    return Results.Content("<!doctype html><title>Framed</title><p>Framed</p>", "text/html");
});

// A redirect that sets a cookie on the way, as a site's preview link does (#2102): HttpOnly, so no script of the page
// reads it, and the page it leads to is drawn for a browser that holds it.
app.MapGet("/cookie/set", (HttpContext context, string word, string to, bool secure = false, bool host = false) =>
{
    context.Response.Cookies.Append(host ? HydrationSite.Pages.CookiePage.HostCookieName : HydrationSite.Pages.CookiePage.CookieName, word,
        new CookieOptions { HttpOnly = true, Path = "/", Secure = secure });
    return Results.Redirect(to);
});

app.UseStaticFiles();
app.MapUI();
app.MapPage<HydrationSite.Pages.ExtrasPage>("/extras");

app.Run();

/// <summary>The site's entry point, which the tests' WebApplicationFactory starts.</summary>
public partial class Program
{
    /// <summary>How many times a frame asked for the page FramePage frames, since the process started.</summary>
    public static int FramedRequests => Volatile.Read(ref FramedAsked);

    private static int FramedAsked;
}
