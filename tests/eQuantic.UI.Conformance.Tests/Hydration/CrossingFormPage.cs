using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that prefetches and holds a form with no rules, as a search holds one (#2922).</summary>
[Page("/crossing-form")]
public sealed class CrossingFormPage : StatefulComponent, IServerPrefetch
{
    private readonly FormController _form = new();
    private string _team = "";

    public CrossingFormPage() => _form.Add("email", "ada@example.com");

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _team = "core";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        // A build runs more than once.
        if (_form.Field("later") is null) _form.Add("later", "x");
        var page = new Column();
        page.Add(new Text($"team {_team}", TypeRole.BodyM));
        page.Add(new Text($"fields {_form.Fields.Count} {_form.Field("email")?.Value ?? "none"}", TypeRole.BodyM));
        page.Add(new Text($"valid {_form.Validate()} {_form.Valid} {_form.Dirty}", TypeRole.BodyM));
        return page;
    }
}
