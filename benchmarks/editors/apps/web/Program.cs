using System.IO.Compression;
using System.Text.Json;
using BenchBoard.Data;
using EditorBench.Web;
using Microsoft.AspNetCore.ResponseCompression;

// Serves one of the two editors' pages: --editor monaco, or --editor codemirror.
var builder = WebApplication.CreateBuilder(args);
var editor = builder.Configuration["editor"] ?? throw new InvalidOperationException("Say which page this serves: --editor monaco or --editor codemirror.");
var pages = JsonSerializer.Deserialize<Dictionary<string, PageAssets>>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pages.json")), JsonSerializerOptions.Web)!;

// The page is compressed as eQuantic.UI's server compresses its own: Brotli at Optimal.
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);

var app = builder.Build();

app.UseResponseCompression();
// Every script has a hash in its name, so a browser may keep it for good.
app.Use((context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/assets"))
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Task.CompletedTask;
        });
    return next(context);
});
app.MapStaticAssets();
app.MapGet("/", (string? doc, string? setup) =>
{
    // An editor with no page of its own for a setup ships as its main one: CodeMirror's defaults are basicSetup.
    var page = pages.GetValueOrDefault($"{editor}-{setup}") ?? pages[editor];
    return Results.Content(new EditorDocumentPage(editor, page).Render(new EditorDocuments().Of(doc ?? "1000")), "text/html; charset=utf-8");
});

app.Run();
