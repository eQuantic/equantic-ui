namespace eQuantic.UI.Primitives;

/// <summary>
/// A partial style applied OVER the base while an interaction state is active (spec S5) — the
/// declarative twin of CSS pseudo-classes: no event handlers in app code, each realizer implements
/// the state natively (pseudo-class rules on web — zero JS; the interaction system on Photon).
/// Only the set members override; everything else keeps the base value.
/// <para>
/// A CLASS, where most of the style vocabulary is structs, because of where it lives: a
/// <see cref="BoxStyle"/> carries two of them (<see cref="BoxStyle.Hover"/> and
/// <see cref="BoxStyle.Focus"/>) and every box carries a <c>BoxStyle</c>, rebuilt each frame. As a
/// struct the pair was 184 of a <c>BoxStyle</c>'s 504 bytes, paid by the boxes that declare no state
/// as much as by the ones that do, and adding <see cref="Transform"/> and <see cref="Shadows"/> took
/// it to 256 (measured with <c>Unsafe.SizeOf</c>, #507). As a reference the pair is 16 bytes, and
/// only a box that declares a state pays for one, so a member added here costs nothing to the boxes
/// that never use it.
/// </para>
/// </summary>
public sealed record StyleDiff
{
    /// <summary>The fill while active, REPLACING the base's <see cref="BoxStyle.Background"/> whole: a state that
    /// keeps a layer of the base restates it. One colour that becomes another glides over the box's
    /// <see cref="BoxStyle.Transition"/>; any other change of fill swaps at once. <c>null</c> = keep the base.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A tile with neither a width, a height nor a fit.</exception>
    public Brush? Background
    {
        get => _background;
        init => _background = Brush.Sized(value);
    }

    private readonly Brush? _background;

    /// <summary>The <see cref="BoxStyle.Foreground"/> while active: what the text and icons inside
    /// that name no colour are drawn in, a label brightening under the pointer. <c>null</c> = keep
    /// the base (#614).</summary>
    public ColorToken? Foreground { get; init; }

    /// <summary>
    /// The border while active, REPLACING the base's <see cref="BoxStyle.Border"/> whole, every side of it: a state that
    /// recolours one says it again in the new colour (<see cref="Primitives.Border.WithColor"/>). It is drawn from the
    /// box's edge in the room the RESTING border keeps and over the padding where it is wider, so no state moves the box's
    /// content. <c>null</c> = keep the base.
    /// </summary>
    public Border? Border { get; init; }
    /// <summary><c>null</c> = keep the base elevation.</summary>
    public int? Elevation { get; init; }
    /// <summary><c>null</c> = keep the base opacity.</summary>
    public float? Opacity { get; init; }
    /// <summary>Backdrop blur radius while active (the scrolled header's frosted veil).
    /// <c>null</c> = keep the base.</summary>
    public float? BackdropBlur { get; init; }

    /// <summary>
    /// The transform while active, REPLACING the base's <see cref="BoxStyle.Transform"/> the way a
    /// CSS rule replaces <c>transform</c>: a box rotated at rest and lifted on hover says both here.
    /// Center-anchored and paint-only, like the base's. <c>null</c> = keep the base (#504).
    /// </summary>
    public Transform2D? Transform { get; init; }

    /// <summary>
    /// The box's own shadows while active, REPLACING the base's <see cref="BoxStyle.Shadows"/> whole: a glow that deepens
    /// under the pointer. The elevation's shadows stay under them either way. <c>null</c> = keep the base (#504).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A shadow whose blur is below zero, naming <c>Shadows</c>.</exception>
    public IReadOnlyList<ShadowSpec>? Shadows
    {
        get => _shadows;
        init => _shadows = ShadowSpec.Drawable(value, nameof(Shadows));
    }

    private readonly IReadOnlyList<ShadowSpec>? _shadows;

    /// <summary>The box's corners while active, replacing <see cref="BoxStyle.CornerRadius"/> whole. <c>null</c> = keep
    /// the base (#2569).</summary>
    public CornerRadii? CornerRadius { get; init; }

