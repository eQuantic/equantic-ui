using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// A grid that is a sliver of a scroll view (#2066): the same <see cref="SpecimenWall"/> the web dashboard serves at
/// <c>/specimen-wall</c>, one file compiled into both samples.
/// </summary>
public static partial class Gallery
{
    private static VisualNode SpecimenWallSection(IAppTheme theme)
    {
        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "Scroll the list into the wall, and widen the window: the wall counts its columns from the width it has, and "
            + "builds only the rows in view, six hundred plates or not."));
        column.Add(new SpecimenWall());
        return Section(theme, "Specimen wall", column);
    }
}
