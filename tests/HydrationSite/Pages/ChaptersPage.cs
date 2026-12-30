using eQuantic.UI.Primitives;
using HydrationSite.Sections;

namespace HydrationSite.Pages;

/// <summary>
/// A page a link reaches in the middle, under chrome that stays: a pinned bar, then chapters taller than most windows, each
/// a bookmark. Three defects of the site shared its shape (#100, #115, #237): the chapter a link names came to rest behind
/// the bar, or the page never moved. <c>tests/e2e/tests/bookmark-landing.spec.ts</c> reads where each chapter stops.
/// </summary>
[Page("/chapters")]
public sealed class ChaptersPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) => new Chapters();
}
