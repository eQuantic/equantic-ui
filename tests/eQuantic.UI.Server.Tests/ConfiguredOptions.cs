using eQuantic.UI.Server;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The options as the server reads them: said in <c>AddUI</c>, over a configuration written here as <c>appsettings.json</c>
/// flattens it, and resolved from the services, which is when the configuration and the shell are read.
/// </summary>
internal static class ConfiguredOptions
{
    public static UIOptions Of(Action<UIOptions>? configure = null, params (string Key, string Value)[] configuration) =>
        Services(configure, configuration).GetRequiredService<UIOptions>();

    public static ServiceProvider Services(Action<UIOptions>? configure = null, params (string Key, string Value)[] configuration)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(configuration.ToDictionary(entry => entry.Key, entry => (string?)entry.Value))
            .Build());
        services.AddSingleton<IHostEnvironment>(new NamedHost(Environments.Production));
        services.AddUI(options => configure?.Invoke(options));
        return services.BuildServiceProvider();
    }
}
