namespace eQuantic.UI.Primitives;

/// <summary>
/// The person's text size as their platform states it: the factor the platform's body text grows by,
/// 1 at its default, and the size the platform itself sets a text of a given size at it
/// (<see cref="SizeOf"/>). Flutter replaced a <c>double</c> with a function for the same reason
/// (<c>MediaQueryData.textScaler</c>): Android 14 stopped scaling type by one number, and 14 scaled
/// pixels become 18.8 at a font scale of 1.3 where 45 stay 45.
/// <para>
/// It stands wherever a number once did: <see cref="SystemSettings.TypeScale"/>,
/// <see cref="ComponentContext.TypeScale"/>, the text services' measure and rasterize, the raster
/// cache's key and <see cref="TypeStyle.ScaledSize(TypeScale)"/>. Every call keeps its shape and no
/// site can forget the platform's function, because the function is inside the value it already passes.
/// </para>
/// <para>
/// A class with no public constructor, so no <c>default</c> holds a factor of 0 and a shell states
/// <see cref="Proportional"/> or <see cref="OfPlatform"/> by name. A record, so that two reads at the
/// same text size are equal: a shell keeps its function in a field and builds the value from it, and
/// the host does not want a frame for a read that changed nothing.
/// </para>
/// </summary>
public sealed record TypeScale
{
    private readonly Func<float, float>? _size;

    private TypeScale(float factor, Func<float, float>? size)
    {
        Factor = float.IsFinite(factor) && factor > 0f
            ? factor
            : throw new ArgumentOutOfRangeException(nameof(factor), factor, "The type scale must be a finite number above 0.");
        _size = size;
    }

    /// <summary>The platform's default text size: a factor of 1, and every size as it is.</summary>
    public static TypeScale None { get; } = new(1f, null);

    /// <summary>
    /// A text size the platform states as a factor and nothing else: every size grows by it. What
    /// Windows and macOS hand, whose systems give a custom renderer no function, and what the web
    /// answers, since <c>rem</c> is linear.
    /// </summary>
    /// <param name="factor">A finite number above 0.</param>
    public static TypeScale Proportional(float factor) => new(factor, null);

    /// <summary>
    /// A text size the platform answers by a function of its own: Android's converter, which sets 14
    /// scaled pixels at 18.8 and 45 at 45 on one font scale, and <c>UIFontMetrics</c>. A shell keeps
    /// the function in a field and builds the value from it, so two reads at the same text size are equal.
    /// </summary>
    /// <param name="factor">The factor the platform's body text grows by, a finite number above 0.</param>
    /// <param name="size">The size, in dp, the platform sets a text of that many dp at the person's text size.</param>
    public static TypeScale OfPlatform(float factor, Func<float, float> size)
    {
        ArgumentNullException.ThrowIfNull(size);
        return new TypeScale(factor, size);
    }

    /// <summary>The factor the platform's body text grows by at the person's text size, 1 at its default.</summary>
    public float Factor { get; }

    /// <summary>The size, in dp, the platform sets a text of <paramref name="size"/> dp at: its own
    /// function where it has one, and <paramref name="size"/> times <see cref="Factor"/> where it has not.</summary>
    public float SizeOf(float size) => _size is { } platform ? platform(size) : size * Factor;
}
