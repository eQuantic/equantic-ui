using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's type scale under Material's own names, its fifteen roles from Compose Material 3's
/// <c>TypeScaleTokens</c> at version 41.1.19: the record <see cref="MaterialTheme"/> carries in its
/// <see cref="IAppTheme.Values"/>, which a component reads with
/// <c>context.Theme.Value&lt;MaterialTypeScale&gt;()</c> where it needs a role the vocabulary does not name
/// (a large button's <see cref="HeadlineSmall"/>). The vocabulary's roles of <see cref="MaterialTheme"/> read this record,
/// so no number of the scale is written twice.
/// <para>
/// Every role grows by the platform's curve (<see cref="TypeScaling.Platform"/>).
/// </para>
/// </summary>
public sealed record MaterialTypeScale
{
    /// <summary>display-large: 57 on 64.</summary>
    public required TypeStyle DisplayLarge { get; init; }

    /// <summary>display-medium: 45 on 52.</summary>
    public required TypeStyle DisplayMedium { get; init; }

    /// <summary>display-small: 36 on 44.</summary>
    public required TypeStyle DisplaySmall { get; init; }

    /// <summary>headline-large: 32 on 40.</summary>
    public required TypeStyle HeadlineLarge { get; init; }

    /// <summary>headline-medium: 28 on 36.</summary>
    public required TypeStyle HeadlineMedium { get; init; }

    /// <summary>headline-small: 24 on 32.</summary>
    public required TypeStyle HeadlineSmall { get; init; }

    /// <summary>title-large: 22 on 28.</summary>
    public required TypeStyle TitleLarge { get; init; }

    /// <summary>title-medium: 16 on 24, medium weight.</summary>
    public required TypeStyle TitleMedium { get; init; }

    /// <summary>title-small: 14 on 20, medium weight.</summary>
    public required TypeStyle TitleSmall { get; init; }

    /// <summary>body-large: 16 on 24.</summary>
    public required TypeStyle BodyLarge { get; init; }

    /// <summary>body-medium: 14 on 20.</summary>
    public required TypeStyle BodyMedium { get; init; }

    /// <summary>body-small: 12 on 16.</summary>
    public required TypeStyle BodySmall { get; init; }

    /// <summary>label-large: 14 on 20, medium weight.</summary>
    public required TypeStyle LabelLarge { get; init; }

    /// <summary>label-medium: 12 on 16, medium weight.</summary>
    public required TypeStyle LabelMedium { get; init; }

    /// <summary>label-small: 11 on 16, medium weight.</summary>
    public required TypeStyle LabelSmall { get; init; }
}
