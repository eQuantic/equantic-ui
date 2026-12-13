using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What the element tree answers of the theme over a position (#2300), as Flutter's <c>Theme.of(context)</c> is
/// answered by the element tree: read where no walk stands to carry it, for a layer laid out and painted on its
/// own and for a field the host measures between frames, so each is set in the faces of the section it stands in.
/// </summary>
public static class ElementThemes
{
    /// <summary>The theme of the nearest <see cref="Theme"/> above <paramref name="position"/>, or null when none
    /// is and the host's theme is the one in effect.</summary>
    /// <param name="position">The element a node stands at.</param>
    public static IAppTheme? ThemeAbove(this Element position)
    {
        for (var above = position.Parent; above is not null; above = above.Parent)
            if (above.Configuration is Theme theme) return theme.Value;
        return null;
    }
}
