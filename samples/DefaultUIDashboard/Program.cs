using DefaultUIDashboard.Screens;
using eQuantic.UI.Code.CSharp;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server;
using eQuantic.UI.Gtm;

var builder = WebApplication.CreateBuilder(args);

// Who is signed in: a service the container hands the identity screen, registered as a class. The
// screen shows the name, and the authority never reaches a page.
builder.Services.AddSingleton(new eQuantic.Console.ConsoleIdentity
{
    Authority = "https://login.example.test/console-tenant",
    DisplayName = "Ada Lovelace",
});

// The C# the /csharp screen's editor is answered from: a project of the server's, with the types a page may use. Made once, since
// making it reads the framework's references.
var drawing = new CSharpProject();
drawing.Add("Shapes.cs", CSharpScreen.Shapes);

// Add UI services
builder.Services.AddUI(options =>
{
    options.ScanAssembly(typeof(Program).Assembly)
           // The frame every page is shown in: the sidebar, the toolbar and the drawer's state are the
           // layout's, written once, and the browser keeps it across navigations, so a sidebar left
           // open on one screen is open on the next. Each screen returns its content only.
           .UseLayout<eQuantic.Console.ConsoleLayout>()
           // Select the write-once design-system theme for the whole app (SSR + client). The server now
           // emits the NORMATIVE token stylesheet AND bridges the theme to the client (boot calls
           // setPhotonTheme) — swap this for MaterialTheme.Instance / MaterialTheme.FromSeed(seed) to
           // rebrand every shared component with nothing else changed. The theme carries the samples' brand
           // too, a record of the app's own that /colors reads with context.Theme.Value<BrandInks>() (#2464).
           .UseTheme(PhotonTheme.Instance.With(values: [new eQuantic.Samples.BrandInks()]))
           // Google Tag Manager, the whole install: the container in the shell, SPA page views
           // wired to the router, and IAnalytics armed for every page. One container per APP —
           // per-route variation is what the container's own triggers are for.
           .UseGtm("GTM-EQDEMO1")
           // The translation group in every page's head. This sample negotiates the culture from
           // the query and the cookie (below), so the alternates carry it the same way — a site
           // serving each language on its own path says PathPrefix() instead, and one whose
           // translations are separate pages answers with its own lambda.
           .UseAlternateLinks(AlternateUrls.QueryString(), "en", "pt-BR", "es", "ar")
           // What the server publishes, heard by the live screen: the topics a page may subscribe
           // to, each with who may hear it. Anyone may hear the console's quotes.
           .UseServerEvents(events => events.Topic("console:{feed}", rule => rule.AllowAnonymous()))
           // The files the uploads screen takes: 3D models and notes, under the policy the page reads
           // too, sent in parts to the endpoint this maps and received by the page's Server Action.
           .UseUploads(uploads => uploads.Accept(eQuantic.Console.SampleUploads.Models))
           // The project above, for the editors of a page. Each one opened has a fork of it: what a person types is in no other's
           // project, and a fork costs its own files and shares the references. Anyone may ask here, so anyone may read what the
           // project declares.
           .UseCodeServer(code => code.Serve("pad", _ => drawing.Fork().File("Program.cs"), rule => rule.AllowAnonymous()))
           // The strict Content-Security-Policy: every script and style the SDK writes carries the
           // request's nonce, GTM's hosts are the SDK's to add, and nothing here names a source. The
           // e2e suite loads every page under it and fails on a single violation (#1270).
           .UseContentSecurityPolicy()
           // The pages that may frame this app's pages and talk to them, as the frames screen does from
           // localhost to the same app at 127.0.0.1. Eq:FrameHost:AllowedOrigins adds the e2e
           // suite's port, and each one joins the policy's frame-ancestors by itself.
           .AllowFrameHostOrigins("http://localhost:5201")
           // The document (its surface, text, face, selection and scrollbars) is the theme's, so
           // the shell says only what the page is.
           .ConfigureHtmlShell(shell =>
           {
               shell.Title = "eQuantic Console";
               shell.ConfigureMetadata(seo => seo.Description("Admin console on the eQuantic.UI web layer"));
           });

});

// The service that publishes the live screen's quotes, one a second.
builder.Services.AddHostedService<eQuantic.Console.LiveQuotePublisher>();

var app = builder.Build();

// Track L D5: culture negotiation is ASP.NET's, wired by the APP — the SDK only reads the
// statics this middleware sets. Try /i18n with Accept-Language: pt-BR.
//
// The default providers include the QUERY string, the COOKIE and Accept-Language, in that order.
// The cookie is what makes the in-page switcher (M1) outlive the page: the browser's culture
// controller writes ASP.NET's own `.AspNetCore.Culture`, and this middleware reads it back on the
// next request — the SDK invents no transport of its own.
app.UseRequestLocalization(options =>
{
    // Arabic reads right to left: the shell says dir="rtl" from .NET's TextInfo, and the pages mirror.
    options.AddSupportedUICultures("en", "pt-BR", "es", "ar");
    options.AddSupportedCultures("en", "pt-BR", "es", "ar");
});

// Serve static files (including compiled JS)
app.UseStaticFiles();

// Serve the SPA shell, the Server Actions and the other endpoints the browser calls
app.MapUI();

app.Run();

