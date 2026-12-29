using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's colour roles, under Material's own names, as a <see cref="MaterialTheme"/> derives them: the
/// record the theme carries in its <see cref="IAppTheme.Values"/>, which a component reads with
/// <c>context.Theme.Value&lt;MaterialColorRoles&gt;()</c> where it needs a role the vocabulary does not name
/// (a snackbar's <see cref="InverseSurface"/>, a filled card's <see cref="SurfaceContainerHighest"/>).
/// <para>
/// Every role holds the token of the same name in Google's scheme, light and dark: for
/// <see cref="MaterialTheme.Instance"/>, the baseline scheme Google publishes, and for
/// <see cref="MaterialTheme.FromSeed"/>, the tone Google's tonal-spot scheme reads for the role from the seed's
/// palettes. The record holds only the roles the theme derives; it adds no role Google's scheme does not give,
/// and the SDK's own success, warning and info colours are not here, since Material names no such role.
/// </para>
/// </summary>
public sealed record MaterialColorRoles
{
    /// <summary>surface: the background of the screen and of most containers.</summary>
    public required ColorToken Surface { get; init; }

    /// <summary>on-surface: text and icons on any surface.</summary>
    public required ColorToken OnSurface { get; init; }

    /// <summary>surface-variant: a surface set apart from the one around it.</summary>
    public required ColorToken SurfaceVariant { get; init; }

    /// <summary>on-surface-variant: secondary text and icons on any surface.</summary>
    public required ColorToken OnSurfaceVariant { get; init; }

    /// <summary>outline: an important boundary, such as a text field's.</summary>
    public required ColorToken Outline { get; init; }

    /// <summary>outline-variant: a decorative boundary, such as a divider.</summary>
    public required ColorToken OutlineVariant { get; init; }

    /// <summary>inverse-surface: the contrast of the surface around it, what a snackbar and a plain tooltip
    /// are filled with.</summary>
    public required ColorToken InverseSurface { get; init; }

    /// <summary>inverse-on-surface: text and icons on <see cref="InverseSurface"/>.</summary>
    public required ColorToken InverseOnSurface { get; init; }

    /// <summary>surface-container-low: a container a step above the surface.</summary>
    public required ColorToken SurfaceContainerLow { get; init; }

    /// <summary>surface-container: a container two steps above the surface, what an unselected filled icon button is
    /// filled with.</summary>
    public required ColorToken SurfaceContainer { get; init; }

    /// <summary>surface-container-high: a container a step below the highest, the search bar's fill.</summary>
    public required ColorToken SurfaceContainerHigh { get; init; }

    /// <summary>surface-container-highest: the highest container, a filled card's fill.</summary>
    public required ColorToken SurfaceContainerHighest { get; init; }

    /// <summary>primary: the most prominent components, a filled button among them.</summary>
    public required ColorToken Primary { get; init; }

    /// <summary>on-primary: text and icons on <see cref="Primary"/>.</summary>
    public required ColorToken OnPrimary { get; init; }

    /// <summary>primary-container: a container that stands out less than <see cref="Primary"/>.</summary>
    public required ColorToken PrimaryContainer { get; init; }

    /// <summary>on-primary-container: text and icons on <see cref="PrimaryContainer"/>.</summary>
    public required ColorToken OnPrimaryContainer { get; init; }

    /// <summary>secondary: less prominent components, a filter chip among them.</summary>
    public required ColorToken Secondary { get; init; }

    /// <summary>on-secondary: text and icons on <see cref="Secondary"/>.</summary>
    public required ColorToken OnSecondary { get; init; }

    /// <summary>secondary-container: a container in the secondary colour.</summary>
    public required ColorToken SecondaryContainer { get; init; }

    /// <summary>on-secondary-container: text and icons on <see cref="SecondaryContainer"/>.</summary>
    public required ColorToken OnSecondaryContainer { get; init; }

    /// <summary>tertiary: contrasting accents that balance primary and secondary.</summary>
    public required ColorToken Tertiary { get; init; }

    /// <summary>on-tertiary: text and icons on <see cref="Tertiary"/>.</summary>
    public required ColorToken OnTertiary { get; init; }

    /// <summary>tertiary-container: a container in the tertiary colour.</summary>
    public required ColorToken TertiaryContainer { get; init; }

    /// <summary>on-tertiary-container: text and icons on <see cref="TertiaryContainer"/>.</summary>
    public required ColorToken OnTertiaryContainer { get; init; }

    /// <summary>error: an error, such as invalid input.</summary>
    public required ColorToken Error { get; init; }

    /// <summary>on-error: text and icons on <see cref="Error"/>.</summary>
    public required ColorToken OnError { get; init; }

    /// <summary>error-container: a container for an error message.</summary>
    public required ColorToken ErrorContainer { get; init; }

    /// <summary>on-error-container: text and icons on <see cref="ErrorContainer"/>.</summary>
    public required ColorToken OnErrorContainer { get; init; }
}
