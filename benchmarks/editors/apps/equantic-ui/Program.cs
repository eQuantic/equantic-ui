using eQuantic.UI.Primitives;
using eQuantic.UI.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddUI(options =>
    options.ScanAssembly(typeof(Program).Assembly)
           .UseTheme(PhotonTheme.Instance)
           .ConfigureHtmlShell(shell => shell.Title = "CodeEditor"));

var app = builder.Build();

app.UseStaticFiles();
app.MapUI();

app.Run();
