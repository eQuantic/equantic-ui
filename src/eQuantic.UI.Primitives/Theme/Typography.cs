namespace eQuantic.UI.Primitives;

/// <summary>
/// The nine weights OpenType defines, each one's value its weight class: what CSS, CoreText, DirectWrite
/// and Android are all asked for. The first five are the weights of the family the SDK first bundled
/// (Hanken Grotesk 400–800, spec §02); the other four are appended after them (#1082), since a member's
/// value is baked into every assembly that names it and none of them may move.
/// </summary>
public enum FontWeight
{
    Regular = 400,
    Medium = 500,
    SemiBold = 600,
    Bold = 700,
    ExtraBold = 800,
    Thin = 100,
    ExtraLight = 200,
    Light = 300,
    Black = 900,
}

/// <summary>The seven type roles of the scale (spec §02).</summary>
public enum TypeRole : byte
{
    Display = 0,  // hero numbers
    Heading = 1,  // screen titles
    Title = 2,    // card & section titles
    BodyL = 3,    // default reading
    BodyM = 4,    // dense UI copy
    Label = 5,    // controls, nav, chips
    Caption = 6,  // meta, timestamps

    // The DENSE end of the scale. A phone screen stops at Caption; a desktop chrome does not —
    // a sidebar, a toolbar, a status rail and an inspector all live below it, and without these
    // rungs every one of them comes out a fifth too large. (Material calls them title-small,
    // label-small and overline; Apple, subheadline / caption2 / a tracked all-caps.)
    TitleSmall = 7,   // card headers — the weight of a title at the size of body copy
    LabelSmall = 8,   // dense meta: status rails, inspector read-outs, specimen captions
    Overline = 9,     // the tracked, uppercase eyebrow over a group or a section
}

