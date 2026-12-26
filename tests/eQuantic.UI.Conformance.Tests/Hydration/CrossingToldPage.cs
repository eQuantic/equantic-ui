using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object whose text a method that takes an <c>object</c> asks (#2922).</summary>
[Page("/crossing-told")]
public sealed class CrossingToldPage : StatefulComponent, IServerPrefetch
{
    private CrossingTold _told = new();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _told = new CrossingTold { Owner = "ada" };
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text(string.Format("format {0}", _told), TypeRole.BodyM));
        page.Add(new Text(string.Concat("concat ", _told), TypeRole.BodyM));
        page.Add(new Text(new StringBuilder("built ").Append(_told).ToString(), TypeRole.BodyM));
        return page;
    }
}
