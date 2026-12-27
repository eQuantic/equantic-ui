using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The same with a rule, as the sign-in page holds one: a rule is a delegate, which no wire carries (#2922).</summary>
[Page("/crossing-ruled-form")]
public sealed class CrossingRuledFormPage : StatefulComponent, IServerPrefetch
{
    private readonly FormController _form = new();
    private string _team = "";

    public CrossingRuledFormPage() => _form.Add("email", rules: [Rules.Required("Say who you are.")]);

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _team = "core";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"team {_team}", TypeRole.BodyM));
        page.Add(new Text($"fields {_form.Fields.Count} {_form.Field("email")?.Value ?? "none"}", TypeRole.BodyM));
        page.Add(new Text($"valid {_form.Validate()} {_form.Field("email")?.VisibleError}", TypeRole.BodyM));
        return page;
    }
}
