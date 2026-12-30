using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server;

/// <summary>
/// Who may ask for something an app opens to its pages by name, a topic of the server's events or a name of its code server: anyone,
/// the users an ASP.NET Core authorization policy accepts, or the requests a delegate accepts. A policy and a delegate may be combined,
/// and then both must accept. The rules an app writes, <see cref="ServerTopicRule"/> and <see cref="CodeServerRule"/>, are the two ways
/// to say it.
/// </summary>
/// <typeparam name="TContext">What is asked for, as one request meets it: the resource of a policy's handlers, and what a delegate
/// reads.</typeparam>
/// <param name="subject">What the rule is of, as a message names it: "topic template 'prices'".</param>
internal sealed class AccessRequirement<TContext>(string subject)
{
    private readonly List<string> _policies = [];
    private readonly List<Func<TContext, ValueTask<bool>>> _delegates = [];
    private bool _isAnonymous;
    private bool _requiresAuthenticatedUser;

    public void AllowAnonymous() => _isAnonymous = true;

    public void RequireAuthorization(string[] policies)
    {
        if (policies.Length == 0) _requiresAuthenticatedUser = true;
        foreach (var policy in policies)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(policy, nameof(policies));
            _policies.Add(policy);
        }
    }

    public void Authorize(Func<TContext, ValueTask<bool>> authorize)
    {
        ArgumentNullException.ThrowIfNull(authorize);
        _delegates.Add(authorize);
    }

    /// <summary>Refuses a rule that says nothing, and one that opens to anyone and requires something too. <paramref name="doing"/> is
    /// what a request would do: "subscribe".</summary>
    public void EnsureItDecides(string doing, string parameter)
    {
        var requires = _requiresAuthenticatedUser || _policies.Count > 0 || _delegates.Count > 0;
        if (!_isAnonymous && !requires)
            throw new ArgumentException(
                $"The rule for the {subject} says no one may {doing} and no one may not: "
                + "call AllowAnonymous(), RequireAuthorization(…) or Authorize(…).", parameter);
        if (_isAnonymous && requires)
            throw new ArgumentException(
                $"The rule for the {subject} allows anyone and also requires something: choose one.", parameter);
    }

    /// <summary>Whether the request may have <paramref name="context"/>.</summary>
    public async ValueTask<bool> AllowsAsync(TContext context, HttpContext http)
    {
        if (_isAnonymous) return true;

        if (_requiresAuthenticatedUser || _policies.Count > 0)
        {
            // As ASP.NET Core's authorization middleware evaluates an endpoint's: the policies combined,
            // their authentication schemes authenticated (the request's principal becomes the one they
            // answer), then their requirements, with the context as the resource. Evaluating the
            // requirements alone against the request's principal let the default scheme's user meet
            // a policy restricted to another scheme, a bearer token's for one (#647). No authorization
            // registered means no policy can be met: refused, not waved through.
            var provider = http.RequestServices.GetService<IAuthorizationPolicyProvider>();
            var evaluator = http.RequestServices.GetService<IPolicyEvaluator>();
            if (provider is null || evaluator is null) return false;
            var policy = await PolicyOf(provider);
            var authenticated = await evaluator.AuthenticateAsync(policy, http);
            if (!(await evaluator.AuthorizeAsync(policy, authenticated, http, context)).Succeeded) return false;
        }

        foreach (var authorize in _delegates)
        {
            if (!await authorize(context)) return false;
        }
        return true;
    }

    /// <summary>The policies as one, the app's default policy standing for a rule that asks only
    /// for a signed-in user, as <c>RequireAuthorization()</c> on an endpoint does.</summary>
    private async Task<AuthorizationPolicy> PolicyOf(IAuthorizationPolicyProvider provider)
    {
        var combined = new AuthorizationPolicyBuilder();
        if (_requiresAuthenticatedUser) combined.Combine(await provider.GetDefaultPolicyAsync());
        foreach (var name in _policies)
        {
            combined.Combine(await provider.GetPolicyAsync(name)
                             ?? throw new InvalidOperationException(
                                 $"The {subject} requires the authorization policy '{name}', and the app registers none of that name."));
        }
        return combined.Build();
    }
}
