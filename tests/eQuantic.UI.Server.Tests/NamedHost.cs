using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace eQuantic.UI.Server.Tests;

/// <summary>The host's environment as an app's own host registers it, under the name a test states.</summary>
internal sealed class NamedHost(string name) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = name;
    public string ApplicationName { get; set; } = "App";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
