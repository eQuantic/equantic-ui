using BenchBoard.Data;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddUI(options =>
{
    // The form's record lives in the data library every implementation shares, so the server is told it
    // may bind a Server Action's argument to it.
    options.AllowedDeserializationAssemblies.Add(typeof(FormEntry).Assembly);
    options.ScanAssembly(typeof(Program).Assembly)
           .UseTheme(PhotonTheme.Instance)
           .ConfigureHtmlShell(shell => shell.SetTitle("BenchBoard"));
});

var app = builder.Build();

app.UseStaticFiles();
app.UseServerActions();
app.MapUI();

app.Run();