    /// <summary>
    /// The width of the box's rectangle while active, about the centre of the rectangle layout gave it: what the box
    /// holds is laid out in it, and nothing outside the box moves. It is to size what <see cref="Transform"/> is to
    /// position. The box states both its <see cref="BoxStyle.Width"/> and its <see cref="BoxStyle.Height"/> as numbers
    /// (<see cref="RequireStatedSize"/>). <c>null</c> = keep the base (#2569).
    /// </summary>
    public float? Width { get; init; }

    /// <summary>The height of the box's rectangle while active, as <see cref="Width"/> is its width. <c>null</c> = keep
    /// the base (#2569).</summary>
    public float? Height { get; init; }

    /// <summary>
    /// The type while active, REPLACING the type the box hands down to the text and the entry inside it that state none
    /// of their own (<see cref="ContentStyle.Type"/>, or its role's): a field's label that shrinks as it rises. A text
    /// that names its own role keeps it. It glides with the geometry, <see cref="StyleChannels.Size"/>: the size, the
    /// line height and the tracking interpolate, and the weight is drawn at the nearest the face has. A face or a slant
    /// it names is drawn too, at once, and one it leaves unnamed stays what it is under the state: the one of a state
    /// under it that is active too, else the box's. <c>null</c> = keep the base (#3010).
    /// </summary>
    public TypeStyle? Type { get; init; }

    /// <summary>
    /// How a change glides INTO this state, and while it holds (#3012): its entries laid over the box's own
    /// <see cref="BoxStyle.Transition"/> channel by channel, so a channel it names takes this motion and every other keeps
    /// the box's. The way back to rest glides on the box's own, as CSS and Compose take the motion of the look arrived at.
    /// <c>null</c> = the box's.
    /// </summary>
    public TransitionSpec? Transition { get; init; }

    public bool IsEmpty =>
        Background is null && Foreground is null && Border is null
        && Elevation is null && Opacity is null && BackdropBlur is null
        && Transform is null && Shadows is null && CornerRadius is null && Width is null && Height is null && Type is null
        && Transition is null;

    /// <summary>Whether a state of <paramref name="style"/> changes the type the box hands down (<see cref="Type"/>,
    /// #3010), so the box says its resting type and a text that states none follows it. Every realizer asks it.</summary>
    public static bool ChangesType(BoxStyle style) =>
        (style.Hover?.Type ?? style.Focus?.Type ?? style.Pressed?.Type ?? style.Scrolled?.Type ?? style.Populated?.Type)
            is not null;

    /// <summary>
    /// Refuses a box whose state sets <see cref="Width"/> or <see cref="Height"/> while the box does not state both of its
    /// own as numbers. A state's size replaces the box's about its centre and nothing around the box may move, which a
    /// side that hugs or fills cannot promise: a wider box could wrap its content again and grow taller. Every realizer
    /// asks it where it realizes a box.
    /// </summary>
    /// <returns>Whether a state of the box states a size.</returns>
    /// <exception cref="InvalidOperationException">A state states a size and the box does not state both sides.</exception>
    public static bool RequireStatedSize(BoxStyle style)
    {
        var member = SizeMember(style.Hover) ?? SizeMember(style.Focus) ?? SizeMember(style.Pressed)
            ?? SizeMember(style.Scrolled) ?? SizeMember(style.Populated);
        if (member is null) return false;
        if (style.Width.Kind == SizeKind.Fixed && style.Height.Kind == SizeKind.Fixed) return true;
        throw new InvalidOperationException(
            $"A state sets {member} on a box that does not state both its Width and its Height as numbers: state both, "
            + "since a state's size replaces the box's own and nothing around the box may move.");
    }

    private static string? SizeMember(StyleDiff? diff) =>
        diff?.Width is not null ? nameof(Width) : diff?.Height is not null ? nameof(Height) : null;
}
