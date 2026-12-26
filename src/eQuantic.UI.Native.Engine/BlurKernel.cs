namespace eQuantic.UI.Native.Engine;

/// <summary>
/// How the dual-Kawase pyramid (<see cref="Blur"/>) is walked: how many times it halves, and how far from its centre each
/// pass reads, in half texels of the target it draws, along each axis. No level draws in place, with two passes at the
/// source's own size. The shader reads the reach from its uniforms, so every kernel runs the same two entry points.
/// </summary>
/// <param name="Levels">How many times the source is halved, and doubled back; 0 draws in place.</param>
/// <param name="ReachX">How far a pass reads across; 1 is the pattern as it was published.</param>
/// <param name="ReachY">How far a pass reads down.</param>
public readonly record struct BlurKernel(int Levels, float ReachX, float ReachY)
{
    /// <summary>The deepest pyramid: a two hundred and fifty-sixth of the source, some 375 pixels of deviation.</summary>
    public const int MostLevels = 8;

    // The furthest a pass reads before its taps stand apart as steps. Past three pixels of deviation the pair a radius
    // gets is within 1.6 % of a Gaussian's edge, and one more level takes over where the reach would pass this (#2914).
    private const float Furthest = 2.6f;
    private const float FurthestInPlace = 2f;

    /// <summary>The largest deviation the pyramid draws, in pixels. A larger one is drawn as this.</summary>
    public static float LargestDeviation { get; } = DeviationOf(MostLevels, Furthest);

    /// <summary>The kernel of a backdrop: the depth its radius picks, at the published reach (<see cref="Blur.Levels"/>).</summary>
    public static BlurKernel Backdrop(float radius) => new(Blur.Levels(radius), 1, 1);

    /// <summary>
    /// The kernel whose standard deviation is <paramref name="deviationX"/> pixels across and
    /// <paramref name="deviationY"/> down, as CSS states a <c>blur()</c>. The depth is the larger one's, and one much
    /// smaller than it, under a scale more than half as large again on one axis, is as small as that depth draws.
    /// </summary>
    public static BlurKernel Gaussian(float deviationX, float deviationY)
    {
        var larger = MathF.Max(deviationX, deviationY);
        var levels = 0;
        while (levels < MostLevels && larger > DeviationOf(levels, FurthestOf(levels))) levels++;
        return new BlurKernel(levels, ReachFor(levels, deviationX), ReachFor(levels, deviationY));
    }

    private static float FurthestOf(int levels) => levels == 0 ? FurthestInPlace : Furthest;

    /// <summary>The reach that gives a depth this deviation. The deviation grows with the reach, so halving finds it.</summary>
    private static float ReachFor(int levels, float deviation)
    {
        var (near, far) = (0f, FurthestOf(levels));
        for (var i = 0; i < 20; i++)
        {
            var middle = (near + far) / 2;
            if (DeviationOf(levels, middle) < deviation) near = middle;
            else far = middle;
        }
        return far;
    }

    /// <summary>
    /// The deviation of a whole walk, in the source's pixels: variances add up, and each level's is the same number of its
    /// own texels, four times the last one's in the source's. A pass's variance is its taps' about its centre, and what the
    /// linear sampler adds to each: <c>f(1 - f)</c> for a tap a fraction <c>f</c> between two texels.
    /// </summary>
    private static float DeviationOf(int levels, float reach)
    {
        if (levels == 0) return MathF.Sqrt(2 * Up(reach / 2, 0));
        // Half the weight is at the centre, on the border of two texels, and the other half a reach away from it.
        var down = 0.125f + (reach * reach + Sampled(0.5f + reach)) / 2;
        // The source of a doubling is twice as coarse, and a centre is a quarter of its texel off one of its centres.
        var up = 4 * Up(reach / 4, 0.25f);
        return MathF.Sqrt((down + up) * ((1 << (2 * levels)) - 1) / 3);
    }

    /// <summary>The variance along one axis of the eight taps of <c>blur_up</c>, <paramref name="half"/> texels of its
    /// source apart, about a centre <paramref name="at"/> from a texel's.</summary>
    private static float Up(float half, float at) =>
        (Tap(2 * half, at) + Tap(-2 * half, at) + 4 * Tap(half, at) + 4 * Tap(-half, at) + 2 * Tap(0, at)) / 12;

    private static float Tap(float offset, float at) => offset * offset + Sampled(at + offset);

    private static float Sampled(float at)
    {
        var fraction = at - MathF.Floor(at);
        return fraction * (1 - fraction);
    }
}
