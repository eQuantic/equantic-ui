namespace eQuantic.UI.Primitives;

/// <summary>
/// Padding insets (spec §03: Photon has NO margin — outer space belongs to the parent's Gap/Padding).
/// Start/End instead of Left/Right so RTL mirroring is a realizer concern (v1 maps Start→left).
/// <para>
/// Each side is a <see cref="Space"/>, a step of the theme's scale or a literal number of dp, so two sides have no sum
/// until a theme says what a step is: <see cref="Resolve"/> answers the insets in dp, with the sums a measure reads.
/// </para>
/// </summary>
[ZeroConstructs("value-types.ts: `constructor(start = 0, top = 0, end = 0, bottom = 0)`.")]
public readonly record struct EdgeInsets(Space Start, Space Top, Space End, Space Bottom)
{
    public static readonly EdgeInsets Zero = default;

    public static EdgeInsets All(Space value) => new(value, value, value, value);
    public static EdgeInsets Symmetric(Space horizontal, Space vertical) =>
        new(horizontal, vertical, horizontal, vertical);

    /// <summary>
    /// The insets in dp on <paramref name="scale"/>, as Flutter resolves its <c>EdgeInsetsGeometry</c>: what a component
    /// that computes with its padding reads, <c>padding.Resolve(context.Theme.Spacing)</c>. <paramref name="at"/> is
    /// where they are resolved (<see cref="LayoutMetrics"/>), as <see cref="SpaceScale.Resolve"/> takes it.
    /// </summary>
    public ResolvedInsets Resolve(SpaceScale scale, LayoutMetrics at = default) =>
        new(scale.Resolve(Start, at), scale.Resolve(Top, at), scale.Resolve(End, at), scale.Resolve(Bottom, at));
}

public enum SizeKind : byte
{
    /// <summary>Size to content (the default — spec A1 resolution order: explicit &gt; Fill &gt; Hug).</summary>
    Hug = 0,
    /// <summary>
    /// Fill the space the parent offers (collapses to Hug when the parent is unbounded).
    /// <para>
    /// EACH child asks independently, so two Fill siblings on a stack's MAIN axis both ask for the
    /// whole extent, and the line takes the overflow back from them by their sizes, as CSS does: a
    /// 300dp Column with two Fill children measures <c>y=0 h=150</c> and <c>y=150 h=150</c>, on both
    /// targets, and a Row the same across. A Fill beside a sibling of a fixed size keeps what the
    /// sibling leaves.
    /// </para>
    /// <para>
    /// Splitting by a ratio is <c>Flexible</c> with weights, which is the only way two panes can be
    /// anything other than as large as they asked to be.
    /// </para>
    /// </summary>
    Fill = 1,
    /// <summary>An explicit dp value.</summary>
    Fixed = 2,

    /// <summary>
    /// The WINDOW, less a fixed inset — <c>SizeValue.WindowMinus(88)</c> is "as tall as the window
    /// allows, minus the bar above me".
    /// <para>
    /// The one size that cannot be written as a number, because the number does not exist: an
    /// overlay that must not exceed the window and scrolls when it would is the requirement of
    /// every menu, dropdown, dialog and sheet, and any constant clips early in one window and
    /// overflows in another. Reported from a real page whose panel is 550dp: a cap of 620 leaves
    /// 215 unused at 900px and still overflows at 700px.
    /// </para>
    /// <para>
    /// Not a viewport UNIT. `vh` is the web's word and means nothing to a Photon window, so the
    /// vocabulary says what it wants — the window, less this — and each realizer answers with the
    /// window it has. Same shape as <c>WindowSizeClass</c>, which is the other axis.
    /// </para>
    /// </summary>
    WindowMinus = 3,
}

/// <summary>
/// How big a thing asks to be: <see cref="SizeKind.Hug"/> its content, <see cref="SizeKind.Fill"/>
/// what the parent offers, a <see cref="SizeKind.Fixed"/> number of dp, or
/// <see cref="SizeKind.WindowMinus"/> — the window on this axis, less an inset. A bare number
/// converts to Fixed, so <c>Width = 120</c> keeps working.
/// </summary>
public readonly record struct SizeValue(SizeKind Kind, float Value)
{
    public static readonly SizeValue Hug = new(SizeKind.Hug, 0);
    public static readonly SizeValue Fill = new(SizeKind.Fill, 0);
    public static SizeValue Fixed(float dp) => new(SizeKind.Fixed, dp);

    /// <summary>The window on this axis, less <paramref name="inset"/> dp. See
    /// <see cref="SizeKind.WindowMinus"/> for why a constant cannot express it.</summary>
    public static SizeValue WindowMinus(float inset) => inset >= 0
        ? new(SizeKind.WindowMinus, inset)
        // A negative inset asks for MORE than the window, which the name says it is not — and it
        // reaches the browser as `calc(100vh - -10px)`, which reads as a typo because it is one.
        : throw new ArgumentOutOfRangeException(nameof(inset), inset,
            "A window inset is what to SUBTRACT from the window, so it is never negative. "
            + "For more than the window, ask for the size you want.");

    /// <summary>A bare number is an explicit size — <c>Width = 120</c>.</summary>
    [ConversionPassesThrough("The twin's nodes normalize a number through SizeValue.from, so a size "
        + "crosses as the number it is and every `Width = 120` stays a plain 120.")]
    public static implicit operator SizeValue(float dp) => Fixed(dp);
}

/// <summary>
/// Main-axis distribution (spec A2 — Around/Evenly are cut from v1: use Spacers). It places what is left over, so where
/// the children overflow the line there is nothing to place: they start at its start and run past its end, whichever
/// member it is, and a scroller around the line reaches all of them.
/// </summary>
public enum MainAlign : byte
{
    /// <summary>The children stand at the line's start.</summary>
    Start = 0,
    /// <summary>The children stand in the middle of the line, or at its start where they overflow it.</summary>
    Center = 1,
    /// <summary>The children stand at the line's end, or at its start where they overflow it.</summary>
    End = 2,
    /// <summary>The first child stands at the line's start and the last at its end, the space left shared between them.</summary>
    SpaceBetween = 3,
}

/// <summary>Cross-axis alignment (spec A2 — Row defaults to Center, Column to Stretch).</summary>
public enum CrossAlign : byte
{
    Start = 0,
    Center = 1,
    End = 2,
    Stretch = 3,
}
