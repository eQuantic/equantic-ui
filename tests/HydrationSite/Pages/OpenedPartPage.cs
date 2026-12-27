using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that goes to a part of itself as it mounts, as a calendar that opens on today does (#3145). Reached by a link it
/// was drawn again for each time it went there, which it did again as it was drawn.
/// </summary>
[Page("/parts/opened")]
public sealed class OpenedPartPage : StatefulComponent
{
    private Navigator? _navigator;
    private string _mounted = "not yet";

    protected override void OnMount()
    {
        _navigator?.Go("#today");
        SetState(() => _mounted = "mounted");
    }

    public override VisualNode Build(ComponentContext context)
    {
        _navigator = Navigator.Of(context);
        return Column(children: [
            Text($"The opened page is {_mounted}"),
            Gap(1400),
            new Text("Today", TypeRole.Heading) { Bookmark = "today" },
            Gap(1400),
        ]);
    }
}
