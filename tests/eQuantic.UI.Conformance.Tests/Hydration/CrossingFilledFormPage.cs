using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A form its page makes from what the prefetch loaded, as an edit page does (#2922).</summary>
[Page("/crossing-filled-form")]
public sealed class CrossingFilledFormPage : StatefulComponent, IServerPrefetch
{
    private string? _email;
    private FormController? _form;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _email = "grace@example.com";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        // The server builds the page once before its data is there.
        if (_email is null) return new Column();
        _form ??= FormOf(_email);
        var page = new Column();
        page.Add(new Text($"email {_form.Field("email")?.Value ?? "none"} {_form.Dirty}", TypeRole.BodyM));
        return page;
    }

    private static FormController FormOf(string email)
    {
        var form = new FormController();
        form.Add("email", email);
        return form;
    }
}
