namespace eQuantic.UI.Server;

/// <summary>
/// Who may ask a name of the code server: anyone, the users an ASP.NET Core authorization policy accepts, or the requests a delegate
/// accepts. A policy and a delegate may be combined, and then both must accept. It is decided at each question, and a rule that says
/// nothing refuses to be configured.
/// </summary>
public sealed class CodeServerRule
{
    internal CodeServerRule(string name) => Requirement = new AccessRequirement<CodeServerEditor>($"code served as '{name}'");

    internal AccessRequirement<CodeServerEditor> Requirement { get; }

    /// <summary>Anyone may ask, signed in or not.</summary>
    public CodeServerRule AllowAnonymous()
    {
        Requirement.AllowAnonymous();
        return this;
    }

    /// <summary>The user must satisfy every named policy, evaluated as ASP.NET Core's authorization middleware evaluates an endpoint's,
    /// with the editor (<see cref="CodeServerEditor"/>) as the resource. With no name, the app's default policy, a signed-in user
    /// unless the app changed it.</summary>
    public CodeServerRule RequireAuthorization(params string[] policies)
    {
        Requirement.RequireAuthorization(policies);
        return this;
    }

    /// <summary>The delegate must accept the request: it reads the path and the <see cref="CodeServerEditor.HttpContext"/>.</summary>
    public CodeServerRule Authorize(Func<CodeServerEditor, ValueTask<bool>> authorize)
    {
        Requirement.Authorize(authorize);
        return this;
    }

    /// <summary>The delegate must accept the request: it reads the path and the <see cref="CodeServerEditor.HttpContext"/>.</summary>
    public CodeServerRule Authorize(Func<CodeServerEditor, bool> authorize)
    {
        ArgumentNullException.ThrowIfNull(authorize);
        Requirement.Authorize(editor => ValueTask.FromResult(authorize(editor)));
        return this;
    }
}
