using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What the GPU draws for a laid-out node — the sixth and LAST dispatch over the vocabulary to
/// answer to the compiler instead of to a reader's memory (S6; see <c>docs/VOCABULARY-DISPATCH-PLAN.md</c>).
///
/// <para>
/// It replaced a pair: an eighteen-arm chrome switch and, after it, a nine-branch <c>is</c> chain
/// every falling-through node reached. They looked like two dispatches and were not, and the
/// measurement is narrower than it first reads: no arm that <c>break</c>s ever descended INSIDE ITS
/// OWN BODY — the only three that did were the only three that <c>return</c>ed. (Their children
/// were still walked, by the bare <c>foreach</c> at the end; what no chrome arm ever did was decide
/// anything about them.) So the second half was never a second decision, it was what to do with the
/// children, which is the same node's business. One door per node says both.
/// </para>
///
/// <para>
/// <c>Box</c> is why this matters. It was the one node in both halves, four hundred lines apart:
/// the arm painted its chrome and the branch decided whether to confine its children. A single
/// visitor with 18 + 9 doors would have had to drop one of them. <see cref="Visit(Box, EmitState)"/>
/// has both, in the order the old comment asserted across that distance — "chrome already drew
/// unclipped above".
/// </para>
///
/// <para>
/// ONE, FULL STOP. <see cref="Shared"/> is the only instance there is: not per frame, not per
/// layer, because the visitor holds nothing for either to vary. Everything rides in
/// <see cref="EmitState"/>. The first arrangement gave it six fields and cost one object per frame,
/// which `PerfHarnessTests` refused by two bytes — see that struct's doc for the measurement.
/// </para>
/// </summary>
internal sealed partial class EmitVisitor : IVisualNodeVisitor<EmitState, Nothing>
{
    /// <summary>The one instance there needs to be. It holds nothing, so it is not per frame,
    /// per layer or per anything — <see cref="EmitState"/> carries all of it.</summary>
    internal static readonly EmitVisitor Shared = new();

    private EmitVisitor() { }

    /// <summary>
    /// The position a node drawn here was laid out for, which its regions and its stop are addressed
    /// by. Every node a build made has one, so a node without it is the engine gone wrong, refused
    /// where it happens rather than registered under nothing.
    /// </summary>
    private static Element PositionOf(LayoutNode node) =>
        node.Element ?? throw new InvalidOperationException(
            $"A {node.Source.GetType().Name} was drawn with no position to address it by.");

    /// <summary>
    /// The entry, and the group-opacity/transform wrapper that has to sit OUTSIDE the dispatch
    /// because it wraps the whole box — chrome and children alike.
    /// </summary>
    internal void Emit(in EmitState s)
    {
        var press = s.Press;
        press.EmitDepth++;
        EmitNode(s);
        if (--press.EmitDepth == 0 && press.Fixed is { Count: > 0 }) EmitFixed(s);
    }

