namespace eQuantic.UI.Build;

/// <summary>What a picture's header answered: the size the file states, as it is displayed, or why it states none.</summary>
public readonly record struct ImageRead(float Width, float Height, string? Refusal)
{
    /// <summary>A size read. A side that is zero or less, or not finite, is no size.</summary>
    public static ImageRead Of(float width, float height) =>
        width > 0 && height > 0 && float.IsFinite(width) && float.IsFinite(height)
            ? new ImageRead(width, height, null)
            : Refused("it states a size of zero");

    /// <summary>No size, and why.</summary>
    public static ImageRead Refused(string why) => new(0, 0, why);
}
