using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// Which states a box is drawn in, answered once for both of Photon's walks (#2569): what the host tracks (the pressed and
/// the focused control, the positions under the pointer), what a <see cref="Primitives.Simulated"/> node pictures, the
/// nearest control's scope and the nearest header's scroll. The measure asks it where a state sizes a box, and the paint
/// asks it for every box it draws, so the two cannot disagree. A walk enters a node, asks, and leaves it, and what stood
/// before comes back (<see cref="ControlScope"/>).
/// </summary>
public class ControlStates
{
    /// <param name="pressed">The control held, by reference, where no position says it (tests).</param>
    /// <param name="focused">The control the keyboard is on, by reference, where no id says it.</param>
    /// <param name="hovered">The node under the pointer, by reference, where no chain says it.</param>
    /// <param name="pressedAt">The position of the held control, which survives a rebuild.</param>
    /// <param name="focusedId">The id of the focused control's position, or zero.</param>
    /// <param name="hoveredAt">The positions under the pointer, the hover's chain.</param>
    public ControlStates(Pressable? pressed = null, Pressable? focused = null, VisualNode? hovered = null,
        Element? pressedAt = null, int focusedId = 0, IReadOnlyList<Element>? hoveredAt = null)
    {
        Pressed = pressed;
        Focused = focused;
        Hovered = hovered;
        PressedAt = pressedAt;
        FocusedId = focusedId;
        HoveredAt = hoveredAt;
    }

    /// <summary>The control held, by reference.</summary>
    public Pressable? Pressed { get; }

    /// <summary>The control the keyboard is on, by reference.</summary>
    public Pressable? Focused { get; }

    /// <summary>Where the held press LIVES, its control's position, which is what survives a rebuild.</summary>
    public Element? PressedAt { get; }

    /// <summary>The focused control's position, by its id, or zero.</summary>
    public int FocusedId { get; }

    /// <summary>The node the pointer is over, by reference (tests).</summary>
    public VisualNode? Hovered { get; }

    /// <summary>Where the hover LIVES — the positions under the pointer, which survive a rebuild exactly as
    /// <see cref="PressedAt"/> does for the press, and a CHAIN because CSS :hover matches every ancestor under the pointer
    /// (the web twin's semantics). Null = reference-only (tests).</summary>
    public IReadOnlyList<Element>? HoveredAt { get; }

    /// <summary>The text entry under edit, by its position: a <see cref="Primitives.Control"/> that holds it is focused,
    /// however the field came to be edited.</summary>
    public Element? EditingAt { get; init; }

    /// <summary>Whether the entry under edit is composing: text the platform has not committed yet, which the field shows.
    /// Its control is populated by it (#3010), as a browser's <c>:placeholder-shown</c> is false during a composition.</summary>
    public bool EditingComposes { get; init; }

    /// <summary>True while the subtree of a POPULATED <see cref="Primitives.Control"/> is walked: one that says so
    /// (<see cref="Primitives.Control.Populated"/>), or one that says nothing and holds an entry with text, in no control
    /// nested in it (#3010). Its boxes show their <c>Populated</c> diff. A <see cref="Pressable"/> inside is part of
    /// it.</summary>
    public bool InPopulatedControl { get; private set; }

    /// <summary>The position of the innermost <see cref="Primitives.Control"/> under a held pointer, the one a press on any
    /// part of it presses (#2602), or null while none is held.</summary>
    public Element? HeldControlAt { get; init; }

    /// <summary>The states this subtree is being DRAWN as, set by a <see cref="Primitives.Simulated"/> node
    /// (<see cref="Picture"/>). Not part of the host's tracking: nothing was pressed, the picture just says it was.</summary>
    public SimulatedState Simulated { get; private set; }

    /// <summary>
    /// True while the subtree of the PRESSED control is walked: a press is the control's, and every box inside it shows its
    /// <c>Pressed</c> diff (#508), up to a control nested in it, which sets its own (#616). The web twin is the pressed
    /// family's selector.
    /// </summary>
    public bool InPressedControl { get; private set; }

