namespace eQuantic.UI.Primitives;

/// <summary>
/// The curated glyph set (spec A10) — every icon the design system's components reference. Glyphs
/// are single-path alpha masks drawn in a 24×24 em-box (the ~2dp optical bleed lives in the path
/// data); outline ↔ filled are DISTINCT glyphs, never a style toggle. The set grows by adding a
/// member here plus its path in the web IconRegistry — the TS side is generated, never hand-edited.
/// </summary>
public enum Icons : byte
{
    Search = 0,
    Close = 1,
    Check = 2,
    CheckCircle = 3,
    Info = 4,
    Warning = 5,
    Error = 6,
    Person = 7,
    ChevronLeft = 8,
    ChevronRight = 9,
    ChevronUp = 10,
    ChevronDown = 11,
    Mail = 12,
    Notifications = 13,
    Heart = 14,
    HeartFilled = 15,
    /// <summary>Stepper increment; also "add" affordances.</summary>
    Plus = 16,
    /// <summary>Stepper decrement.</summary>
    Minus = 17,

    /// <summary>Run/play affordances — a gallery's "Run sample".</summary>
    Play = 18,

    /// <summary>Sync/refresh affordances.</summary>
    Refresh = 19,

    /// <summary>Copy-to-clipboard affordances — a "Copy C#" button.</summary>
    Copy = 20,

    /// <summary>Tabular data — a spreadsheet or data-grid affordance.</summary>
    Table = 21,

    /// <summary>Three-line navigation trigger — the affordance every compact shell opens with.</summary>
    Menu = 22,
    /// <summary>A date field's affordance, and the header of a calendar.</summary>
    Calendar = 23,

    /// <summary>A time field's affordance — the hours-and-minutes twin of the calendar.</summary>
    Clock = 24,

}

/// <summary>
/// A VECTOR SHAPE (spec A10's sibling): the same target-neutral path data an <see cref="Icon"/> carries, in a box that
/// need not be square and with no size taken from the box around it — what a chart segment, a logo lockup or an
/// illustration needs. One <see cref="ColorToken"/> tints the whole shape (alpha-mask
/// semantics, exactly like an icon), so a multi-colour figure is several Vectors stacked.
/// <para>
/// Web lowers it to the same <c>&lt;svg&gt;&lt;path&gt;</c> an icon uses; native runs the SAME
/// glyph rasterizer at the requested box, so a figure drawn once appears on both targets. The box
/// is square unless <c>height</c> says otherwise: an icon is square, a figure is
/// whatever its viewBox is.
/// </para>
/// </summary>
public sealed class Vector : VisualNode
{
    public sealed override string NodeKind => "vector";

    /// <param name="glyph">The target-neutral path data to draw.</param>
    /// <param name="size">The box's WIDTH in dp (and its height too, unless one is given).</param>
    /// <param name="color">The single token that tints the whole shape, or null for the inherited ink.</param>
    /// <param name="label">What assistive tech announces, or null for a shape that carries no meaning of its own.</param>
    /// <param name="height">
    /// A box of another aspect — the connector between two nodes of a diagram, a banner rule, a
    /// sparkline: shapes whose viewBox is not square and which a square box would squash.
    /// <para>
    /// The glyph maps onto the box the way an <c>&lt;svg&gt;</c> without
    /// <c>preserveAspectRatio</c> does: each axis scales independently, so a caller that wants the
    /// shape undistorted asks for a box with the viewBox's own aspect. That is exactly what a
    /// generated figure does, because it authors both.
    /// </para>
    /// </param>
    public Vector(IconGlyph glyph, float size, ColorToken? color = null, string? label = null,
        float height = 0)
    {
        if (!float.IsFinite(size) || size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size), "A vector needs a positive size.");
        if (!float.IsFinite(height) || height < 0)
            throw new ArgumentOutOfRangeException(nameof(height), "A vector's height cannot be negative.");
        Glyph = glyph;
        Size = size;
        Height = height > 0 ? height : size;
        Color = color;
        Label = label;
    }

    /// <summary>The target-neutral path data (a path + its viewBox + fill/stroke intent).</summary>
    public IconGlyph Glyph { get; }

    /// <summary>The box's WIDTH, in dp.</summary>
    public float Size { get; }

    /// <summary>The box's HEIGHT, in dp — <see cref="Size"/> unless the author asked for another.</summary>
    public float Height { get; }

    /// <summary>Tint token; null inherits the context text color (like Text and Icon).</summary>
    public ColorToken? Color { get; init; }

    /// <summary>Accessibility label; null = decorative (aria-hidden on web).</summary>
    public string? Label { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}

/// <summary>
/// The Icon node (spec A10): a square em-box glyph tinted by a single <see cref="ColorToken"/>
/// (alpha-mask semantics — it tints like text), at any finite size above zero: what states a set of sizes is a design
/// system, in its theme (<see cref="IconSize"/> is Photon's four). Icons ignore Dynamic Type. Photon rasterizes the glyph
/// on the device pixels its box covers, and a host with no rasterizer draws a tinted placeholder disc.
/// </summary>
public sealed class Icon : VisualNode
{
    public sealed override string NodeKind => "icon";

    /// <summary>
    /// Any glyph: a pack's (write-once icon packs are catalogs of <see cref="IconGlyph"/>) or a
    /// curated one, which converts implicitly — <c>Icon(Icons.Search)</c> reads the same and binds
    /// here. There were two constructors differing only in that first parameter, which is the shape
    /// the no-overloads rule removes, and the TypeScript twin already had one.
    /// </summary>
    /// <param name="glyph">The glyph to draw.</param>
    /// <param name="size">The side of the icon's square in dp, any finite number above zero (#2571), or null for the size
    /// the box around it states (<see cref="ContentStyle.IconSize"/>, #1577), and <see cref="IconSize.Md"/> where none
    /// does.</param>
    /// <param name="color">The tint, or null for the inherited ink.</param>
    /// <param name="label">What assistive technology announces, or null for a decorative glyph.</param>
    public Icon(IconGlyph glyph, float? size = null, ColorToken? color = null, string? label = null)
    {
        if (size is { } stated) IconSize.Require(stated, nameof(size));
        Glyph = glyph;
        Size = size;
        Color = color;
        Label = label;
    }

    /// <summary>The RESOLVED target-neutral glyph data (curated or from any pack).</summary>
    public IconGlyph Glyph { get; }

    /// <summary>The icon's size in dp; <c>null</c> takes the box's around it (<see cref="ContentStyle.IconSize"/>),
    /// and 24 where none states one. A realizer reads the resolved one through <see cref="SizeUnder"/>.</summary>
    public float? Size { get; }

    /// <summary>The size this icon is drawn at under <paramref name="around"/>, the look the boxes above it
    /// state (#1577): its own, else the box's, else 24, as Flutter's <c>Icon</c> takes its <c>IconTheme</c>'s.</summary>
    [ServerOnly]
    public float SizeUnder(ContentStyle? around) => Size ?? around?.IconSize ?? 24;

    /// <summary>Tint token; null inherits the context text color (like Text).</summary>
    public ColorToken? Color { get; init; }

    /// <summary>Accessibility label; null = decorative (aria-hidden on web).</summary>
    public string? Label { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
