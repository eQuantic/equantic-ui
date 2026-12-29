namespace eQuantic.UI.Server;

/// <summary>
/// Who may subscribe to the topics one template matches: anyone, the users an ASP.NET Core
/// authorization policy accepts, or the requests a delegate accepts. A policy and a delegate may be
/// combined, and then both must accept. A rule that says nothing refuses to be configured.
/// </summary>
public sealed class ServerTopicRule
{
    internal ServerTopicRule(string template)
    {
        Template = template;
        Requirement = new AccessRequirement<ServerTopicContext>($"topic template '{template}'");
    }

    /// <summary>The template, in ASP.NET Core's route syntax.</summary>
    public string Template { get; }

    internal AccessRequirement<ServerTopicContext> Requirement { get; }

    /// <summary>Anyone may subscribe, signed in or not.</summary>
    public ServerTopicRule AllowAnonymous()
    {
        Requirement.AllowAnonymous();
        return this;
    }

    /// <summary>
    /// The user must satisfy every named policy, evaluated as ASP.NET Core's authorization middleware
    /// evaluates an endpoint's: the policies' authentication schemes authenticated, then their
    /// requirements, with the topic (<see cref="ServerTopicContext"/>) as the resource, so a policy's
    /// handlers read the template's values. With no name, the app's default policy, a signed-in user
    /// unless the app changed it.
    /// </summary>
    public ServerTopicRule RequireAuthorization(params string[] policies)
    {
        Requirement.RequireAuthorization(policies);
        return this;
    }

    /// <summary>The delegate must accept the request: it reads the template's values and the
    /// <see cref="ServerTopicContext.HttpContext"/>.</summary>
    public ServerTopicRule Authorize(Func<ServerTopicContext, ValueTask<bool>> authorize)
    {
        Requirement.Authorize(authorize);
        return this;
    }

    /// <summary>The delegate must accept the request: it reads the template's values and the
    /// <see cref="ServerTopicContext.HttpContext"/>.</summary>
    public ServerTopicRule Authorize(Func<ServerTopicContext, bool> authorize)
    {
        ArgumentNullException.ThrowIfNull(authorize);
        Requirement.Authorize(context => ValueTask.FromResult(authorize(context)));
        return this;
    }
}
