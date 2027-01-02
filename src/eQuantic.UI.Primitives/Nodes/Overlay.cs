namespace eQuantic.UI.Primitives;

/// <summary>
/// The VIEWPORT LAYER (Phase C infrastructure): the child escapes the page flow and realizes
/// against the viewport, painted ABOVE everything in the page pass — web lowers to a generated
/// fixed inset-0 layer, native defers the subtree to an overlay pass after the page (painter's
/// order) and lays it out against the viewport. The child owns its own composition (scrim,
/// centering, sheets) from the ordinary vocabulary — Overlay is only the layer. Declarative:
/// presence in the build shows it (`if (_confirming) … new Overlay(…)`), state removes it.
/// </summary>
public sealed class Overlay : SingleChildNode
{
    public override string NodeKind => "overlay";

    /// <summary>Every knob is a parameter the <c>Overlay</c> factory mirrors, so a screen writes
    /// <c>Overlay(sheet, modal: false)</c> and never an initializer (#2141).</summary>
    public Overlay(VisualNode child, bool modal = true, string? label = null, bool alert = false, bool open = true,
        TransitionSpec? motion = null)
        : base(child)
    {
        Modal = modal;
        Label = label;
        Alert = alert;
        Open = open;
        Motion = motion;
    }

    /// <summary>Whether the layer takes the pointer over the whole window (dialogs, sheets), whatever it holds. False is a
    /// layer the page is used through (toasts): the pointer stops at its controls and at the boxes it paints, and goes
    /// through the rest of it, words and pictures in no box included. Default true.</summary>
    public bool Modal { get; }

    /// <summary>The layer's accessible NAME as text — what a screen reader says on entry, before reading
    /// the content. A modal layer with no name is announced as just "dialog", which tells the user a wall
    /// appeared but not which. A layer whose name is drawn on it states none: it holds a <see cref="LabelPart"/> with
    /// <see cref="LabelPart.NamesContainer"/> instead (a <c>Dialog</c>'s title is one), which names the layer by the
    /// words it draws, and a <c>Label</c> stated beside it would be a second name.</summary>
    public string? Label { get; }

    /// <summary>An ALERT dialog — a confirmation that interrupts (the destructive confirm).
    /// Lowers to <c>role="alertdialog"</c>, which assistive tech announces assertively instead of
    /// politely; everything else about the layer (trap, modal, restore) is identical.</summary>
    public bool Alert { get; }

    /// <summary>Visibility while <see cref="Motion"/> is set — a CLOSED layer stays mounted and
    /// animates out. Ignored without Motion (the caller renders the Overlay conditionally).</summary>
    public bool Open { get; }

    /// <summary>
    /// OPEN/CLOSE motion (the drawer and command-palette contract, the <see cref="Anchored.Motion"/>
    /// twin): the layer stays MOUNTED across both states — so element identity survives and the
    /// transition actually runs — and fades between them; closed ends <c>visibility:hidden</c>, out
    /// of hit-testing and the focus order. <c>null</c> = mount/unmount (the historical snap). Keep
    /// building the layer's content while closed: an emptied layer collapses mid-fade.
    /// Photon fence: the overlay animator (native snaps until it lands).
    /// </summary>
    public TransitionSpec? Motion { get; }

    // WEB FENCE (no portal, v1): the layer is `position: fixed` where it sits in the tree, so an
    // ANCESTOR that creates a stacking context (a Stack cell's paint-order z-index, a transform, a
    // filter) traps it — the layer then stacks inside that ancestor instead of over the page. Keep
    // Overlays out of such subtrees (a Column is layout-neutral and safe) until they portal to the
    // document root. Native has no such rule: overlay layers queue against the viewport.

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