/// <summary>
/// One row of the type scale: dp size, line height, weight, letter tracking, and how it grows with the
/// person's text size (<see cref="Scaling"/>, which the handoff states per role as a growth and a
/// ceiling, spec §02).
/// </summary>
/// <param name="Size">The face's size in dp.</param>
/// <param name="LineHeight">The distance between baselines in dp, which is what a column of text measures by.</param>
/// <param name="Weight">The face's weight.</param>
/// <param name="Tracking">Letter spacing in dp — negative tightens, which is what the display sizes want.</param>
/// <param name="Scaling">
/// How this style grows with the person's text size: by the platform's own curve
/// (<see cref="TypeScaling.Platform"/>, what a style that states nothing has), by a growth up to a
/// ceiling (<see cref="TypeScaling.Linear"/>), or by a table of sizes and line boxes
/// (<see cref="TypeScaling.Stops"/>). <see cref="ScaledSize(TypeScale)"/>, <see cref="ScaledLineHeight(TypeScale)"/>
/// and <see cref="ScaledTracking(TypeScale)"/> are the one resolution every target sets type by. A
/// table's stop at a factor of 1 is the style's own size and line box, and a style refuses a table
/// that says otherwise: change such a style's size with <see cref="WithSize"/>, which scales the table.
/// </param>
/// <param name="Mono">
/// The MONOSPACED face instead of the proportional one — code, keys, versions, anything read
/// column by column. It lives on the STYLE rather than on the node because it changes the glyphs:
/// the measurer, the rasterizer and the raster cache all key on the style, so a face that lives
/// here is honoured by all three for free — and a face that lives anywhere else is a layout that
/// disagrees with its own pixels.
/// </param>
/// <param name="Family">
/// The FACE by name, or null for the platform's own — which is the default and what an app that
/// has no opinion should keep. A product with a brand has one: a design handoff draws every metric
/// against a specific family, and rendering it in the system face is a different design that
/// nothing reports.
/// <para>
/// It belongs HERE for the reason <see cref="Mono"/> does: the measurer, the rasterizer and the
/// raster cache all key on the style, so a face named here is honoured by all three and cannot
/// drift between what was measured and what was drawn.
/// </para>
/// <para>
/// A family with files is one the app ships (<see cref="FontFamily"/>): the web serves and declares
/// its files, and Photon registers them with its text engine the first time text asks for it. A
/// family with none is the platform's, and naming one the machine does not have is the failure worth
/// knowing about, silent by nature: every text engine falls back rather than refusing, so the
/// platform services report an unresolved family rather than quietly drawing something else.
/// </para>
/// </param>
/// <param name="Italic">
/// The SLANTED cut of the same family — emphasis inside prose, a term being defined, the citation
/// under a figure. Here for the same reason <see cref="Mono"/> is: a slant is a different set of
/// glyphs with different advances, so anything that measures without knowing about it measures a
/// paragraph the renderer will not draw.
/// <para>
/// It is an AXIS, not a weight: <c>Italic</c> composes with <see cref="Weight"/> and with
/// <see cref="Mono"/> (bold italic and italic code both exist), which is why it is a flag of its
/// own rather than a value in the weight enum.
/// </para>
/// </param>
public readonly record struct TypeStyle(float Size, float LineHeight, FontWeight Weight, float Tracking, TypeScaling Scaling, bool Mono = false, bool Italic = false, FontFamily? Family = null)
{
    /// <summary>
    /// How this style grows with the person's text size. A table of stops states this style's own size
    /// and line box at a factor of 1: a style that says otherwise is refused, naming both. An initializer cannot see the
    /// size and line box a later <c>with { Size = … }</c> sets, so that one is NOT refused and its table goes on saying
    /// the old size: resize a style by a table with <see cref="WithSize"/>, which scales the table with it, and give one a
    /// table with <see cref="WithStops"/>.
    /// </summary>
    public TypeScaling Scaling { get; init => field = Checked(value, Size, LineHeight); } = Checked(Scaling, Size, LineHeight);

    private static TypeScaling Checked(TypeScaling scaling, float size, float lineHeight)
    {
        if (scaling.Kind != TypeScalingKind.Stops) return scaling;
        foreach (var stop in scaling.Table)
        {
            if (stop.Scale != 1f) continue;
            if (stop.Size != size || stop.LineHeight != lineHeight)
                throw new ArgumentException(
                    $"The table's stop at a factor of 1 is {stop.Size} on {stop.LineHeight}, and the style is {size} on {lineHeight}: a style's own size is its size at the platform's default text size.",
                    nameof(Scaling));
        }
        return scaling;
    }

    /// <summary>
    /// The size the style is set at under the person's text size, in dp: the platform's own size for
    /// <see cref="TypeScaling.Platform"/>, <c>Size × min(ceiling, 1 + growth × (s − 1))</c> for
    /// <see cref="TypeScaling.Linear"/>, and the straight line between two stops for
    /// <see cref="TypeScaling.Stops"/>. In single precision, and rounded to no step: the web computes
    /// 36.55 where a half-dp step would have drawn 36.5, and the two targets must agree.
    /// </summary>
    public float ScaledSize(TypeScale scale) => Resolve(scale).Size;

    /// <summary>
    /// The line box under the person's text size: at the style's ratio to the size for
    /// <see cref="TypeScaling.Platform"/> (Android's own rule, and what <c>rem</c> does), grown with the
    /// size for <see cref="TypeScaling.Linear"/>, and the stops' own line boxes for
    /// <see cref="TypeScaling.Stops"/>, since Apple's leading is not the size's ratio.
    /// </summary>
    public float ScaledLineHeight(TypeScale scale) => Resolve(scale).LineHeight;

    /// <summary>
    /// The letter spacing under the person's text size: unchanged for <see cref="TypeScaling.Linear"/>,
    /// as the handoff says, and at the style's ratio to the size otherwise, as <c>em</c> does.
    /// </summary>
    public float ScaledTracking(TypeScale scale) => Resolve(scale).Tracking;

    private (float Size, float LineHeight, float Tracking) Resolve(TypeScale scale)
    {
        if (Size <= 0) return (Size, LineHeight, Tracking);
        switch (Scaling.Kind)
        {
            case TypeScalingKind.Linear:
            {
                // The factor is never read under 0.5, nor over the ceiling.
                var k = MathF.Min(Scaling.Limit, 1f + Scaling.Growth * (MathF.Max(scale.Factor, 0.5f) - 1f));
                return (Size * k, LineHeight * k, Tracking);
            }
            case TypeScalingKind.Stops:
            {
                var (size, lineHeight) = Between(Scaling.Table, scale.Factor);
                return (size, lineHeight, Tracking * size / Size);
            }
            default:
            {
                var size = scale.SizeOf(Size);
                return (size, LineHeight * size / Size, Tracking * size / Size);
            }
        }
    }

    /// <summary>A stop's size and line box exactly at its factor, the straight line between two stops
    /// between them, the first stop's below the first and the last's above the last.</summary>
    private static (float Size, float LineHeight) Between(IReadOnlyList<TypeStop> stops, float factor)
    {
        var first = stops[0];
        if (factor <= first.Scale) return (first.Size, first.LineHeight);
        var last = stops[^1];
        if (factor >= last.Scale) return (last.Size, last.LineHeight);
        var i = 0;
        while (stops[i + 1].Scale <= factor) i++;
        var from = stops[i];
        if (factor == from.Scale) return (from.Size, from.LineHeight);
        var to = stops[i + 1];
        var t = (factor - from.Scale) / (to.Scale - from.Scale);
        return (from.Size + (to.Size - from.Size) * t, from.LineHeight + (to.LineHeight - from.LineHeight) * t);
    }

    /// <summary>
    /// The same style at another SIZE, with the line box following the ratio — what CSS's unitless
    /// `line-height` does. Patching only the size leaves a bigger glyph in the old box: a 17dp
    /// label in a 16dp line has its descender outside the line, and whoever rasterizes it has to
    /// decide whether to clip the 'g'. Nobody should have to decide that. A table of stops grows with
    /// the size: each stop's size and line box scale by the same ratio, and the stop at a factor of 1
    /// is the new size and line box.
    /// <para>A size given here is a size in dp: a <see cref="Fluid"/> size the style carried gives way to it.</para>
    /// </summary>
    public TypeStyle WithSize(float size)
    {
        if (Size <= 0) return this with { Size = size, Fluid = null };
        var lineHeight = MathF.Round(LineHeight * size / Size * 2f) / 2f;
        if (Scaling.Kind != TypeScalingKind.Stops) return this with { Size = size, LineHeight = lineHeight, Fluid = null };
        // Every stop scales as the stop at a factor of 1 does: its line box rounded to the half dp the style's own is, so a
        // flat row stays flat (rounding keeps order), and a stop whose size is the style's own takes the new size itself,
        // which `Size * ratio` can miss by one unit in the last place and break the order of the table with.
        var ratio = size / Size;
        var table = new TypeStop[Scaling.Table.Count];
        var previous = default(TypeStop);
        for (var i = 0; i < table.Length; i++)
        {
            var stop = Scaling.Table[i];
            var stopSize = stop.Size == Size ? size : stop.Size * ratio;
            var stopLine = MathF.Round(stop.LineHeight * size / Size * 2f) / 2f;
            if (i > 0)
            {
                stopSize = MathF.Max(stopSize, previous.Size);
                stopLine = MathF.Max(stopLine, previous.LineHeight);
            }

            table[i] = previous = new TypeStop(stop.Scale, stopSize, stopLine);
        }

        return this with { Size = size, LineHeight = lineHeight, Scaling = TypeScaling.Stops(table), Fluid = null };
    }

    /// <summary>
    /// The same style with the size and the line box of its table's stop at a factor of 1, whose stops
    /// are <paramref name="stops"/>: how a style that grows by a table, as Apple's do, is built from
    /// the table, with no size stated twice. Weight, tracking and face stay the style's own.
    /// </summary>
    public TypeStyle WithStops(params IReadOnlyList<TypeStop> stops)
    {
        var scaling = TypeScaling.Stops(stops);
        var own = scaling.Table.First(stop => stop.Scale == 1f);
        return this with { Size = own.Size, LineHeight = own.LineHeight, Scaling = scaling, Fluid = null };
    }

    /// <summary>
    /// A size that follows the window, when the style has one: <see cref="FluidSize.At"/> the window's
    /// width, with the line box at the style's own ratio. Null for a size in dp. <see cref="Size"/>
    /// and <see cref="LineHeight"/> then hold the CEILING, which is what a target that knows no window
    /// (an email) sets.
    /// </summary>
    public FluidSize? Fluid { get; init; }

    /// <summary>
    /// The same style at a size that follows the window: <paramref name="percentOfWindow"/> percent
    /// of its width between <paramref name="min"/> and <paramref name="max"/> dp, CSS's
    /// <c>clamp(min, Nvw, max)</c>. The line box and the tracking keep the style's ratio at every
    /// size. At the person's text size the two ends grow as the style's scaling grows a size of that
    /// many dp, and the middle follows the window (<see cref="AtWindow"/>).
    /// <para>
    /// For a paragraph or a role, not a run: a <see cref="TextRun"/> inside a paragraph takes only a
    /// size from its override, so a fluid run override is set at its ceiling. A run that should grow
    /// with the window grows with its paragraph.
    /// </para>
    /// <para>
    /// Refused for a style that grows by stops: a table states its sizes, and a window cannot state others.
    /// </para>
    /// </summary>
    public TypeStyle WithFluidSize(float min, float percentOfWindow, float max)
    {
        if (Scaling.Kind == TypeScalingKind.Stops)
            throw new InvalidOperationException("A style that grows by stops states its own sizes, and a size that follows the window cannot state others.");
        // Finite as well: an infinite one is `Infinityvw` or `Infinitypx` in CSS and in the theme's JSON.
        if (!(min > 0) || !float.IsFinite(min))
            throw new ArgumentOutOfRangeException(nameof(min), "A fluid size needs a positive, finite floor.");
        if (!(percentOfWindow > 0) || !float.IsFinite(percentOfWindow))
            throw new ArgumentOutOfRangeException(nameof(percentOfWindow), "A fluid size needs a positive, finite share of the window.");
        if (!(max >= min) || !float.IsFinite(max))
            throw new ArgumentOutOfRangeException(nameof(max), "A fluid size's ceiling must be finite and not under its floor.");
        // The ceiling keeps the style's EXACT line-box ratio rather than WithSize's half-dp
        // rounding: the web writes that ratio unitless, and AtWindow rounds once, at the size it
        // resolves to, instead of twice.
        var lineHeight = Size > 0 ? LineHeight * max / Size : LineHeight;
        var tracking = Size > 0 ? Tracking * max / Size : Tracking;
        return this with { Size = max, LineHeight = lineHeight, Tracking = tracking, Fluid = new FluidSize(min, percentOfWindow, max) };
    }

    /// <summary>
    /// The style a window <paramref name="windowWidth"/> dp wide sets at the person's text size: a
    /// fluid size resolved to dp, between its floor and its ceiling each grown as the style's scaling
    /// grows a size of that many dp, with the line box and the tracking following it at the style's
    /// own ratio (the web's unitless <c>line-height</c> and <c>em</c> letter-spacing). The answer is a
    /// style whose scaling is <see cref="TypeScaling.Fixed"/>, already grown, so the text service that
    /// sets it does not grow it a second time. A style whose size is already in dp is returned
    /// unchanged, and the text service grows it. What a target that lays out against a known window
    /// (Photon) measures and paints with.
    /// </summary>
    public TypeStyle AtWindow(float windowWidth, TypeScale scale)
    {
        if (Fluid is not { } fluid || Size <= 0) return this;
        var floor = Grown(fluid.Min, scale);
        var ceiling = Grown(fluid.Max, scale);
        var size = Math.Clamp(windowWidth * fluid.PercentOfWindow / 100f, floor, ceiling);
        // The line box and the tracking keep their ratio to the size, whatever the scaling: the window sets the
        // size and they follow it, as the web's unitless line height and em letter-spacing do.
        return this with
        {
            Size = size, LineHeight = LineHeight * size / Size, Tracking = Tracking * size / Size,
            Scaling = TypeScaling.Fixed, Fluid = null,
        };
    }

    /// <summary>The size this style sets a text of <paramref name="size"/> dp at, in the person's text size.</summary>
    private float Grown(float size, TypeScale scale) => (this with { Size = size, Fluid = null }).ScaledSize(scale);

    /// <summary>
    /// A style from a SIZE alone, with the typographic default line box (1.25×) — the ratio that
    /// holds an ascender and a descender without either leaving the line. How it grows with the person's text size
    /// is stated, with no default: a style that stated none once took a ceiling the vocabulary chose, and a call site
    /// that left it out grew without one (<see cref="TypeScaling.Platform"/> is the platform's curve, written).
    /// </summary>
    public static TypeStyle OfSize(float size, FontWeight weight, float tracking, TypeScaling scaling) =>
        new(size, MathF.Round(size * 1.25f * 2f) / 2f, weight, tracking, scaling);
}
