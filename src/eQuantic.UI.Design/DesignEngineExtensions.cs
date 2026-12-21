using eQuantic.UI.Design.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace eQuantic.UI.Design;

/// <summary>How a host composes the engine.</summary>
public static class DesignEngineExtensions
{
    /// <summary>
    /// Registers the engine: its options, its own operations, the session and <see cref="DesignEngine"/>. The
    /// engine and its session are transient, so each resolve is a fresh pair: a server that edits several projects
    /// holds one engine per project. The operations are singletons. Calling this twice registers nothing twice.
    /// <para>
    /// The host says which directories a request may name, in <see cref="DesignEngineOptions.Roots"/>, or that any
    /// path will do, in <see cref="DesignEngineOptions.AllowAnyPath"/>; an engine given neither is not built.
    /// </para>
    /// <para>
    /// A host adds an <see cref="IDesignOperation"/>, an <see cref="IPaletteSource"/> or an
    /// <see cref="IPropertyOptions"/> of its own with an ordinary registration beside this call.
    /// </para>
    /// </summary>
    public static IServiceCollection AddDesignEngine(
        this IServiceCollection services, Action<DesignEngineOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<DesignEngineOptions>();
        if (configure is not null) services.Configure(configure);

        foreach (var type in BuiltInOperations.Types)
            services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(IDesignOperation), type));

        services.TryAddTransient<DesignSession>();
        services.TryAddTransient<DesignEngine>();
        return services;
    }
}
