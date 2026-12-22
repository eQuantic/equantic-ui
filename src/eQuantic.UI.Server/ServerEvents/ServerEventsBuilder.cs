using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The server's half of server events, configured in <c>AddUI(ui =&gt; ui.UseServerEvents(events =&gt; …))</c>:
/// who may subscribe to which topics, and the seams an app may fill with its own piece.
/// </summary>
public sealed class ServerEventsBuilder
{
    private readonly List<ServerTopicTemplate> _templates = [];
    private readonly List<Type> _handlers = [];
    private readonly List<Action<ServerEventsOptions>> _configurations = [];
    private readonly List<Action<IEndpointConventionBuilder>> _endpoints = [];
    private Type? _backplane;

    /// <summary>
    /// The collection <see cref="Register"/> wrote to, once it has: a later <c>AddUI</c> call's lambda is run after the
    /// registration, so what it chooses by type (a backplane, a handler) is written there when it is chosen, and what
    /// the container reads by value (the limits, the templates) is read from this builder when it is first asked for.
    /// </summary>
    private IServiceCollection? _services;

    internal ServerEventsBuilder()
    {
    }

    /// <summary>
    /// Who may subscribe to the topics <paramref name="template"/> matches. The template is in
    /// ASP.NET Core's route syntax (<c>room:{roomId}</c>), its values reach the rule, and of two
    /// templates that match one topic the one whose literals fix more of it rules. Templates that fix as
    /// much all rule, and each must allow the subscription: an app tightens a topic a library declared,
    /// and nothing loosens it. A topic no template matches is refused.
    /// </summary>
    /// <exception cref="ArgumentException">The template does not parse, constrains a parameter, or its
    /// rule says neither anonymous access nor a policy nor a delegate.</exception>
    public ServerEventsBuilder Topic(string template, Action<ServerTopicRule> rule)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(template);
        ArgumentNullException.ThrowIfNull(rule);
        var configured = new ServerTopicRule(template);
        rule(configured);
        if (!configured.DecidesSomething)
            throw new ArgumentException(
                $"The rule for the topic template '{template}' says no one may subscribe and no one may not: "
                + "call AllowAnonymous(), RequireAuthorization(…) or Authorize(…).", nameof(rule));
        if (configured.IsAnonymous && (configured.RequiresAuthenticatedUser || configured.Policies.Count > 0 || configured.Delegates.Count > 0))
            throw new ArgumentException(
                $"The rule for the topic template '{template}' allows anyone and also requires something: choose one.", nameof(rule));
        _templates.Add(new ServerTopicTemplate(configured));
        return this;
    }

    /// <summary>Carries events between the app's instances through <typeparamref name="TBackplane"/>,
    /// registered as a singleton, instead of keeping them in the process.</summary>
    public ServerEventsBuilder UseBackplane<TBackplane>() where TBackplane : class, IServerEventBackplane
    {
        _backplane = typeof(TBackplane);
        if (_services is not null) RegisterBackplane(_services);
        return this;
    }

    /// <summary>Lets <typeparamref name="THandler"/> hear connections open and close and topics bound and
    /// released, resolved from each request's services.</summary>
    public ServerEventsBuilder AddHandler<THandler>() where THandler : class, IServerEventHandler
    {
        // Once: the same handler added by a library and by the app, or by one lambda that runs twice, hears each event once.
        if (_handlers.Contains(typeof(THandler))) return this;
        _handlers.Add(typeof(THandler));
        _services?.AddScoped(typeof(IServerEventHandler), typeof(THandler));
        return this;
    }

    /// <summary>Overrides the limits read from <c>Eq:ServerEvents</c>.</summary>
    public ServerEventsBuilder Configure(Action<ServerEventsOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _configurations.Add(configure);
        return this;
    }

    /// <summary>
    /// Configures the stream's endpoints as any of the app's own: <c>RequireRateLimiting</c>,
    /// <c>RequireCors</c> or anything else ASP.NET Core attaches to an endpoint (#1292). A cap on the
    /// streams one client holds is a concurrency limiter partitioned by client, which holds its lease for
    /// as long as the stream is open.
    /// </summary>
    public ServerEventsBuilder ConfigureEndpoints(Action<IEndpointConventionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _endpoints.Add(configure);
        return this;
    }

    /// <summary>What the app attaches to the endpoints, applied when they are mapped.</summary>
    internal IReadOnlyList<Action<IEndpointConventionBuilder>> EndpointConventions => _endpoints;

    internal void Register(IServiceCollection services)
    {
        _services = services;
        // One Configure that reads the list when the options are first asked for, so a limit a later AddUI call sets
        // is the limit, after every other call's.
        var options = services.AddOptions<ServerEventsOptions>().BindConfiguration(ServerEventsOptions.SectionName)
            .Configure(limits =>
            {
                foreach (var configure in _configurations) configure(limits);
            });
        // A limit the connections cannot run with stops the app from starting, instead of failing
        // each page that connects.
        options.ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<ServerEventsOptions>, ServerEventsOptionsValidator>());

        RegisterBackplane(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ServerEventConnections>();
        services.TryAddSingleton<IServerEventPublisher, ServerEventPublisher>();
        // The templates are read when the first subscription is decided, after every call's Topic.
        services.TryAddSingleton(_ => new ServerTopicAuthorizer([.. _templates]));
        services.AddHostedService<ServerEventsBackplaneListener>();
        foreach (var handler in _handlers) services.AddScoped(typeof(IServerEventHandler), handler);
    }

    /// <summary>The in-process backplane unless the app chose one, which takes the place of whatever was registered.</summary>
    private void RegisterBackplane(IServiceCollection services)
    {
        if (_backplane is null) services.TryAddSingleton<IServerEventBackplane, InMemoryServerEventBackplane>();
        else services.Replace(ServiceDescriptor.Singleton(typeof(IServerEventBackplane), _backplane));
    }
}