    private void EmitNode(in EmitState s)
    {
        var node = s.Node;
        // The listeners' hit test reads the frame's nodes in paint order from its first listener on (#1562), a gesture
        // detector is hit by the same rule (#1563), and a press finds its control in the same nodes (#2602): what was
        // drawn before the first of the three can be neither its child nor above it. A frame with none records nothing.
        if (node.Source is Listener or RawGestureDetector or Control && s.Input.Targets is null) s.Input.StartTargets();
        var targets = s.Input.Targets;
        // Spec S1 — group opacity, the box's own blur and its static transform wrap the WHOLE box (chrome and children):
        // opacity is one PushLayer composite (overlaps never double-blend); the transform is the
        // center-anchored Matrix2D twin of the CSS list, paint-only (layout already ran).
        // Spec S6: when the box declares a Transition, the layer's alpha and the transform's
        // components GLIDE to their new values under the box's own spec (colours and shadow glide
        // in the Box door). The guard reads the INTERPOLATED values, not the declared ones: a box
        // whose opacity just went 0.4 → 1 still needs its layer while it is still fading in.
        // A box that declares NO Transition pays nothing here: the allocation harness pins steady
        // frames under a ceiling, and the first version of this built a track key, a string then,
        // for every box in every frame. Only a Transition opens the gliding path, and its tracks
        // live on the box's position.
        // The values come from the box's EFFECTIVE style, so a hover that fades or moves the box does
        // it here, with the same answer the chrome reads (#504).
        // A pinned header is styled like a box while its surface is scrolled (#506): it fades and
        // moves by its scrolled diff, under its own Transition.
        BoxMotion motion = default;
        var styled = node.Source switch
        {
            Box box => EffectiveStyle(box, s, out motion),
            Pinned pinned => PinnedStyle(pinned, s.Press.SurfaceScrolled, out motion),
            _ => null,
        };
        var style = styled ?? default;
        var opacityNow = style.Opacity ?? 1f;
        var blurNow = style.Blur;
        // A fraction is of the box as laid out: units from here on, the glide included (#614).
        var transformNow = (style.Transform ?? IdentityTransform).Resolved(node.Bounds.Width, node.Bounds.Height);
        if (styled is not null && motion.Moves && s.Motion.Transitions is { } store)
        {
            var (at, time, reduced) = (node.Element, s.Motion.TimeMs, s.Motion.Reduced);
            if (motion.Of(GlideChannel.Opacity) is { } fade)
                opacityNow = store.Resolve(at, GlideChannel.Opacity, opacityNow, time, fade, reduced);
            if (motion.Of(GlideChannel.Blur) is { } focus)
                blurNow = store.Resolve(at, GlideChannel.Blur, blurNow, time, focus, reduced);
            if (motion.Of(GlideChannel.TranslateX) is { } move)
                transformNow = GlideTransform(store, at, transformNow, time, move, reduced);
        }
        if (styled is not null && (opacityNow < 1f || blurNow > 0f || !transformNow.IsIdentity))
        {
            var transformed = !transformNow.IsIdentity;
            var drawn = s;
            if (transformed)
            {
                var matrix = CenterAnchored(transformNow, node.Bounds.Center);
                s.Builder.PushTransform(matrix);
                // What the box draws transformed takes the pointer where it is drawn (#513).
                // And a window-attached pattern inside is placed in its own box (#1937).
                drawn = s with { Input = s.Input.Under(matrix), UnderTransform = true };
            }
            // Inside the transform, which scales a blur as it scales the box (#2914): what the box draws is blurred, then
            // faded, then cut by what is around it, the order CSS gives a `filter`.
            var layered = opacityNow < 1f || blurNow > 0f;
            if (layered) s.Builder.PushLayer(MathF.Min(opacityNow, 1f), blurNow);

            // Neither the layer nor the transform is paint of the node around this one: settled past both, whatever
            // each writes (today the layer writes a command and the transform none).
            targets?.Settle(s.Builder.CommandCount);
            EnterTarget(targets, drawn);
            Dispatch(drawn);
            targets?.Leave(s.Builder.CommandCount);

            if (layered) s.Builder.PopLayer();
            if (transformed) s.Builder.Pop();
            targets?.Settle(s.Builder.CommandCount);
            return;
        }

        EnterTarget(targets, s);
        Dispatch(s);
        targets?.Leave(s.Builder.CommandCount);
    }

    /// <summary>The node is one of the frame's pointer targets (#1562), where it is drawn: through the transform
    /// that draws it, as its input regions are.</summary>
    private static void EnterTarget(PointerTargets? targets, in EmitState s)
    {
        if (targets is null) return;
        var (bounds, visible) = s.Input.Locate(s.Node.Bounds);
        s.Input.NoteTarget(targets, s.Node.Bounds);
        targets.Enter(bounds, visible, s.Node.Source, s.Node.Element, s.Builder.CommandCount);
    }

    /// <summary>
    /// The press and focus reads every node makes before its own door runs: a Pressable arms its
    /// focus ring, which a Box that fills it draws, or this once its subtree is drawn, and lends its press and
    /// focus to every box of its subtree, so this cannot live in any one door. A pressed FILL is no part of it: it is the
    /// <c>Pressed</c> diff of the box it fills, laid over that box's style like any state (#616).
    /// </summary>
    private void Dispatch(in EmitState s)
    {
        var node = s.Node;
        var press = s.Press;
        // A DISABLED control shows no press and no focus, the handoff's "disabled mutes everything":
        // the web gives it no eq-pressable, so neither the fill swap, the ring, nor a state family
        // reaches it. The host tracks a press and a focus BY POSITION, so a control that rebuilt as
        // disabled while held is still tracked here, and the CURRENT node is what decides (#508).
        var disabledControl = node.Source is Pressable { Disabled: true };
        // A code surface and a sheet draw their own focus, the caret and the active cell, and no ring, as on the web.
        var focusTracked = !disabledControl && node.Source is not (CodeSurface or SheetSurface)
            && (press.Focused is not null || press.FocusedId != 0)
            && press.IsFocused(node.Element, node.Source);
        // A control nested in another under a picture is not the one pictured, and draws no ring.
        var nestedInPicture = press.InControl && node.Source is Pressable { Disabled: false };
        var pictured = (press.Simulated & SimulatedState.Focused) != 0 && node.Source is Pressable { Disabled: false }
            && !nestedInPicture;
        var ring = focusTracked || pictured
            ? new PendingRing(node.Bounds, focusTracked ? s.RoomHere() : null)
            : null;

        // The control's press, focus and hover reach EVERY box inside it, for as long as its subtree is drawn (#508):
        // entered around its own visit, which draws the subtree, and left after. The control is an enabled Pressable, as
        // the web's is the element carrying eq-pressable; anything else that takes focus (a Link) still draws its ring,
        // and lends its subtree no state.
        var before = press.Enter(node.Element, node.Source);
        // A Focus whose child drew a control nobody can use now is no stop in its place (#1900).
        if (disabledControl) s.Input.AddDisabled();
        node.Source.Accept(this, ring is null ? s : s with { Ring = ring });
        if (ring is not null) EndRing(s, ring);
        press.Leave(before);
    }

