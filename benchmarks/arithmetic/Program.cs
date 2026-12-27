using System.Diagnostics;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server;
using GameArithmetic;
using GameArithmetic.Pages;

// `dotnet run -c Release -- net <plan.json>` measures the kernels here, in .NET. With no argument the app serves
// them to a browser: open /measure.html, and what it measured is written to the folder EQ_ARITHMETIC_RESULTS names.
if (args is ["net", var planFile])
{
    Console.WriteLine(DotNetMeasurement.Run(JsonDocument.Parse(File.ReadAllText(planFile)).RootElement));
    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddUI(options => options.ScanAssembly(typeof(KernelsPage).Assembly).UseTheme(PhotonTheme.Instance));

var app = builder.Build();
var results = Environment.GetEnvironmentVariable("EQ_ARITHMETIC_RESULTS") ?? Path.Combine(Path.GetTempPath(), "game-arithmetic");
Directory.CreateDirectory(results);

app.UseStaticFiles();
app.MapPost("/measured/{engine:regex(^[a-z0-9-]+$)}", async (string engine, HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body);
    await File.WriteAllTextAsync(Path.Combine(results, $"{engine}.json"), await reader.ReadToEndAsync());
    return Results.Ok();
});
app.MapUI();
app.Run();
