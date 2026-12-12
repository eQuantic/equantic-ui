using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// A bar that collapses into a pinned toolbar, and sections whose headers pin under it (#1558): the same
/// <see cref="FieldGuide"/> the web dashboard serves at <c>/field-guide</c>, one file compiled into both samples.
/// </summary>
public static partial class Gallery
{
    private static VisualNode FieldGuideSection(IAppTheme theme)
    {
        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "Scroll the guide: the cover fades and the title shrinks into the toolbar, which stays at the top, and each "
            + "family's header stays under it until the next family pushes it off. Slivers in a scroll view, written once."));
        column.Add(new FieldGuide());
        return Section(theme, "Field guide", column);
    }
}
