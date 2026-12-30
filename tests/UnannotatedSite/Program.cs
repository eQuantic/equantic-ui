using eQuantic.UI.Primitives;
using eQuantic.UI.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddUI(options => options.ScanAssembly(typeof(Program).Assembly).UseTheme(PhotonTheme.Instance));

var app = builder.Build();

app.UseStaticFiles();
app.MapUI();

app.Run();

/// <summary>The site's entry point, which the tests' WebApplicationFactory starts.</summary>
public partial class Program;