    /// <summary>True while the subtree of the FOCUSED control is walked — its boxes show their <c>Focus</c> diff, as
    /// <see cref="InPressedControl"/>'s show their press.</summary>
    public bool InFocusedControl { get; private set; }

    /// <summary>Whether the nearest control around the box is hovered: null outside every control, where a box's hover is
    /// its own; true or false inside an enabled one, whose hover its boxes take (#614), up to a control nested in it, which
    /// sets its own; false inside a disabled one, whose boxes show none (#2602).</summary>
    public bool? ControlHovered { get; private set; }

    /// <summary>True while a control's subtree is walked under a <see cref="Primitives.Simulated"/> node: a control
    /// nested in it is another control, and the picture's press and focus stop at it, as the real ones do (#616). A
    /// <see cref="Primitives.Simulated"/> node starts it over.</summary>
    public bool InControl { get; private set; }

    /// <summary>True while the nearest control is DISABLED: its boxes show no hover, focus or press, pictured or real,
    /// whatever control around it is in that state (#508, #2602). The web twin lowers no rule for them.</summary>
    public bool InDisabledControl { get; private set; }

    /// <summary>
    /// True while the subtree of a vertical <see cref="ScrollView"/> scrolled past <see cref="Pinned.ScrolledThreshold"/> is
    /// walked: a pinned header in it draws its <c>ScrolledStyle</c> (#506). The nearest scroll view decides, and outside
    /// every one the page does not scroll on Photon. The web twin is the header's <c>data-eq-scrolled</c>.
    /// </summary>
    public bool SurfaceScrolled { get; set; }

    /// <summary>
    /// True while the subtree of a SCROLLED pinned header is walked: its boxes show their <c>Scrolled</c> diff (#1769). Set
    /// by the header's visit from <see cref="SurfaceScrolled"/> and restored after, so the NEAREST header decides, a nested
    /// one setting its own for its subtree. The web twin is the header-scrolled family's selector.
    /// </summary>
    public bool InScrolledHeader { get; set; }

    /// <summary>True when this node is the pressed control: by its position when the host tracks one (the tree may have been
    /// rebuilt since), by reference otherwise.</summary>
    public bool IsPressed(Element? at, VisualNode node) =>
        PressedAt is not null ? ReferenceEquals(at, PressedAt) : Pressed is not null && ReferenceEquals(node, Pressed);

    /// <summary>True when this node is the focused control: by its position's id when the host tracks one, by reference
    /// otherwise.</summary>
    public bool IsFocused(Element? at, VisualNode node) =>
        FocusedId != 0 ? at is not null && at.Id == FocusedId : Focused is not null && ReferenceEquals(node, Focused);

    /// <summary>True when this node is under the pointer: by its position's place in the hover chain when the host supplied
    /// one, by reference against the topmost otherwise.</summary>
    public bool IsHovered(Element? at, VisualNode? candidate)
    {
        if (HoveredAt is { Count: > 0 } chain)
        {
            if (at is null) return false;
            for (var i = 0; i < chain.Count; i++)
                if (ReferenceEquals(chain[i], at)) return true;
            return false;
        }
        return candidate is not null && ReferenceEquals(Hovered, candidate);
    }

    /// <summary>
    /// Walks into <paramref name="node"/>: a control, a <see cref="Pressable"/> or a <see cref="Primitives.Control"/>, lends
    /// every box of its subtree its press, its focus and its hover, and a disabled one lends none and masks the pictured
    /// ones; any other node changes nothing. The control is tracked by its position, so one that rebuilt as disabled while
    /// held is decided by the CURRENT node (#508).
    /// </summary>
    /// <returns>What stood before, which <see cref="Leave"/> restores.</returns>
    public ControlScope Enter(Element? at, VisualNode node)
    {
        var before = Scope;
        bool disabled;
        switch (node)
        {
            case Pressable pressable: disabled = pressable.Disabled; break;
            case Control control: disabled = control.Disabled; break;
            default: return before;
        }
        // A control nested in another under a picture is another control: the picture is the outer one's. A disabled
        // one shows nothing, pictured or real.
        if (disabled || InControl) Simulated = SimulatedState.None;
        InControl = true;
        InDisabledControl = disabled;
        InPressedControl = !disabled && (node is Control ? at is not null && ReferenceEquals(at, HeldControlAt) : IsPressed(at, node));
        InFocusedControl = !disabled && (node is Control ? at is not null && HoldsFocus(at) : IsFocused(at, node));
        // The hover is the control's too (#614): its own place in the host's hover chain.
        ControlHovered = !disabled && IsHovered(at, node);
        // Whether its entries hold text, a disabled control's too: its theme dims what it shows (#3010).
        if (node is Control several) InPopulatedControl = several.Populated ?? (at is not null && HoldsText(at));
        return before;
    }