    /// <summary>
    /// The child drawn into ONE masked layer (#1938): the vocabulary's own geometry on the node's laid-out bounds,
    /// the stop texture from the host's cache, then the child, then the end of the layer. The layer is no paint of
    /// the nodes around it, so the pointer targets settle past both ends of it, as they do past a box's opacity
    /// layer. The mask changes no hit test: the child's input is registered by the descent as it always was, and
    /// nothing here reads the mask.
    /// </summary>
    private void EmitOpacityMask(OpacityMask node, in EmitState s)
    {
        var bounds = s.Node.Bounds;
        var targets = s.Input.Targets;
        s.Builder.PushOpacityMaskLayer(bounds, node.Gradient.Accept(OpacityMaskGeometry.Shared, bounds),
            (s.Motion.StopCache ?? OpacityStopCache.Shared).For(node.Gradient));
        targets?.Settle(s.Builder.CommandCount);
        Descend(s);
        s.Builder.PopLayer();
        targets?.Settle(s.Builder.CommandCount);
    }

    /// <summary>Paint the children where they were laid out. The default arm of the old dispatch,
    /// and still what most nodes want after their own chrome.</summary>
    private void Descend(EmitState s) => EmitChildren(s);

    /// <summary>
    /// The children of the node <paramref name="inner"/> stands on, emitted in PAINT order. A pinned header is chrome,
    /// on a plane above the content it pins over, as the web's sticky header is at <c>z-index: 100</c>: the node's other
    /// children come first, then its pinned ones, in child order. Painted later, a header is drawn over the rows that scroll under it,
    /// and its regions, registered later, take the press there. Painted in child order, a header, the first child of
    /// its column, lay under every row and lost its presses to them. A header pins within its parent, sticky's
    /// containing block, so what it can cover is its parent's content.
    /// <para>
    /// What follows the document and not the paint stays at the header's place among its siblings: its focus stops,
    /// which Tab walks in order, its shortcuts, of which the last declared answers a chord, and its live regions, said
    /// in their order (<see cref="InputSink.ReturnToDocument"/>).
    /// </para>
    /// <para>
    /// A FLOATING header is not raised among its siblings: it is fixed chrome, the web's <c>position: fixed</c> at
    /// <c>z-index: 110</c>, above the whole page and not only above its parent's content, so it is deferred to the
    /// end of its layer (<see cref="DeferFixed"/>), whether it is written here or a component here built it (#2161).
    /// </para>
    /// </summary>
    private void EmitChildren(EmitState inner)
    {
        List<RaisedChild>? raised = null;
        var index = 0;
        foreach (var child in inner.Node)
        {
            if (IsFixedChrome(child))
                DeferFixed(inner with { Node = child });
            else if (child.Source is Pinned)
                (raised ??= []).Add(new RaisedChild(child, index, inner.Input.PlaceInDocument, inner.Press.Fixed?.Count ?? 0));
            else
                Emit(inner with { Node = child });
            index++;
        }

        if (raised is not null) EmitRaised(inner, raised, inner.Press.Fixed?.Count ?? 0);
    }

    /// <summary>Whether <paramref name="node"/> is a floating <see cref="Pinned"/>, written there or built by the
    /// components there.</summary>
    private static bool IsFixedChrome(LayoutNode node)
    {
        while (node.Source is UiComponent && node.Children.Count == 1) node = node.Children[0];
        return node.Source is Pinned { Float: true };
    }

    /// <summary>
    /// Keeps fixed chrome for the end of its layer, where it is painted above everything the layer drew and takes the
    /// presses there, as the web's <c>position: fixed</c> at <c>z-index: 110</c> is above the page (#2161). It keeps
    /// the look and the theme around it, as CSS inherits through the document, and its place in the document for its
    /// focus stops, its shortcuts and its live regions. Its containing block is the window, so no clip and no
    /// transform it is written under reaches it, and what counts as on screen in it is the window's.
    /// </summary>
    private static void DeferFixed(EmitState s) =>
        (s.Press.Fixed ??= []).Add(new FixedChrome(
            s with { Input = s.Input.AtTheWindow(), UnderTransform = false, Ring = null, Room = null },
            s.Press.SurfaceScrolled, s.Press.InScrolledHeader, s.Press.CollapseFraction, s.Input.PlaceInDocument,
            StatesOfItsControl(s)));

