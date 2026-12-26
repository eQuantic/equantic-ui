using eQuantic.UI.Images;
using eQuantic.UI.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Images;

/// <summary>
/// Extension methods for configuring image optimization in eQuantic.UI.
/// </summary>
public static class ImageExtensions
{
    /// <summary>
    /// Adds image optimization services to the DI container, under the settings of <c>Eq:Images</c> in configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">What the code says of the settings, over what configuration said.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddImageOptimization(
        this IServiceCollection services,
        Action<ImageOptimizationOptions>? configure = null)
    {
        // Configuration is read once, under the code of every call: read again by a second call, a library's beside the
        // app's, it would stand over what the first one's code said.
        var images = services.AddOptions<ImageOptimizationOptions>();
        if (!services.Any(service => service.ImplementationType == typeof(ImageOptimizationOptionsValidator)))
        {
            services.AddSingleton<IValidateOptions<ImageOptimizationOptions>, ImageOptimizationOptionsValidator>();
            images.Configure<IConfiguration>(ForgetTheListsConfigurationNames)
                .BindConfiguration(ImageOptimizationOptions.SectionName)
                .PostConfigure<IHostEnvironment>((options, environment) => options.CacheDirectory = CacheDirectoryOf(options, environment))
                .ValidateOnStart();
        }
        if (configure is not null) images.Configure(configure);

        // The settings as the optimizer, the cache and the generator take them: the validated ones.
        services.TryAddSingleton(provider => provider.GetRequiredService<IOptions<ImageOptimizationOptions>>().Value);
        services.TryAddSingleton<ImageOptimizer>();
        services.TryAddSingleton<ImageCache>();
        services.TryAddSingleton<BlurPlaceholderGenerator>();

        return services;
    }

    /// <summary>
    /// Empties each list the section names, before the section is bound: .NET's binder ADDS to an array that already has
    /// elements, so <c>"Formats": ["image/png"]</c> over the default would be WebP and PNG, WebP still the first one tried.
    /// </summary>
    private static void ForgetTheListsConfigurationNames(ImageOptimizationOptions images, IConfiguration configuration)
    {
        var section = configuration.GetSection(ImageOptimizationOptions.SectionName);
        if (section.GetSection(nameof(images.DeviceSizes)).Exists()) images.DeviceSizes = [];
        if (section.GetSection(nameof(images.ImageSizes)).Exists()) images.ImageSizes = [];
        if (section.GetSection(nameof(images.Formats)).Exists()) images.Formats = [];
        if (section.GetSection(nameof(images.Qualities)).Exists()) images.Qualities = [];
    }

    /// <summary>The folder the copies are kept in: the app's, under its content root when relative, or
    /// <see cref="OwnFolder"/>.</summary>
    private static string? CacheDirectoryOf(ImageOptimizationOptions images, IHostEnvironment environment) =>
        string.IsNullOrWhiteSpace(images.CacheDirectory)
            ? OwnFolder.Of(environment.ApplicationName)
            : Path.GetFullPath(images.CacheDirectory, environment.ContentRootPath);

    /// <summary>
    /// Maps the image optimization endpoint, and that is the whole of it — there is no global
    /// state to switch on. Call after UseStaticFiles() and before MapUI().
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>The web application for chaining.</returns>
    public static WebApplication UseImageOptimization(this WebApplication app)
    {
        // Resolved and dropped ON PURPOSE: this overload is the one an author can reach without
        // having called AddImageOptimization, and a missing registration should stop the app at
        // startup rather than answer the first image request with a 500 from inside the handler.
        app.Services.GetRequiredService<ImageOptimizer>();
        MapImageEndpoint(app);
        return app;
    }

    /// <summary>
    /// Registers the optimizer's services and maps its endpoint, through the UIOptions fluent
    /// surface. Nothing else turns on: the endpoint reads its options per request.
    /// </summary>
    public static UIOptions UseImageOptimization(
        this UIOptions options, 
        Action<ImageOptimizationOptions>? configure = null)
    {
        // Said once: an app's call and a library's both name the optimizer, and the settings of the first would win
        // without a word if the second said another (#2366). The same settings register its services once, and other
        // settings are refused at startup, naming the one that differs. Compared alone, before configuration is known: it is
        // the same under both.
        var candidate = new ImageOptimizationOptions();
        configure?.Invoke(candidate);
        if (Installed.TryGetValue(options, out var earlier))
        {
            if (Differing(earlier, candidate) is { } setting)
                throw new ArgumentException(
                    $"Image optimization is already used with another {setting}: a library's call and the app's say the "
                    + "same in both, or the settings of whichever came first would win without a word.", nameof(configure));
            return options;
        }

        Installed.Add(options, candidate);
        options.RegisterServices(services => services.AddImageOptimization(configure));
        // No lookup here: the same call registered the services a line above, so there is nothing
        // to check and nothing to hand over.
        options.RegisterEndpoints(MapImageEndpoint);
        return options;
    }

    /// <summary>The settings each shell's optimizer was registered under.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UIOptions, ImageOptimizationOptions>
        Installed = new();

    /// <summary>The name of the first setting the two say differently, or null: every setting there is, read from the
    /// options type, a list by its elements.</summary>
    private static string? Differing(ImageOptimizationOptions earlier, ImageOptimizationOptions later) =>
        typeof(ImageOptimizationOptions).GetProperties().Where(property => property.GetIndexParameters().Length == 0)
            .FirstOrDefault(property => !SameValue(property.GetValue(earlier), property.GetValue(later)))?.Name;

    private static bool SameValue(object? earlier, object? later) =>
        earlier is System.Collections.IEnumerable first and not string && later is System.Collections.IEnumerable second
            ? first.Cast<object?>().SequenceEqual(second.Cast<object?>())
            : Equals(earlier, later);

    /// <summary>One owner of the route, which is the only reason this is still a method.</summary>
    private static void MapImageEndpoint(IEndpointRouteBuilder endpoints) =>
        // The endpoint IS the feature: the handler reads ImageOptimizationOptions from the
        // REQUEST's services on every call, so nothing needs handing to it here.
        endpoints.MapGet("/_equantic/image", ImageOptimizationMiddleware.HandleAsync);
}
