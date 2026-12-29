using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// Panels whose picture flies to the screen of the one that is opened, and back (#1561): the same <see cref="Tilework"/>
/// the web dashboard serves at <c>/gallery</c>, one file compiled into both samples. There a panel is a page of its own.
/// Here opening one is a change of state, and a Hero knows no difference.
/// </summary>
public static partial class Gallery
{
    private static VisualNode TileworkSection(IAppTheme theme)
    {
        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "Open a panel and its picture flies to where the panel's own screen shows it, on an arc, one picture fading "
            + "into the other. Two Heroes that share a tag, and neither screen knows the other."));
        column.Add(new TileworkGallery());
        return Section(theme, "Shared elements", column);
    }
}
