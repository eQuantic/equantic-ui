using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A frame the browser draws otherwise than the server: the prefetch keeps the address it chose where nothing
/// crosses to the browser, so the server frames one address and the browser another.
/// </summary>
[Page("/frame/drifted")]
public sealed class DriftedFramePage : StatelessComponent, IServerPrefetch
{
    private static string _address = "/framed";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _address = "/framed?drawn=server";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        new WebFrame(WebContent.Url(_address), "This site's page") { Height = SizeValue.Fixed(120) };
}
