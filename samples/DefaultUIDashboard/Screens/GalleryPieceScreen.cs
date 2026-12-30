using System.Globalization;
using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>One panel of the gallery on a page of its own (#1561), which its picture flies to from the wall. An id the wall
/// has no panel for answers 404.</summary>
[Page("/gallery/{id:int}", Title = "Gallery — eQuantic Console")]
public sealed class GalleryPieceScreen : StatelessComponent, IServerPrefetch, IHandleStatus
{
    private int _id;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _id = int.Parse(services.GetRequiredService<RouteValues>().Param("id")!, CultureInfo.InvariantCulture);
        return Task.CompletedTask;
    }

    public int StatusCode => Tilework.Find(_id) is null ? 404 : 200;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var piece = Tilework.Find(_id);
        return Column(gap: Space.S5, cross: CrossAlign.Start, children: [
            Link("/gallery", Text("Back to the gallery", TypeRole.Label, theme.TextPrimary)),
            piece is null
                ? Text($"The gallery has no panel {_id}.", TypeRole.BodyM, theme.TextSecondary)
                : Tilework.Detail(theme, piece),
        ]);
    }
}
