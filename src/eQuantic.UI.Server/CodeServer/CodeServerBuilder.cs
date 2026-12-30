using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// What the app's server answers the code editors of its pages, configured in <c>AddUI(ui =&gt; ui.UseCodeServer(code =&gt; …))</c>:
/// what is served under which name, and to whom.
/// </summary>
public sealed class CodeServerBuilder
{
    /// <summary>The longest name an editor may ask for.</summary>
    internal const int LongestName = 128;

    private readonly Dictionary<string, ServedCodeName> _served = new(StringComparer.Ordinal);
    private readonly List<Action<CodeServerOptions>> _configurations = [];
    private readonly List<Action<IEndpointConventionBuilder>> _endpoints = [];

    internal CodeServerBuilder()
    {
    }

    /// <summary>
    /// Serves what <paramref name="open"/> answers as <paramref name="name"/>, which a page opens with the <c>ICodeServer</c> it
    /// takes in its constructor:
    /// <code>
    /// var project = new CSharpProject();
    /// code.Serve("pad", editor =&gt; project.Fork().File("Program.cs"), rule =&gt; rule.RequireAuthorization());
    /// </code>
    /// <para>
    /// It is called once for each editor that opens the name, and what it answers is asked through each of the engine's contracts it
    /// has: <c>ICodeCompletionProvider</c>, <c>ICodeHoverProvider</c>, <c>ICodeSignatureProvider</c>, <c>ICodeDefinitionProvider</c>,
    /// <c>ICodeReferenceProvider</c>, <c>ICodeSymbolProvider</c> and <c>ICodeFoldProvider</c>. The questions of one editor may reach
    /// it together, from any thread, as they do in the page. Once the editor is let go of, an <see cref="IAsyncDisposable"/> or an
    /// <see cref="IDisposable"/> is disposed.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentException">The name is served already, or the rule says neither who may ask nor that anyone
    /// may.</exception>
    public CodeServerBuilder Serve(string name, Func<CodeServerEditor, object> open, Action<CodeServerRule> rule)
    {
        ArgumentNullException.ThrowIfNull(open);
        return Serve(name, editor => ValueTask.FromResult(open(editor)), rule);
    }

    /// <inheritdoc cref="Serve(string, Func{CodeServerEditor, object}, Action{CodeServerRule})"/>
    public CodeServerBuilder Serve(string name, Func<CodeServerEditor, ValueTask<object>> open, Action<CodeServerRule> rule)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, LongestName, nameof(name));
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(rule);
        var configured = new CodeServerRule(name);
        rule(configured);
        configured.Requirement.EnsureItDecides("ask", nameof(rule));
        if (!_served.TryAdd(name, new ServedCodeName(open, configured)))
            throw new ArgumentException($"Code is served as '{name}' already: a name is one thing to every page.", nameof(name));
        return this;
    }

    /// <summary>Overrides the limits read from <c>Eq:CodeServer</c>.</summary>
    public CodeServerBuilder Configure(Action<CodeServerOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _configurations.Add(configure);
        return this;
    }

    /// <summary>Configures the endpoint as any of the app's own: <c>RequireRateLimiting</c>, <c>RequireCors</c> or anything else
    /// ASP.NET Core attaches to one. How much one person may ask is a rate limiter partitioned by the user.</summary>
    public CodeServerBuilder ConfigureEndpoints(Action<IEndpointConventionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _endpoints.Add(configure);
        return this;
    }

    /// <summary>What the app attaches to the endpoint, applied when it is mapped.</summary>
    internal IReadOnlyList<Action<IEndpointConventionBuilder>> EndpointConventions => _endpoints;

    internal void Register(IServiceCollection services)
    {
        services.AddOptions<CodeServerOptions>().BindConfiguration(CodeServerOptions.SectionName)
            .Configure(limits =>
            {
                foreach (var configure in _configurations) configure(limits);
            })
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CodeServerOptions>, CodeServerOptionsValidator>());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<CodeServerEditors>();
        // The names are read when the first question arrives, after every AddUI call's Serve.
        services.TryAddSingleton(provider => ActivatorUtilities.CreateInstance<CodeServerEndpoint>(provider,
            (IReadOnlyDictionary<string, ServedCodeName>)_served));
    }
}
