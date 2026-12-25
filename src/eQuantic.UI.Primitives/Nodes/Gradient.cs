namespace eQuantic.UI.Primitives;

/// <summary>
/// A <see cref="Brush"/> whose colour changes along a line of stops: <see cref="LinearGradient"/> and
/// <see cref="RadialGradient"/>.
/// <para>
/// ONE OR MORE <see cref="GradientStop"/>s, any number, resolved as CSS Images 4 resolves color stops:
/// <see cref="Resolved"/> is the list every target draws. Between two stops the colours mix in sRGB with each
/// weighted by its own alpha, CSS's and Flutter's rule. Before the first stop and after the last the gradient
/// holds that stop's colour, and two stops at one offset are a hard step.
/// </para>
/// <para>
/// Every offset is finite and at most <see cref="OpacityGradient.MaxMagnitude"/> either way, the bound a
/// mask's stops hold, for the same reason.
/// </para>
/// </summary>
public abstract record Gradient : Brush
{
    private GradientStop[] _stops = [];
    private GradientStop[] _resolved = [];

    private protected Gradient(IReadOnlyList<GradientStop> stops) => Take(stops);

    /// <summary>The stops as they were written, in order.</summary>
    public IReadOnlyList<GradientStop> Stops
    {
        get => _stops;
        private protected init => Take(value);
    }

    /// <summary>
    /// The stops after CSS's fix-up, the one list both targets draw, each with its offset: a first stop with no
    /// offset stands at 0 and a last one at 1, a stop whose offset is below an earlier one's moves up to the
    /// largest earlier offset, and a run of stops with none is spaced evenly between the stops around it.
    /// </summary>
    public IReadOnlyList<GradientStop> Resolved => _resolved;

    /// <inheritdoc/>
    public override IReadOnlyList<ColorToken> Colors => [.. _stops.Select(stop => stop.Color)];

    /// <summary>
    /// The colour at a position <paramref name="t"/> along the gradient, over <see cref="Resolved"/>, in
    /// <paramref name="mode"/> at <paramref name="contrast"/>. A position that is not a number is past the end.
    /// <para>
    /// The normative answer of the mix. The web writes CSS and leaves the browser to compute it.
    /// </para>
    /// </summary>
    [ServerOnly]
    public Color ColorAt(float t, ThemeMode mode, ContrastLevel contrast)
    {
        var stops = _resolved;
        if (float.IsNaN(t)) return stops[^1].Color.Resolve(mode, contrast);
        // The last stop at or before t: the later of a pair sharing an offset, which is the hard step.
        var at = -1;
        for (var i = 0; i < stops.Length && stops[i].Offset!.Value <= t; i++) at = i;
        if (at < 0) return stops[0].Color.Resolve(mode, contrast);
        if (at == stops.Length - 1) return stops[^1].Color.Resolve(mode, contrast);
        var from = stops[at];
        var to = stops[at + 1];
        var span = to.Offset!.Value - from.Offset!.Value;
        return Mixed(from.Color.Resolve(mode, contrast), to.Color.Resolve(mode, contrast), (t - from.Offset.Value) / span);
    }

    /// <summary>
    /// The stops a target that can only mix straight lines between colours draws to show
    /// <see cref="ColorAt"/> in <paramref name="mode"/> at <paramref name="contrast"/>: Photon's table, an
    /// email's function and the web's image of a line between two points. The mix in sRGB between stops is
    /// one such a target draws, so these are <see cref="Resolved"/>.
    /// </summary>
    [ServerOnly]
    public IReadOnlyList<GradientStop> Sampled(ThemeMode mode, ContrastLevel contrast) => _resolved;

    /// <summary>Two gradients of one kind are equal when their stops are, in order, and so is the rest of
    /// them: a list compares by what it holds, where a record's own equality would compare the reference.</summary>
    public virtual bool Equals(Gradient? other) =>
        base.Equals(other) && _stops.AsSpan().SequenceEqual(other!._stops);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        foreach (var stop in _stops) hash.Add(stop);
        return hash.ToHashCode();
    }

    private protected override Brush Repaint(IReadOnlyList<ColorToken> colors) =>
        this with { Stops = [.. _stops.Select((stop, i) => stop with { Color = colors[i] })] };

    /// <summary>Premultiplied: each colour weighs by its own alpha, so a fade to transparent keeps its hue.</summary>
    private static Color Mixed(Color from, Color to, float t)
    {
        var fromAlpha = from.A / 255f;
        var toAlpha = to.A / 255f;
        var alpha = fromAlpha + (toAlpha - fromAlpha) * t;
        var byteAlpha = (byte)MathF.Round(from.A + (to.A - from.A) * t);
        if (alpha <= 0) return new Color(0, 0, 0, byteAlpha);
        byte Channel(byte a, byte b) =>
            (byte)Math.Clamp(MathF.Round((a * fromAlpha + (b * toAlpha - a * fromAlpha) * t) / alpha), 0f, 255f);
        return new Color(Channel(from.R, to.R), Channel(from.G, to.G), Channel(from.B, to.B), byteAlpha);
    }

    private void Take(IReadOnlyList<GradientStop> stops)
    {
        ArgumentNullException.ThrowIfNull(stops);
        GradientStop[] taken = [.. stops];
        if (taken.Length == 0)
            throw new ArgumentOutOfRangeException(nameof(stops), stops,
                "A gradient needs at least one stop: with none there is no colour to give any point.");
        foreach (var stop in taken)
            if (stop.Offset is { } offset && !OpacityGradient.Holds(offset))
                throw new ArgumentOutOfRangeException(nameof(stops), offset,
                    "A gradient's stop sits at a finite offset along the gradient, at most a million either way.");
        _stops = taken;
        _resolved = Fixup(taken);
    }

    /// <summary>CSS Images 4's fix-up: the ends first, then nothing before what came earlier, then the runs
    /// with no offset spread between the placed stops around them.</summary>
    private static GradientStop[] Fixup(GradientStop[] stops)
    {
        var offsets = new float?[stops.Length];
        for (var i = 0; i < stops.Length; i++) offsets[i] = stops[i].Offset;
        offsets[0] ??= 0;
        offsets[^1] ??= 1;

        var floor = float.NegativeInfinity;
        for (var i = 0; i < offsets.Length; i++)
        {
            if (offsets[i] is not { } offset) continue;
            floor = MathF.Max(floor, offset);
            offsets[i] = floor;
        }

        var placed = 0;
        for (var i = 1; i < offsets.Length; i++)
        {
            if (offsets[i] is not { } next) continue;
            var from = offsets[placed]!.Value;
            var steps = i - placed;
            for (var j = 1; j < steps; j++) offsets[placed + j] = from + (next - from) * j / steps;
            placed = i;
        }

        return [.. stops.Select((stop, i) => stop with { Offset = offsets[i] })];
    }
}
