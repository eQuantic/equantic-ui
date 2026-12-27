namespace eQuantic.UI.Primitives;

/// <summary>
/// A <see cref="Brush"/> of repeating artwork (#1937): <see cref="GridPattern"/>,
/// <see cref="DrawingPattern"/> and <see cref="ImagePattern"/>. Flutter's <c>DecorationImage</c> on a
/// <c>BoxDecoration</c>, with everything the CSS backgrounds model adds to it: repetition per axis, a
/// placing area (the padding area by default, as CSS places a background image), a clip area and an
/// attachment.
/// </summary>
public abstract record Pattern : Brush
{
    private protected Pattern() => Area = BoxArea.Padding;

    /// <summary>What the pattern is placed against: its box (the default), or the window.</summary>
    public TileAttachment Attachment { get; init; }
}