    /// <summary>
    /// The states a layer written here is drawn in when it is painted, after the page or at the window: its control's,
    /// where the nearest one around it is a <see cref="Control"/>, whose parts the layer's boxes are wherever they are
    /// drawn, as they are inside its host's element on the web (#2602). None otherwise: a pressable's hover is read from
    /// its own box, which the layer is not in.
    /// </summary>
    private static ControlScope StatesOfItsControl(in EmitState s)
    {
        Element? at = s.Node.Element;
        while (at is not null && at.Configuration is not (Control or Pressable)) at = at.Parent;
        return at?.Configuration is Control ? s.Press.Scope : default;
    }

    /// <summary>Paints the layer's fixed chrome, in the order it was written, each returning its stops, shortcuts and
    /// live regions to its place in the document.</summary>
    private void EmitFixed(in EmitState layer)
    {
        var press = layer.Press;
        var fixedChrome = press.Fixed!;
        press.Fixed = null;
        var (surface, scrolled, inHeader, collapse) =
            (press.Surface, press.SurfaceScrolled, press.InScrolledHeader, press.CollapseFraction);
        var states = press.Scope;
        press.Surface = press.Window;
        for (var i = 0; i < fixedChrome.Count; i++)
        {
            var chrome = fixedChrome[i];
            press.SurfaceScrolled = chrome.SurfaceScrolled;
            press.InScrolledHeader = chrome.InScrolledHeader;
            press.CollapseFraction = chrome.CollapseFraction;
            press.Leave(chrome.States);
            var since = chrome.State.Input.PlaceInDocument;
            Emit(chrome.State);
            var moved = chrome.State.Input.ReturnToDocument(chrome.Place, since);
            // Every later one stands after this one in the document, so each moves by what this one returned.
            for (var o = i + 1; o < fixedChrome.Count; o++)
                fixedChrome[o] = fixedChrome[o] with { Place = Plus(fixedChrome[o].Place, moved) };
        }
        (press.Surface, press.SurfaceScrolled, press.InScrolledHeader, press.CollapseFraction) =
            (surface, scrolled, inHeader, collapse);
        press.Leave(states);
    }

    /// <summary>Fixed chrome kept for the end of its layer: how it is painted, whether the surface it is written in had
    /// scrolled and whether it stands in a scrolled header, how far the collapsing header it is written in has collapsed
    /// (the fraction the web's <c>--eq-collapse</c> hands it through the document, #1558), its place in the
    /// document, and the states of the control it is a part of (<see cref="StatesOfItsControl"/>).</summary>
    internal readonly record struct FixedChrome(EmitState State, bool SurfaceScrolled, bool InScrolledHeader,
        float? CollapseFraction, InputSink.DocumentPlace Place, ControlScope States);

    /// <summary>
    /// Emits the raised children, each returning its stops and shortcuts to its place; a place after it (or at it, for
    /// a later sibling) moves by what it returned. The fixed chrome kept for the layer's end moves with them, and stays
    /// in the document's order, which is the order it is painted and returned in (#2161): what a later sibling kept
    /// (from <see cref="RaisedChild.FixedBefore"/> to <paramref name="siblingsFixed"/>) stands after the raised child
    /// and moves by what it returned, and what the raised child kept inside it goes back with it, before those.
    /// </summary>
    private void EmitRaised(EmitState inner, List<RaisedChild> raised, int siblingsFixed)
    {
        // How many entries kept inside an earlier raised child were put back before the later siblings' ones.
        var putBack = 0;
        for (var r = 0; r < raised.Count; r++)
        {
            var child = raised[r];
            var since = inner.Input.PlaceInDocument;
            var keptBefore = inner.Press.Fixed?.Count ?? 0;
            Emit(inner with { Node = child.Node });
            var moved = inner.Input.ReturnToDocument(child.Place, since);
            if (inner.Press.Fixed is { } kept)
            {
                var at = child.FixedBefore + putBack;
                for (var f = at; f < siblingsFixed + putBack; f++)
                    kept[f] = kept[f] with { Place = Plus(kept[f].Place, moved) };
                // Kept inside the raised child, at a place among what it registered, which went back to its place.
                var back = new InputSink.DocumentPlace(child.Place.Stops - since.Stops,
                    child.Place.Shortcuts - since.Shortcuts, child.Place.Lives - since.Lives);
                for (var f = keptBefore; f < kept.Count; f++)
                    kept[f] = kept[f] with { Place = Plus(kept[f].Place, back) };
                var inside = kept.Count - keptBefore;
                if (inside > 0 && keptBefore != at)
                {
                    var range = kept.GetRange(keptBefore, inside);
                    kept.RemoveRange(keptBefore, inside);
                    kept.InsertRange(at, range);
                }
                putBack += inside;
            }
            for (var o = 0; o < raised.Count; o++)
            {
                if (o == r) continue;
                var other = raised[o];
                var stops = other.Place.Stops > child.Place.Stops
                    || (other.Place.Stops == child.Place.Stops && other.Index > child.Index) ? moved.Stops : 0;
                var shortcuts = other.Place.Shortcuts > child.Place.Shortcuts
                    || (other.Place.Shortcuts == child.Place.Shortcuts && other.Index > child.Index) ? moved.Shortcuts : 0;
                var lives = other.Place.Lives > child.Place.Lives
                    || (other.Place.Lives == child.Place.Lives && other.Index > child.Index) ? moved.Lives : 0;
                raised[o] = other with
                {
                    Place = new InputSink.DocumentPlace(other.Place.Stops + stops, other.Place.Shortcuts + shortcuts,
                        other.Place.Lives + lives),
                };
            }
        }
    }