    /// <summary>Walks into a <see cref="Primitives.Simulated"/> node: its states are pictured for its subtree, nested
    /// pictures combining (a hovered card holding a pressed button is two nodes).</summary>
    /// <returns>What stood before, which <see cref="Leave"/> restores.</returns>
    public ControlScope Picture(SimulatedState state)
    {
        var before = Scope;
        Simulated |= state;
        InControl = false;
        return before;
    }

    /// <summary>Restores what stood before an <see cref="Enter"/> or a <see cref="Picture"/>.</summary>
    public void Leave(in ControlScope before)
    {
        Simulated = before.Simulated;
        InPressedControl = before.InPressedControl;
        InFocusedControl = before.InFocusedControl;
        ControlHovered = before.ControlHovered;
        InControl = before.InControl;
        InDisabledControl = before.InDisabledControl;
        InPopulatedControl = before.InPopulatedControl;
    }

    /// <summary>
    /// The state diffs a box of <paramref name="style"/> is drawn in here, each null where the box states none or is not in
    /// the state: its header's scroll, its own hover, its control's focus and press, in the order they are laid. A state is
    /// in force when the host tracks it or a <see cref="Primitives.Simulated"/> node pictures it, and inside an enabled
    /// control the hover is the control's (#614).
    /// </summary>
    /// <param name="style">The box's style.</param>
    /// <param name="box">The node the box is drawn from, what a reference-only hover names.</param>
    /// <param name="at">The box's position, what the host's hover chain names.</param>
    public ActiveStates Of(in BoxStyle style, VisualNode box, Element? at) => new(
        InScrolledHeader && style.Scrolled is { IsEmpty: false } scrolled ? scrolled : null,
        InPopulatedControl && style.Populated is { IsEmpty: false } populated ? populated : null,
        style.Hover is { IsEmpty: false } hover
            && ((ControlHovered ?? IsHovered(at, box)) || (Simulated & SimulatedState.Hovered) != 0) ? hover : null,
        style.Focus is { IsEmpty: false } focus && !InDisabledControl
            && (InFocusedControl || (Simulated & SimulatedState.Focused) != 0) ? focus : null,
        style.Pressed is { IsEmpty: false } pressed && !InDisabledControl
            && (InPressedControl || (Simulated & SimulatedState.Pressed) != 0) ? pressed : null);

    // Whether a stop that shows its focus is inside this control's position, and in no control of several nodes nested in
    // it, whose focus is its own (#2602): the focused stop by its id or its node, or the entry under edit.
    private bool HoldsFocus(Element control)
    {
        if (ReferenceEquals(control, EditingAt) || IsFocused(control, control.Configuration)) return true;
        var held = false;
        control.VisitChildren(child =>
        {
            if (!held && child.Configuration is not Control) held = HoldsFocus(child);
        });
        return held;
    }

    // Whether an entry inside this control's position, and in no control nested in it, shows text: what its position keeps,
    // or the composition in flight in the one under edit (#3010).
    private bool HoldsText(Element control)
    {
        var held = false;
        control.VisitChildren(child =>
        {
            if (held || child.Configuration is Control) return;
            held = child.Configuration is TextEntry entry
                ? FieldText.Of(child, entry).Length > 0 || (EditingComposes && ReferenceEquals(child, EditingAt))
                : HoldsText(child);
        });
        return held;
    }

    private ControlScope Scope =>
        new(Simulated, InPressedControl, InFocusedControl, ControlHovered, InControl, InDisabledControl, InPopulatedControl);
}
