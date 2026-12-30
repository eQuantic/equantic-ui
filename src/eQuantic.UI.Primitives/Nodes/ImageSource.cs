using System.Diagnostics.CodeAnalysis;

namespace eQuantic.UI.Primitives;

/// <summary>
/// Where a picture is, and the size its file states for it as it is displayed (#682): what an <see cref="Image"/>
/// lays its box out with before the file is read. A <c>string</c> converts to one that states no size, so a source
/// written as an address stays one. A picture under the app's web root comes with its size as a member of the
/// generated <c>Images</c> class.
/// </summary>
public sealed record ImageSource
{
    /// <param name="location">Where the picture is: an address, a path or a data URI.</param>
    /// <param name="width">The width the file states, in the picture's own pixels, 0 when not known.</param>
    /// <param name="height">The height the file states, 0 when not known.</param>
    /// <exception cref="ArgumentNullException">A null location.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A size below zero or not finite.</exception>
    /// <exception cref="ArgumentException">One size without the other.</exception>
    public ImageSource(string location, float width = 0, float height = 0)
    {
        ArgumentNullException.ThrowIfNull(location);
        if (!(width >= 0) || float.IsInfinity(width))
            throw new ArgumentOutOfRangeException(nameof(width), width,
                "A picture's size is zero or more, and finite; 0 is a size not known.");
        if (!(height >= 0) || float.IsInfinity(height))
            throw new ArgumentOutOfRangeException(nameof(height), height,
                "A picture's size is zero or more, and finite; 0 is a size not known.");
        if ((width > 0) != (height > 0))
            throw new ArgumentException(
                $"A picture's size is both numbers or neither: a width of {width} with a height of {height} is half of one.",
                width > 0 ? nameof(height) : nameof(width));
        Location = location;
        Width = width;
        Height = height;
    }

    /// <summary>Where the picture is, as the target reads it: an address on the web, a path or a data URI on Photon.</summary>
    public string Location { get; }

    /// <summary>The width the file states for its picture as it is displayed, 0 when not known.</summary>
    public float Width { get; }

    /// <summary>The height the file states for its picture as it is displayed, 0 when not known.</summary>
    public float Height { get; }

    /// <summary>Width over height, or 0 when the size is not known.</summary>
    public float Aspect => Height > 0 ? Width / Height : 0;

    /// <summary>A source that states no size; a null address is no source.</summary>
    [ConversionPassesThrough("The twin's Image normalizes the string it is handed through ImageSource.from, so a "
        + "source written as an address crosses as the string it is.")]
    [return: NotNullIfNotNull(nameof(location))]
    public static implicit operator ImageSource?(string? location) => location is null ? null : new ImageSource(location);
}