    private static InputSink.DocumentPlace Plus(InputSink.DocumentPlace place, InputSink.DocumentPlace by) =>
        new(place.Stops + by.Stops, place.Shortcuts + by.Shortcuts, place.Lives + by.Lives);

    /// <summary>A child painted after its siblings: the node, its place among them, where its stops and shortcuts
    /// belong, and how much fixed chrome the layer had kept when it was met.</summary>
    private readonly record struct RaisedChild(LayoutNode Node, int Index, InputSink.DocumentPlace Place, int FixedBefore);

    // ---- the box, and the one node that was in both halves ----------------------------------

    /// <summary>Chrome first, unclipped; then the children, confined to the rrect only if the box
    /// says so. Two halves of one decision that used to sit four hundred lines apart.</summary>
    public Nothing Visit(Box node, EmitState s)
    {
        var style = EffectiveStyle(node, s, out var motion);
        style = style with { CornerRadius = DrawnCorners(style, motion, node, s) };
        var cut = CutOf(node, style, motion, s);
        var before = s.Builder.CommandCount;
        var over = EmitStyledChrome(style, motion, node, s);
        if (cut is { } under) s.Builder.CutBorders(before, under);
        // The foreground descends to the text and icons inside that name none, in the box's state
        // (#614); a box that states none hands down the one it was given. Its look descends beside
        // it, laid over the look around it (#1577), and is not a state's: a diff changes no look.
        var inner = style.Foreground is { } foreground ? s with { Foreground = foreground } : s;
        var content = s.Node.Handed ?? ContentStyle.Merge(s.Content, node.Style.Content);
        if (!ReferenceEquals(content, s.Content)) inner = inner with { Content = content };
        // A box cut to the room its panel has (#2696) shows its content through itself, inside its border.
        if (node.Style.Clip || s.Node.ScrollRange > 0) EmitClippedBox(node, style.CornerRadius, inner); else Descend(inner);
        // A border over the box, or centred on its edge or outside it, is drawn after its content and past its clip, as CSS
        // paints an outline (#712).
        if (over is { } border)
        {
            var top = s.Builder.CommandCount;
            PaintBorder(s, s.Node.Bounds, style.CornerRadius, border);
            if (cut is { } above) s.Builder.CutBorders(top, above);
        }
        return Nothing.Value;
    }

    // ---- chrome, then the children ----------------------------------------------------------

    /// <summary>A pinned header: the pin is a position layout applied, and while the surface it pins
    /// to is scrolled the header draws its <c>ScrolledStyle</c> under its content (#506).</summary>
    public Nothing Visit(Pinned node, EmitState s)
    {
        var chrome = PinnedStyle(node, s.Press.SurfaceScrolled, out var motion);
        Border? over = null;
        var corners = CornerRadii.Zero;
        if (chrome is { } drawn)
        {
            corners = DrawnCorners(drawn, motion, box: null, s);
            over = EmitStyledChrome(drawn with { CornerRadius = corners }, motion, box: null, s);
        }
        // The header's scroll reaches every box under it, which shows its Scrolled diff (#1769), up
        // to a header nested in it, which sets its own.
        var outerScrolledHeader = s.Press.InScrolledHeader;
        s.Press.InScrolledHeader = s.Press.SurfaceScrolled;
        // How far a header that COLLAPSES has gone reaches the boxes under it, which blend into their Collapsed look (#1558).
        // One that collapses nothing publishes none and leaves the one around it in force: the toolbar of a bar is such a
        // header, and its boxes follow the bar.
        var outerCollapse = s.Press.CollapseFraction;
        if (s.Node.CollapseFraction is { } collapse) s.Press.CollapseFraction = collapse;
        // The scrolled diff's foreground descends like a box's, as the web writes it as `color` (#614).
        Descend(chrome?.Foreground is { } foreground ? s with { Foreground = foreground } : s);
        if (over is { } border) PaintBorder(s, s.Node.Bounds, corners, border);
        s.Press.CollapseFraction = outerCollapse;
        s.Press.InScrolledHeader = outerScrolledHeader;
        return Nothing.Value;
    }

    /// <summary>A flex container is chrome only when it declares a background; otherwise it is pure
    /// geometry that layout already resolved.</summary>
    public Nothing Visit(Row node, EmitState s) => FlexThenChildren(node, s);

    /// <inheritdoc cref="Visit(Row, EmitState)"/>
    public Nothing Visit(Column node, EmitState s) => FlexThenChildren(node, s);

