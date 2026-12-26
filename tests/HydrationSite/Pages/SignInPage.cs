using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that keeps a form with a rule beside what its prefetch loads, as a sign-in page does (#2922): a rule is a
/// delegate, which no wire carries. Once mounted the form refuses the empty field and takes one that is filled in.
/// </summary>
[Page("/sign-in")]
public sealed class SignInPage : StatefulComponent, IServerPrefetch
{
    private readonly FormController _form = new();
    private string _team = "";

    public SignInPage() => _form.Add("email", rules: [Rules.Required("Say who you are.")]);

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _team = "Core";
        return Task.CompletedTask;
    }

    protected override void OnMount()
    {
        var refused = !_form.Validate() && _form.Field("email")?.VisibleError is not null;
        _form.Set("email", "ada@example.com");
        if (!refused || !_form.Valid || !_form.Dirty)
            throw new InvalidOperationException($"The page's form refused the empty field: {refused}, and took the filled one: {_form.Valid}.");
        _form.Changed += () => SetState(() => { });
    }

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Text(_team, TypeRole.Heading),
        new FormInput(_form, "email", "Email"),
    ]);
}
