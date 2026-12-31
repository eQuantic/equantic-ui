namespace eQuantic.UI.Build;

/// <summary>What a picture's header answered: the size the file states, as it is displayed, or why it states none.</summary>
public readonly record struct ImageRead(float Width, float Height, string? Refusal)
{
    /// <summary>The smallest side the catalog writes: a smaller one reads as 0 there, which the source refuses.</summary>
    private const float Smallest = 0.0001f;

    /// <summary>The largest side, 2^32, past the largest any format's header states in whole pixels.</summary>
    private const float Largest = 4294967296f;

    /// <summary>A size read. A side below <c>0.0001</c>, above 2^32 or not a number is no size.</summary>
    public static ImageRead Of(float width, float height) =>
        Holds(width) && Holds(height)
            ? new ImageRead(width, height, null)
            : Refused("it states a side below 0.0001 or above 4294967296");

    private static bool Holds(float side) => side >= Smallest && side <= Largest;

    /// <summary>No size, and why.</summary>
    public static ImageRead Refused(string why) => new(0, 0, why);
}
