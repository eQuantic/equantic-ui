using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// A box measured where it stands in a scroll view (#2067): the same <see cref="TrailLog"/> the web dashboard serves at
/// <c>/trail-log</c>, one file compiled into both samples.
/// </summary>
public static partial class Gallery
{
    private static VisualNode TrailLogSection(IAppTheme theme)
    {
        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "Open the note and the sightings make room for it. Nobody says how tall it is: the scroll view measures it, "
            + "and builds only the sightings in view from where it ends."));
        column.Add(new TrailLog());
        return Section(theme, "Trail log", column);
    }
}
