namespace eQuantic.UI.Primitives;

/// <summary>The side or corner a <see cref="LinearGradient"/> runs toward, CSS's <c>to …</c> keywords: a
/// <see cref="GradientLine"/> converts from one. Append-only, as every enum of the vocabulary is.</summary>
public enum GradientDirection : byte
{
    ToRight = 0,
    ToBottom = 1,

    /// <summary>Top-left → bottom-right (CSS <c>to bottom right</c>): the diagonal every "tinted tile"
    /// uses.</summary>
    ToBottomRight = 2,

    /// <summary>Top-right → bottom-left (CSS <c>to bottom left</c>).</summary>
    ToBottomLeft = 3,

    /// <summary>Right → left (CSS <c>to left</c>).</summary>
    ToLeft = 4,

    /// <summary>Bottom → top (CSS <c>to top</c>).</summary>
    ToTop = 5,

    /// <summary>Bottom-left → top-right (CSS <c>to top right</c>).</summary>
    ToTopRight = 6,

    /// <summary>Bottom-right → top-left (CSS <c>to top left</c>).</summary>
    ToTopLeft = 7,
}
