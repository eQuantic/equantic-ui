using eQuantic.UI.Primitives;
using HydrationSite.Sections;

namespace HydrationSite.Pages;

/// <summary>
/// The chapters of <see cref="ChaptersPage"/> beside a side bar pinned as tall as the window (#3347). It is over none of
/// them, and was taken for a header: a page opened at a chapter kept a window of room above it, and stayed at its start.
/// </summary>
[Page("/chapters/beside")]
public sealed class ChaptersBesidePage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Row(width: SizeValue.Fill, cross: CrossAlign.Stretch, children: [
            Box(new BoxStyle { Width = 200 },
                Pinned(Column(width: SizeValue.Fill, height: SizeValue.WindowMinus(0), children: [Text("Contents", TypeRole.Label)]))),
            Flexible(new Chapters()),
        ]);
}
