using eQuantic.UI.Primitives;
using HydrationSite.Sections;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose switch shows the mode it is drawn in (#2613). Nobody chose one, so the page follows the person's
/// system, which the server cannot know: it draws the switch light, a browser on a dark system hydrates it as the
/// server drew it, and the switch then says dark, as the colors around it do.
/// </summary>
[Page("/mode")]
public sealed class ModePage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [Text("The mode", TypeRole.Heading), ModeSwitch()]);
}
