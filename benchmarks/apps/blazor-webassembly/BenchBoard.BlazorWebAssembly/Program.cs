using BenchBoard.BlazorWebAssembly.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

// The client's HttpClient is registered in the browser; prerendering builds the same components on the
// server, which never calls it, and needs only the registration.
builder.Services.AddScoped<HttpClient>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();

// What the form posts: the server answers a valid entry with its reference.
app.MapPost("/api/submit", (BenchBoard.Data.FormEntry entry) => BenchBoard.Data.Receipt.Of(entry));

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BenchBoard.BlazorWebAssembly.Client._Imports).Assembly);

app.Run();