    private Nothing FlexThenChildren(FlexNode node, EmitState s)
    {
        if (node.Background is not null) EmitFlexBackground(node, s);
        // With a corner and no fill it has that corner all the same, which a browser's ring follows.
        if (node.Background is not null || !node.CornerRadius.IsZero) PlaceRing(s, node.CornerRadius);
        Descend(s);
        return Nothing.Value;
    }

    public Nothing Visit(Text node, EmitState s) { EmitTextNode(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(TextEntry node, EmitState s) { EmitTextEntry(node, s); Descend(s); return Nothing.Value; }
    /// <summary>The code, then its caret, then what the surface offers at the caret (its second
    /// child, when it has options) and its notes: over the caret, and registered last, so a press on a row
    /// of the list lands on the row and not on the code under it. The hit regions its notes hold are
    /// recorded (<see cref="CodeNoteLayer"/>), so a note covers a control painted before it.</summary>
    public Nothing Visit(CodeSurface node, EmitState s)
    {
        var code = s.Input.CodeCount;
        EmitCode(node, s);
        var registered = s.Input.CodeCount > code;
        var children = s.Node.Children;
        // What the surface draws is consumed with the field (SemanticsVisitor.Visit(CodeSurface)), so a control drawn in
        // it, a fold's placeholder or a line's number, is no Tab stop either (#2434), as on the web: a pointer still
        // presses it, and the keyboard reaches what it reveals through the surface, as the caret opens a fold.
        if (children.Count > 0) Emit(s with { Node = children[0], Input = s.Input.WithoutFocusStops() });
        EmitCodeCaret(node, s);
        var firstNote = node.Options is not null ? 2 : 1;
        for (var i = 1; i < Math.Min(firstNote, children.Count); i++) Emit(s with { Node = children[i] });
        var firstHit = s.Input.HitCount;
        for (var i = firstNote; i < children.Count; i++) Emit(s with { Node = children[i] });
        if (registered && children.Count > firstNote) s.Input.Add(new CodeNoteLayer(code, firstHit, s.Input.HitCount));
        return Nothing.Value;
    }
    public Nothing Visit(Image node, EmitState s) { EmitImageNode(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(CameraPreview node, EmitState s) { EmitCamera(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(Icon node, EmitState s) { EmitIcon(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(Vector node, EmitState s) { EmitVector(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(Drawing node, EmitState s) { EmitDrawing(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(Canvas node, EmitState s) { EmitCanvas(node, s); Descend(s); return Nothing.Value; }
    public Nothing Visit(Spinner node, EmitState s) { EmitSpinnerNode(node, s); Descend(s); return Nothing.Value; }
    // EmitPressable descends ITSELF, like the other three controls that are one stop for what
    // they hold — the sink it descends with is part of the decision, so it cannot live here.
    public Nothing Visit(Pressable node, EmitState s) { EmitPressable(node, s); return Nothing.Value; }
    public Nothing Visit(Hoverable node, EmitState s) { EmitHoverable(node, s); Descend(s); return Nothing.Value; }
    // Registers where it was drawn, for the host to answer files carried over the window by (#1216).
    public Nothing Visit(DropTarget node, EmitState s) { EmitDropTarget(node, s); return Nothing.Value; }
    // Registers where it was drawn, for the host to answer a request for its menu by (#1531).
    public Nothing Visit(ContextTarget node, EmitState s) { EmitContextTarget(node, s); return Nothing.Value; }

    // A listener draws nothing and registers nothing of its own: the walk records it as a pointer target (#1562).
    public Nothing Visit(Listener node, EmitState s) { Descend(s); return Nothing.Value; }

    // A detector draws nothing and registers nothing of its own (#1563): the walk records it as a pointer target, by
    // which the host offers a pointer that goes down on it to its recognizers.
    public Nothing Visit(RawGestureDetector node, EmitState s) { Descend(s); return Nothing.Value; }

    // The focus nodes draw nothing: the child is what is drawn. What they register is the chain of nodes the stops under
    // them stand under, and a stop of their own for a child with none (#1897).
    public Nothing Visit(Focus node, EmitState s) { EmitFocus(node, s); return Nothing.Value; }

    public Nothing Visit(FocusScope node, EmitState s) { EmitFocusScope(node, s); return Nothing.Value; }

    // Each registers where it was drawn for the host to carry an item by, and a carried item is dimmed in
    // its place under the copy that follows the pointer (#1537).
    public Nothing Visit(Sortable node, EmitState s) { EmitSortable(node, s); return Nothing.Value; }
    public Nothing Visit(SortableItem node, EmitState s) { EmitSortableItem(node, s); return Nothing.Value; }
    // An area items are carried over and its items register where they were drawn, and a carried item is dimmed in its
    // place under the copy that follows the pointer (#2117).
    public Nothing Visit(DropZone node, EmitState s) { EmitDropZone(node, s); return Nothing.Value; }
    public Nothing Visit(DragItem node, EmitState s) { EmitDragItem(node, s); return Nothing.Value; }
    public Nothing Visit(Shortcut node, EmitState s) { EmitShortcut(node, s); Descend(s); return Nothing.Value; }

    // ---- nodes that descend themselves, because HOW they descend is the point -----------------

    public Nothing Visit(Simulated node, EmitState s) { EmitSimulated(node, s); return Nothing.Value; }
    public Nothing Visit(OpacityMask node, EmitState s) { EmitOpacityMask(node, s); return Nothing.Value; }
    public Nothing Visit(Primitives.InView node, EmitState s) { EmitInView(node, s); return Nothing.Value; }
    public Nothing Visit(Measured node, EmitState s) { EmitMeasured(node, s); return Nothing.Value; }
    public Nothing Visit(Adjustable node, EmitState s) { EmitAdjustable(node, s); return Nothing.Value; }
    // A Progress paints nothing of its own and takes no focus — it is a name and a number over
    // whatever its child draws, so the emit walk simply carries on through it.
    public Nothing Visit(Progress node, EmitState s) { Descend(s); return Nothing.Value; }
    // A LiveRegion paints nothing either: it is a mark the platform's accessibility layer reads, and
    // the paint walk has no business with it. It is RECORDED here all the same, because this walk
    // runs exactly once per frame and the announcement diff needs that cadence — the semantics walk
    // is on demand, so posting from there would fire once per bridge query instead of once per
    // change. Recording is two fields and a list add; the subtree is not read until something
    // asks whether it changed.
    public Nothing Visit(LiveRegion node, EmitState s)
    {
        s.Input.Add(new LiveRegionMark(PositionOf(s.Node), node.Label ?? "", node.Urgency, s.Node));
        Descend(s);
        return Nothing.Value;
    }
    // A Group paints nothing and takes no focus: it is a name the semantics walk reads, and the paint
    // walk carries on through it.
    public Nothing Visit(Group node, EmitState s) { Descend(s); return Nothing.Value; }

    public Nothing Visit(Control node, EmitState s) { EmitControl(s); return Nothing.Value; }
    // The semantics wrappers paint nothing and take no focus either: what they change is what the
    // semantics walk says, and a control inside keeps its press and its Tab stop.
    public Nothing Visit(MergeSemantics node, EmitState s) { Descend(s); return Nothing.Value; }
    public Nothing Visit(ExcludeSemantics node, EmitState s) { Descend(s); return Nothing.Value; }
    // The parts that name and describe a nameable paint nothing and take no focus: the semantics walk reads them.
    public Nothing Visit(LabelPart node, EmitState s) { Descend(s); return Nothing.Value; }
    public Nothing Visit(DescriptionPart node, EmitState s) { Descend(s); return Nothing.Value; }
    // The child a border makes way for paints what it holds; the box that claims it reads where it was laid out (#3011).
    public Nothing Visit(BorderCutout node, EmitState s) { Descend(s); return Nothing.Value; }
    // A part named by its author paints what it holds and takes no focus: its name is the semantics walk's (#1935).
    public Nothing Visit(Semantics node, EmitState s) { Descend(s); return Nothing.Value; }
    public Nothing Visit(ScrollView node, EmitState s) { EmitScrollView(node, s); return Nothing.Value; }
    public Nothing Visit(SheetSurface node, EmitState s) { EmitSheet(node, s); return Nothing.Value; }
    public Nothing Visit(Overlay node, EmitState s) { EmitOverlay(node, s); return Nothing.Value; }
    public Nothing Visit(Anchored node, EmitState s) { EmitAnchored(node, s); return Nothing.Value; }
    public Nothing Visit(LoopMotion node, EmitState s) { EmitLoopMotion(node, s); return Nothing.Value; }
    public Nothing Visit(Link node, EmitState s) { EmitLink(node, s); return Nothing.Value; }
    public Nothing Visit(Presence node, EmitState s) { EmitPresence(node, s); return Nothing.Value; }

    /// <summary>A drag surface only registers with a position, which keeps its drag; without one
    /// there is nothing for the host to route to, and the node is just its children.</summary>
    public Nothing Visit(Draggable node, EmitState s) => DragThenChildren(s);

    /// <inheritdoc cref="Visit(Draggable, EmitState)"/>
    public Nothing Visit(DragDismiss node, EmitState s) => DragThenChildren(s);

    private Nothing DragThenChildren(EmitState s)
    {
        if (s.Node.Element is { } at) EmitDrag(s, at); else Descend(s);
        return Nothing.Value;
    }

    // ---- nothing left to draw ------------------------------------------------------------------
    //
    // The ten below were an array of exemption STRINGS in `VocabularyCoverageTests` until this
    // slice, with one sentence covering all of them. They have three different standings, which an
    // array of names could not show and a door can:
    //
    //   * resolved into geometry — layout turned the positioner into the bounds its child now
    //     carries, so there is nothing of the node itself left to paint. Its children are the
    //     picture, which is what `Descend` says.
    //   * cannot cross — a WebFrame embeds a document, and there is no browser behind a Photon
    //     surface. `SemanticsVisitor` says the same thing in one word (`EscapeHatch`).
    //   * a COMPOSITE — one stop for the whole thing and the cells inside it pointer-only, which is
    //     what Adjustable has always done here. Navigable was the third standing until #248, "not
    //     written": the web realizer laid its declared rows out as a grid and Photon had never
    //     painted them. Both halves landed together, because rows that lay out without a composite
    //     stop make a month 31 Tab presses.

    /// <summary>Resolved into geometry: the variant IS this node by the time paint runs.</summary>
    public Nothing Visit(AdaptiveNode node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>The builder's child, which the layout built and measured: the node draws nothing of its own.</summary>
    public Nothing Visit(LayoutBuilder node, EmitState s) { Descend(s); return Nothing.Value; }
    public Nothing Visit(AnimatedBuilder node, EmitState s) { EmitAnimated(node, s); return Nothing.Value; }
    public Nothing Visit(CustomMultiChildLayout node, EmitState s) { Descend(s); return Nothing.Value; }
    public Nothing Visit(CustomSingleChildLayout node, EmitState s) { Descend(s); return Nothing.Value; }
    public Nothing Visit(LayoutId node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>Resolved into geometry: a weight the flex pass already spent.</summary>
    public Nothing Visit(Flexible node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>Resolved into geometry: the cells carry their own bounds.</summary>
    public Nothing Visit(Grid node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>Resolved into geometry: in-flow is where the child already is.</summary>
    public Nothing Visit(InFlow node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>Resolved into geometry: a contract with a Stack, settled before paint. But a panel with no box of its own,
    /// cut to the room it has (#2696), shows through the node that places it.</summary>
    public Nothing Visit(Positioned node, EmitState s)
    {
        if (s.Node.ScrollRange > 0) EmitThrough(new RRect(s.Node.Bounds), s); else Descend(s);
        return Nothing.Value;
    }

    /// <summary>Resolved into geometry: the insets are already in the child's bounds.</summary>
    public Nothing Visit(SafeArea node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>Resolved into geometry: space, which is drawn by not drawing.</summary>
    public Nothing Visit(Spacer node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>Resolved into geometry: layering is the order the children are walked in.</summary>
    public Nothing Visit(Stack node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>A COMPOSITE: one focus stop for the whole grid, and the cells inside it pointer-only
    /// (<see cref="EmitNavigable"/>). The rows it walks are the ones the measure pass lays out — this
    /// arm painted nothing at all while they did not (#248).</summary>
    public Nothing Visit(Navigable node, EmitState s) { EmitNavigable(node, s); return Nothing.Value; }

    /// <summary>CANNOT CROSS. It embeds a document, and there is no browser behind a Photon
    /// surface — the DOM escape hatch, settled rather than pending.</summary>
    public Nothing Visit(WebFrame node, EmitState s) { Descend(s); return Nothing.Value; }

    /// <summary>
    /// A LAYOUT-TRANSPARENT WRAPPER, and it arrives constantly. <c>MeasureComponent</c> expands the
    /// component through <c>ExpandContained</c> and hands the result to <c>MeasureWrapper</c>, which
    /// builds the <c>LayoutNode</c> with the COMPONENT as its <c>Source</c> and ADOPTS the built
    /// subtree beneath it. So a component node reaches this walk on every frame that has one, sized
    /// to its child, and its children are the picture — which is what <see cref="Descend"/> says.
    ///
    /// <para>
    /// THIS DOC SAID "CANNOT ARRIVE" AND WAS WRONG. Review challenged it and the probe settled it:
    /// making this door throw fails 428 of the 1,237 Photon tests. The claim was reasoned from
    /// `UiComponent` appearing nowhere in the old `PhotonRealizer.cs` — which is true, and means
    /// only that the default <c>foreach</c> answered for it, exactly as it did for the eleven
    /// positioners. Absent from the source is not absent from the walk.
    /// </para>
    ///
    /// <para>
    /// It is still the TWELFTH the exemption array could not name: the array listed eleven, and the
    /// pin asked its question only of non-abstract nodes, so this one was outside the question. A
    /// door has no such limit.
    /// </para>
    /// </summary>
    public Nothing Visit(UiComponent node, EmitState s) { Descend(s); return Nothing.Value; }
    /// <summary>A value for a subtree paints its child; a <see cref="Theme"/> paints it in its section, its
    /// faces (#2300) and the colours no component names (#2310, #2311).</summary>
    public Nothing Visit(InheritedComponent node, EmitState s)
    {
        Descend(node is Theme theme ? s with { Section = theme.Value } : s);
        return Nothing.Value;
    }
}
