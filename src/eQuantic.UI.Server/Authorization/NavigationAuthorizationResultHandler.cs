using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Authorization;

/// <summary>
/// How a refused CLIENT NAVIGATION is answered (#673). A navigation is a fetch to the page's own route
/// carrying <c>X-EQ-Navigate</c>, and a fetch cannot follow a scheme's challenge (an OpenID Connect
/// redirect is to another origin), so it is answered 401 when the visitor is not signed in and 403
/// when they are and lack the policy, marked with the header every navigation answer carries. The
/// router then loads the page in full, which the framework's own handling challenges or forbids.
/// <para>
/// Every other request goes to the handler the app had: its own when it registered one before
/// <c>AddUI</c>, the framework's otherwise. One it registers after the last <c>AddUI</c> replaces this one,
/// and answers a refused navigation itself. Every <c>AddUI</c> call decorates: one that finds this handler the last
/// registered leaves it where it is (a second call of an app and its libraries, #2383), and one that finds another
/// puts this in front of it, so a handler the app registered between a library's call and its own is wrapped like
/// one it registered before the first (#2366).
/// </para>
/// </summary>
internal sealed class NavigationAuthorizationResultHandler(IAuthorizationMiddlewareResultHandler inner)
    : IAuthorizationMiddlewareResultHandler
{
    /// <summary>
    /// How one decoration builds this handler: in front of the handler it moved under <paramref name="key"/>, which the
    /// container still builds and disposes, or in front of the framework's when there was none to move. Each decoration
    /// has a key of its own (#2383): a second <c>AddUI</c> that wraps what the app put in front of this handler moves it
    /// under a new key, and a handler the app built from this one's factory still resolves the inner handler of its
    /// own decoration, never the app's handler that wraps it.
    /// </summary>
    private sealed class Front(object? key)
    {
        public object Create(IServiceProvider provider) => new NavigationAuthorizationResultHandler(key is null
            ? new AuthorizationMiddlewareResultHandler()
            : provider.GetRequiredKeyedService<IAuthorizationMiddlewareResultHandler>(key));
    }

    /// <summary>
    /// Puts this handler in front of the one the app registered, keeping that one's lifetime and the
    /// container's ownership of it: a scoped handler with a scoped dependency is resolved from the
    /// request's scope and disposed with it (found by Copilot on #686). With none registered, the
    /// framework's handler is the inner one.
    /// <para>
    /// When the last handler registered is already this one, the caller is a second <c>AddUI</c>, which leaves it there:
    /// taking it for the app's wrapped it in a second copy of itself (#2383). It is told by its factory, which only a
    /// <see cref="Front"/> holds.
    /// </para>
    /// </summary>
    public static void Decorate(IServiceCollection services)
    {
        var app = services.LastOrDefault(d =>
            d.ServiceType == typeof(IAuthorizationMiddlewareResultHandler) && !d.IsKeyedService);
        if (app?.ImplementationFactory?.Target is Front) return;
        if (app is null)
        {
            services.Add(new ServiceDescriptor(typeof(IAuthorizationMiddlewareResultHandler), new Front(null).Create,
                ServiceLifetime.Singleton));
            return;
        }

        var key = new object();
        services.Remove(app);
        services.Add(app switch
        {
            { ImplementationInstance: { } instance } =>
                new ServiceDescriptor(typeof(IAuthorizationMiddlewareResultHandler), key, instance),
            { ImplementationFactory: { } factory } =>
                new ServiceDescriptor(typeof(IAuthorizationMiddlewareResultHandler), key,
                    (provider, _) => factory(provider), app.Lifetime),
            _ => new ServiceDescriptor(typeof(IAuthorizationMiddlewareResultHandler), key,
                app.ImplementationType!, app.Lifetime),
        });
        services.Add(new ServiceDescriptor(typeof(IAuthorizationMiddlewareResultHandler), new Front(key).Create,
            app.Lifetime));
    }

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Succeeded || !context.Request.Headers.ContainsKey(UIExtensions.NavigationHeader))
            return inner.HandleAsync(next, context, policy, authorizeResult);

        context.Response.StatusCode = authorizeResult.Challenged
            ? StatusCodes.Status401Unauthorized
            : StatusCodes.Status403Forbidden;
        context.Response.Headers[UIExtensions.NavigationHeader] = "1";
        return Task.CompletedTask;
    }
}
