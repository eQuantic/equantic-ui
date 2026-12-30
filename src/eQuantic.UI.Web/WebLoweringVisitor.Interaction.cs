using System.Globalization;
using System.Linq;

using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Interaction and motion — the words a reader can do something with, and the ones that move on
/// their own. Three of them (<c>Simulated</c>, <c>InFlow</c>, <c>InView</c>) lower to whatever their
/// child lowers to while changing what that child is built AGAINST, which is why they sit beside the
/// state they set rather than beside elements they never emit.
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>
    /// The class every pressable carries, enabled or not, whose rule in the theme's stylesheet neutralizes the
    /// user agent's button (#2283): the TypeScript twin writes the same name (<c>PRESSABLE_RESET</c>).
    /// </summary>
    internal const string PressableReset = "eq-press";

    /// <summary>
    /// The class of a press that holds one control and nothing else, one no wider than its content, whose rule makes the
    /// press as wide as that control (#2763):
    /// the TypeScript twin writes the same name (<c>PRESSABLE_AROUND</c>).
    /// </summary>
    internal const string PressableAround = "eq-press-around";

    /// <summary>
    /// Draws the subtree in the given states. The web cannot force <c>:hover</c> or
    /// <c>:focus-visible</c> from CSS — nothing can, which is the point of the pseudo-class — so
    /// the diffs those rules carry are folded into the BASE style instead. What the reader sees is
    /// what a real hover would produce, because it is the same declarations.
    /// </summary>
    private HtmlElement? LowerSimulated(Simulated simulated,
        bool? horizontalAxis)
    {
        var previous = _simulated;
        var previousInControl = _inControl;
        // Nested previews COMBINE rather than replace: a hovered card containing a pressed button
        // is two nodes, and the inner one must not turn the outer's hover off.
        _simulated = previous | simulated.State;
        _inControl = false;
        try
        {
            return Lower(simulated.Child, horizontalAxis, LoweringPath.Child);
        }
        finally
        {
            _simulated = previous;
            _inControl = previousInControl;
        }
    }

    /// <summary>
    /// The in-flow intent, for the child's BUILDS. The overlay reads it in its own Build — that is the
    /// only moment the answer can change anything, because by the time a tree exists the scrim and the
    /// layer are already in it. A position answers it from the tree; a tree drawn without positions
    /// builds the child's components with a context that says so, and no ambient channel is armed
    /// (#1395).
    /// </summary>
    private HtmlElement? LowerInFlow(InFlow inFlow, bool? horizontalAxis)
    {
        if (_frame is not null || _context.InFlow) return Lower(inFlow.Child, horizontalAxis, LoweringPath.Child);
        var outer = _context;
        _context = new ComponentContext(outer.Theme, outer.TypeScale, outer.Density, _measurer.Measure, outer.Route, inFlow: true,
            reducedMotion: outer.ReducedMotion, appMode: outer.AppMode);
        try
        {
            return Lower(inFlow.Child, horizontalAxis, LoweringPath.Child);
        }
        finally
        {
            _context = outer;
        }
    }

    /// <summary>
    /// A layout-transparent wrapper the runtime observes. The declaration rides a stable path the
    /// client picks up after the pass mounts — the same shape ScrollView's viewport reporting uses,
    /// because the answer is not knowable until layout has happened.
    /// </summary>
    private HtmlElement? LowerInView(InView inView, bool? horizontalAxis)
    {
        var child = Lower(inView.Child, horizontalAxis, LoweringPath.Child);
        if (child is null) return null;

        var wrapper = new RealizedElement("div")
        {
            // display:contents — the wrapper reports, it does not lay out. A div in the flow would
            // break the grid or flex the child was written to sit in.
            //
            // The OBSERVER marker is stamped by the client, which is the only side that can watch
            // anything; the server emits the same element so the two trees have the same shape and
            // hydration is an attribute diff rather than a replaced subtree (the same split
            // ScrollView's viewport reporting uses).
            Style = new HtmlStyle { Display = Display.Contents },
        };
        wrapper.Children.Add(child);
        return wrapper;
    }
    /// <summary>
    /// A child whose size the runtime reports (#2067): a div that passes the child's fill and cap through, as a
    /// Hoverable's does, and is no target of the pointer. It draws a box, unlike an InView's wrapper, because a child
    /// may draw none or be inline, and the browser reports no size for either. The marker the runtime finds it by is
    /// the client's alone: the server has no layout to report, so hydration is an attribute diff.
    /// </summary>
    private HtmlElement LowerMeasured(Measured measured)
    {
        var fills = Fills(measured.Child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(CapsAt(measured.Child)),
                Height = fills.Height ? "100%" : null,
            },
        };
        if (Lower(measured.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// A value that moves (#1559): a wrapper that draws no box around the child built for the value the node appears
    /// at, which the runtime keeps in step with the value by lowering the builder's answer again on each frame and
    /// reconciling it under this element. The wrapper is always written, even around nothing, so a child that comes
    /// and goes has an element to come and go in. The runtime stamps the marker it finds the wrapper by, as the
    /// in-view observer's is stamped, so hydration is an attribute diff.
    /// </summary>
    private HtmlElement LowerAnimated(AnimatedBuilder node, bool? horizontalAxis)
    {
        var shown = _frame?.ShowBuilt(node) ?? node.Builder(node.ArrivalValue);
        var wrapper = new RealizedElement("div") { Style = new HtmlStyle { Display = Display.Contents } };
        if (Lower(shown, horizontalAxis, LoweringPath.Child) is { } child) wrapper.Children.Add(child);
        return wrapper;
    }

    /// <summary>
    /// Spec S8: the binding is MARKED on the child's root (<c>data-eq-shortcut</c>) and the runtime's
    /// window controller dispatches to it — SSR has no key events, so the marker is the whole
    /// server-side contract (and it keeps the SSR/hydration DOM identical to the TS lowering).
    /// </summary>
    private HtmlElement? LowerShortcut(Shortcut shortcut, bool? horizontalAxis)
    {
        if (Lower(shortcut.Child, horizontalAxis, LoweringPath.Child) is not { } child) return null;
        // A chord that is not enabled binds nothing: no marker, as the TS twin writes none.
        if (!shortcut.Enabled) return child;
        if (child is RealizedElement realized)
        {
            realized.RawAttributes ??= new Dictionary<string, string>();
            // NESTED shortcuts share one child root (a dialog binds Esc, ↑, ↓ and ↵ around the same
            // subtree) — the marker lists them all rather than the outermost overwriting the rest.
            var chord = ChordId(shortcut.Chord);
            realized.RawAttributes["data-eq-shortcut"] =
                realized.RawAttributes.TryGetValue("data-eq-shortcut", out var existing) && existing.Length > 0
                    ? $"{existing} {chord}"
                    : chord;
        }
        return child;
    }

    /// <summary>The chord's wire form — <c>command+shift+k</c>, modifiers in a FIXED order so both
    /// realizers and the runtime controller compare the same string.</summary>
    internal string ChordId(KeyChord chord)
    {
        var parts = new List<string>(4);
        if (chord.Modifiers.HasFlag(KeyModifiers.Command)) parts.Add("command");
        if (chord.Modifiers.HasFlag(KeyModifiers.Control)) parts.Add("control");
        if (chord.Modifiers.HasFlag(KeyModifiers.Alt)) parts.Add("alt");
        if (chord.Modifiers.HasFlag(KeyModifiers.Shift)) parts.Add("shift");
        parts.Add(chord.Key.ToLowerInvariant());
        return string.Join("+", parts);
    }
    /// <summary>
    /// The TS twin's SSR half: the same markup, and the keydown DECLARED as the twin installs it (#1538),
    /// as a navigable's is: the server never dispatches a key, so it does not run here, but the lowered
    /// tree is what the parity net compares, and one that said "no handler" could not notice the client
    /// losing it. One focusable wrapper is the control's whole Tab presence.
    /// </summary>
    private HtmlElement LowerAdjustable(Adjustable adjustable)
    {
        // ARIA pairs the role with the value, so BOTH halves are derived here rather than copied:
        // the value is a SLIDER's or a SEPARATOR's and no other role's, and one that has none is not
        // either.
        var adjustableValue = adjustable.Role is AdjustableRole.Slider or AdjustableRole.Separator
            ? adjustable.Value
            : null;
        var attributes = new Dictionary<string, string>
        {
            ["role"] = AriaRole(adjustable.Role, adjustableValue),
            ["tabindex"] = "0",
        };
        var element = SemanticsHost(adjustable.Child, attributes, adjustable.Label, takesPointer: true);
        if (AriaOrientation(adjustable, adjustableValue) is { } orientation)
            attributes["aria-orientation"] = orientation;
        // The VALUE, for a role that has one (spec C7). role="slider" REQUIRES aria-valuenow, so the
        // host emitted invalid ARIA until this existed — a name and no number. The bounds go with it
        // or the number is read against ARIA's own 0-100 default, which no slider here uses.
        if (adjustableValue is { } value)
        {
            attributes["aria-valuenow"] = TokenCss.Number(value.Now);
            attributes["aria-valuemin"] = TokenCss.Number(value.Min);
            attributes["aria-valuemax"] = TokenCss.Number(value.Max);
            // INSIDE the gate, unlike the Progress arm below, and the asymmetry is the point.
            // aria-valuetext REPLACES the number for a reader — on a bar that legitimately has no
            // number (indeterminate) the words are all there is, but an Adjustable with no value is
            // a TABLIST, a RADIOGROUP, or a slider or separator announced as the group it then is,
            // none of which reports a range at all.
            // Words there would describe a value the host never claims to have, and the native
            // visitor agrees: it announces neither unless the role is Slider.
            if (adjustable.ValueText is { Length: > 0 } spoken)
                attributes["aria-valuetext"] = spoken;
        }
        // The arrows the twin answers (lowerAdjustable), from the one table Photon reads too (AdjustableKeys):
        // a slider's or a separator's vertical axis is VALUE (up increases), a radio group's or tab list's is
        // READING ORDER (down is next).
        var role = adjustable.Role;
        var onAdjust = adjustable.OnAdjust;
        // The horizontal arrows are next and previous in the direction the element reads in, which the
        // browser's handler reads from the nearest [dir] at the key and this one names from where it was
        // lowered (_direction). ArrowUp and ArrowDown do not depend on it.
        var reads = _direction;
        element.OnKeyDown = key =>
        {
            if (AdjustableKeys.Step(key.Key, role, reads) is { } step) onAdjust(step);
        };
        if (Lower(adjustable.Child, null, LoweringPath.Child) is { } child) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// The web twin of the progress semantics (spec B14): one host carrying
    /// <c>role="progressbar"</c>, its name, and how far along it is. No tab index and no handler —
    /// nothing here is operable, which is the whole difference from <c>LowerAdjustable</c> above.
    /// <para>
    /// An INDETERMINATE bar keeps the role and omits <c>aria-valuenow</c>, which is ARIA's own rule
    /// and reads as "in progress, amount unknown". Note this is the INVERSE of the slider: there a
    /// missing value means the node is not a slider and the role is withheld; here a missing value
    /// is a state the role exists to report. Two rules that look alike and are not, so they are
    /// written out rather than shared.
    /// </para>
    /// <para>SSR half: the same markup either way — there is no handler to leave out.</para>
    /// </summary>
    private HtmlElement LowerProgress(Progress progress)
    {
        var attributes = new Dictionary<string, string> { ["role"] = "progressbar" };
        var element = SemanticsHost(progress.Child, attributes, progress.Label, takesPointer: false);
        if (progress.Value is { } value)
        {
            attributes["aria-valuenow"] = TokenCss.Number(value.Now);
            attributes["aria-valuemin"] = TokenCss.Number(value.Min);
            attributes["aria-valuemax"] = TokenCss.Number(value.Max);
        }
        // An INDETERMINATE bar has no aria-valuenow and may still have words — and that is the case
        // where they matter most, because there is no number for a reader to fall back on. They used
        // to be read from inside the value, so "Estimating time remaining" was dropped exactly when
        // it was the only thing the bar could say (#243).
        if (progress.ValueText is { Length: > 0 } spoken)
            attributes["aria-valuetext"] = spoken;
        if (Lower(progress.Child, null, LoweringPath.Child) is { } child) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// LIVE REGION semantics (TS twin: lowerLiveRegion): one host the platform WATCHES, so a change
    /// inside it is announced wherever the user is, without moving focus.
    /// <para>
    /// <c>role</c> and <c>aria-live</c> are set TOGETHER and neither is redundant. The role is what
    /// a reader reports the region as; the live value is what makes it watched. `role="alert"` does
    /// imply assertive in the ARIA spec, but implementations have historically disagreed about
    /// whether an alert added to the DOM after load is announced at all, and the pairing is what
    /// every practical guide recommends — so this states both rather than relying on the implication.
    /// </para>
    /// </summary>
    private HtmlElement LowerLiveRegion(LiveRegion live)
    {
        var assertive = live.Urgency == LiveRegionUrgency.Assertive;
        var element = SemanticsHost(
            live.Child,
            new Dictionary<string, string>
            {
                ["role"] = assertive ? "alert" : "status",
                ["aria-live"] = assertive ? "assertive" : "polite",
                // The region is announced as a WHOLE when any part of it changes. Without this a
                // reader reads only the changed node, so a banner whose title and body both change
                // is announced as a fragment of itself.
                ["aria-atomic"] = "true",
            },
            live.Label,
            takesPointer: false);
        if (Lower(live.Child, null, LoweringPath.Child) is { } child) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// A LABELLED GROUP (TS twin: lowerGroup): one <c>role="group"</c> host a reader names by its
    /// <c>aria-label</c> and then walks into — inside a listbox, the APG's grouped options. No label,
    /// no <c>aria-label</c>, the <see cref="LowerLiveRegion"/> rule. The host is
    /// <see cref="SemanticsHost"/>'s, like every role-bearing wrapper's.
    /// </summary>
    private HtmlElement LowerGroup(Group group)
    {
        var element = SemanticsHost(
            group.Child, new Dictionary<string, string> { ["role"] = "group" }, group.Label, takesPointer: false);
        if (Lower(group.Child, null, LoweringPath.Child) is { } child) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// What the host ANNOUNCES itself as — DERIVED from the role and the value together rather than
    /// copied from <see cref="Adjustable.Role"/>, because the pairing is ARIA's rule and this is the
    /// one place in the SDK that speaks ARIA.
    /// <para>
    /// <c>role="slider"</c> REQUIRES <c>aria-valuenow</c>. A node that asks for the slider role and
    /// carries no value cannot be given it: the combination is invalid, and a reader meeting it
    /// behaves however it likes — some announce a position of zero, some announce none. So a
    /// value-less slider announces <c>group</c>, which is what it actually is: a focusable container
    /// the arrows adjust, with no position of its own. The role the caller asked for is honoured
    /// wherever ARIA allows it to be, and never where it would be a lie.
    /// </para>
    /// <para>
    /// Deriving it HERE is what makes the rule unoutrunnable. The component library is not the only
    /// way an Adjustable is built, and a guard that enumerates components leaves
    /// <c>new Adjustable(child, onAdjust)</c> and <c>UI.Adjustable(...)</c> free to emit the invalid
    /// pair — which is exactly what they did. The TS twin derives it the same way
    /// (<c>lowerAdjustable</c> in lowering/interaction.ts).
    /// </para>
    /// </summary>
    private static string AriaRole(AdjustableRole role, RangeValue? value) => role switch
    {
        AdjustableRole.Tablist => "tablist",
        AdjustableRole.Radiogroup => "radiogroup",
        _ when value is null => "group",
        AdjustableRole.Separator => "separator",
        _ => "slider",
    };

    /// <summary>
    /// The orientation a reader hears (#1538), for the two roles that have one and only when the host IS
    /// that role (a value-less one is a group, which has none). A separator is the LINE between two
    /// things, so it lies across the axis it moves on, and ARIA's default for it is horizontal: it is
    /// always written. A slider lies along its axis and ARIA's default for it is horizontal too, so a
    /// horizontal slider writes nothing, as every slider wrote before (TS twin: lowerAdjustable).
    /// </summary>
    private static string? AriaOrientation(Adjustable adjustable, RangeValue? value) =>
        value is null ? null
        : adjustable.Role == AdjustableRole.Separator
            ? adjustable.Axis == DragAxis.Horizontal ? "vertical" : "horizontal"
        : adjustable.Axis == DragAxis.Vertical ? "vertical" : null;

    /// <summary>
    /// The 2-D composite (TS twin: lowerNavigable). One focusable host carrying the grid role and
    /// the name, and one ROW per declared row — <c>display:contents</c>, so the row exists for
    /// assistive tech and not for layout: the caller's Grid or Column keeps laying the cells out
    /// exactly as it did. A grid whose cells are not inside rows is an invalid tree, which is why
    /// the rows are structural here rather than left to the caller's markup.
    /// <para>SSR half: the same markup, no handler — keydown only exists client-side, exactly as
    /// Pressable's click does.</para>
    /// </summary>
    private HtmlElement LowerNavigable(Navigable navigable)
    {
        // A TREE's rows are its visible items, and a tree must not hold rows (#1529): the items are
        // lowered as they are and numbered by the same walk, under the same id scheme.
        var tree = navigable.Role == NavigableRole.Tree;
        var element = new RealizedElement("div")
        {
            RawAttributes = new Dictionary<string, string>
            {
                ["role"] = tree ? "tree" : "grid",
                ["tabindex"] = "0",
            },
        };
        if (navigable.Label is { Length: > 0 } gridLabel) element.RawAttributes["aria-label"] = gridLabel;
        // The keyboard, DECLARED here as well as installed by the client twin. The server never
        // dispatches a key, so this delegate does not run — but the lowered tree is what the
        // parity net compares, and a fixture that says "no handler" cannot notice the client
        // losing one. NavigableKeys is the same table the TS half reads, cross-pinned.
        // Text search rides the same handler: a printable character with no modifier but Shift, never
        // Space (the TS twin reads the same rule, and Photon's TextInput the characters themselves).
        var onTextSearch = navigable.OnTextSearch;
        // The direction this grid reads in: the table says which move an ArrowLeft is (NavigableKeys).
        var reads = _direction;
        if (navigable.OnMove is { } onMove)
            element.OnKeyDown = key =>
            {
                if (NavigableKeys.Move(key.Key, key.ShiftKey, reads) is { } move) onMove(move);
                else if (onTextSearch is not null && IsTextSearch(key)) onTextSearch(key.Key);
            };
        // Ids are scoped to THIS grid: two calendars on one page would otherwise both call their
        // cells eq-cell-1-1, which is a duplicate id and an activedescendant that may resolve into
        // the wrong grid. The scope is the grid's place in the tree, which both producers follow the
        // same way, so the server's first pass and hydration write the same ids (#1115).
        var scope = LoweringPath.Scope(_path);
        if (navigable.ActiveCell is { } active)
            element.RawAttributes["aria-activedescendant"] = NavigableCellId(scope, active.Row, active.Item);

        for (var index = 0; index < navigable.Rows.Count; index++)
        {
            if (tree)
            {
                if (Lower(navigable.Rows[index], null, LoweringPath.Item(index)) is not { } itemRow) continue;
                var position = 0;
                NumberCells(itemRow, "treeitem", scope, index, ref position);
                element.Children.Add(itemRow);
                continue;
            }
            var row = new RealizedElement("div")
            {
                // Transparent to layout: the row is an accessibility fact, not a box.
                Style = new HtmlStyle { Display = Display.Contents },
                RawAttributes = new Dictionary<string, string> { ["role"] = "row" },
            };
            if (Lower(navigable.Rows[index], null, LoweringPath.Item(index)) is { } lowered)
            {
                row.Children.Add(lowered);
                // The wrapper is the sibling the browser's reconciler matches, so it carries the row's key (#2566).
                CarryKey(navigable.Rows[index], row);
                if (navigable.HasHeaderRow && index == 0) MarkColumnHeaders(lowered);
            }
            // The cells are IDENTIFIED — an aria-activedescendant pointing at an id nothing
            // carries is a dangling reference, which reads to assistive tech as no focus at all.
            var item = 0;
            if (!(navigable.HasHeaderRow && index == 0)) NumberCells(row, "gridcell", scope, index, ref item);
            element.Children.Add(row);
        }
        return element;
    }

    /// <summary>Walks one lowered row and ids every cell of the composite's kind (a grid's gridcells, a
    /// tree's treeitems) in tree order — the id the host's aria-activedescendant points at, built the
    /// same way by the TS twin. A grid or a tree inside it numbered its own cells, which its own active
    /// descendant names: the walk stops there (a date field's calendar, open in a cell).</summary>
    private void NumberCells(HtmlElement element, string role, string scope, int row, ref int item)
    {
        if (element.Role == role)
        {
            element.Id = NavigableCellId(scope, row, item);
            item++;
        }
        if (IsComposite(element)) return;
        foreach (var child in element.Children)
            if (child is HtmlElement childElement)
                NumberCells(childElement, role, scope, row, ref item);
    }

    /// <summary>Whether <paramref name="element"/> is the host of a grid or a tree, a <c>Navigable</c>'s or a
    /// table view's (TS twin: <c>isComposite</c>).</summary>
    private static bool IsComposite(HtmlElement element) =>
        (element.Role ?? (element as RealizedElement)?.RawAttributes?.GetValueOrDefault("role")) is "grid" or "tree";

    /// <summary>Whether a key press is a character a composite searches with (TS twin:
    /// <c>isTextSearch</c>): one printable character, no modifier but Shift, and never Space, which is a
    /// key of its own.</summary>
    private static bool IsTextSearch(KeyboardEventArgs key) =>
        key.Key.Length == 1 && key.Key != " " && !key.CtrlKey && !key.MetaKey && !key.AltKey;

    /// <summary>The header row's cells NAME their columns (design system C15: the day names).
    /// They are the row content's DIRECT children — whatever the caller laid out, one element per
    /// column — so the rule is structural rather than a guess about what a header looks like.</summary>
    private void MarkColumnHeaders(HtmlElement rowContent)
    {
        foreach (var child in rowContent.Children)
            if (child is HtmlElement cell)
                cell.Role = "columnheader";
    }

    /// <summary>The id a cell answers to for <c>aria-activedescendant</c> — the TS twin builds the
    /// same string, or the attribute points at nothing.</summary>
    internal string NavigableCellId(string scope, int row, int item) =>
        $"eq-cell-{scope}-{row}-{item}";
    /// <summary>
    /// A subtree faded along a gradient (#1938): ONE wrapper <c>div</c> carrying <c>mask-image</c>, the child inside
    /// it. The browser composites the wrapper's subtree as a group and multiplies it by the mask's alpha, cuts what
    /// overflows the wrapper's border box, and hit-tests as it would without the mask, which is what Photon does.
    /// A mask makes the wrapper a stacking context, as <c>opacity</c> below 1 does, so inside a Stack the cell's own
    /// z-index is what orders it.
    /// <para>
    /// The wrapper stands in for its child in the parent's layout, so it carries the whole width contract: the
    /// 100% of a Fill child and its cap, as a Hoverable does (TS twin: <c>lowerOpacityMask</c>). It writes the mask's
    /// RESOLVED stops (<see cref="OpacityGradientCss"/>).
    /// </para>
    /// </summary>
    private HtmlElement LowerOpacityMask(OpacityMask opacityMask)
    {
        var child = Lower(opacityMask.Child, horizontalAxis: null, LoweringPath.Child);
        var style = InPlaceOf(opacityMask.Child, child);
        style.MaskImage = opacityMask.Gradient.Accept(OpacityGradientCss.Instance, Nothing.Value);
        var element = new RealizedElement("div") { Style = style };
        if (child is not null) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// The size of a <c>div</c> that stands in for <paramref name="child"/> in the parent's layout (TS twin:
    /// <c>inPlaceOf</c>). What the wrapper draws it draws over its own box, a mask's gradient, a slide's percentage, the
    /// centre a scale grows from, and that box is the child's: the 100% of a child that fills, with its cap, and
    /// <c>fit-content</c> around a child with a width of its own, which a block in a column would span instead (a mask
    /// was 604 dp wide around a 400 dp box, found in Chrome and Firefox). A child that takes the width it is given, a
    /// text or a box that hugs, is given it: the wrapper states none, so a centred text stays centred under a fade.
    /// Both are read off what the child LOWERED to, because a component says its size only once it has built.
    /// </summary>
    private HtmlStyle InPlaceOf(VisualNode child, HtmlElement? lowered)
    {
        var (fillsWidth, fillsHeight, cap) = lowered is null ? default : AsksForAll(lowered);
        return new HtmlStyle
        {
            Width = fillsWidth ? "100%" : Spans(child, lowered) ? null : "fit-content",
            MaxWidth = cap,
            Height = fillsHeight ? "100%" : null,
        };
    }

    /// <summary>Whether <paramref name="child"/> takes the width it is given, read off what it lowered to: a child that
    /// states its own does not (TS twin: <c>spans</c>).</summary>
    private static bool Spans(VisualNode child, HtmlElement? lowered) =>
        lowered is not null && !FixedSize(child).Width && TakesTheWidthItIsGiven(lowered);

    /// <summary>
    /// Spec §06 loop motion (#713): a div with its child's own bounds (<see cref="InPlaceOf"/>) carrying the
    /// GENERATED keyframes of its effect (<c>eq-slide-x</c>, <c>eq-scale</c>, <c>eq-fade</c>), the endpoints in custom
    /// properties at the style tail, in the effect's unit: a percentage of the element's own width for a slide (CSS translateX(%) has the same base as
    /// the native realizer's offset), a number for a scale and an opacity. The shorthand carries the rest
    /// (<see cref="LoopAnimation"/>). <c>prefers-reduced-motion</c> disables it in the generated stylesheet (the
    /// .eq-loop class is the hook). The TypeScript twin is <c>lowerLoopMotion</c>.
    /// </summary>
    private HtmlElement LowerLoopMotion(LoopMotion motion)
    {
        var slide = motion.Effect == LoopEffect.SlideX;
        var child = Lower(motion.Child, horizontalAxis: null, LoweringPath.Child);
        var style = InPlaceOf(motion.Child, child);
        style.Animation = LoopAnimation(motion);
        style.CustomProperties = new Dictionary<string, string>
        {
            ["--eq-loop-from"] = slide ? TokenCss.Percent(motion.From) : TokenCss.Number(motion.From),
            ["--eq-loop-to"] = slide ? TokenCss.Percent(motion.To) : TokenCss.Number(motion.To),
        };
        var element = new RealizedElement("div")
        {
            // Decorative loops additionally hide under prefers-reduced-motion (generated rule).
            ClassName = motion.HideAtRest ? "eq-loop eq-loop-rest-hidden" : "eq-loop",
            Style = style,
        };
        if (child is not null) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// A loop's <c>animation</c> shorthand: its effect's keyframes, the period, the curve's own control points as
    /// <c>cubic-bezier()</c> (<c>linear</c> when it has none), the phase as a negative delay, which starts the loop that
    /// far into its period, and <c>alternate</c> for <see cref="AnimationRepeat.Reverse"/>, which plays the way back on
    /// the same curve backwards, as <see cref="CurveSimulation"/> answers it on Photon. The TypeScript twin is
    /// <c>loopAnimation</c>.
    /// </summary>
    internal static string LoopAnimation(LoopMotion motion)
    {
        var keyframes = motion.Effect switch
        {
            LoopEffect.SlideX => "eq-slide-x",
            LoopEffect.Scale => "eq-scale",
            LoopEffect.Fade => "eq-fade",
            _ => throw new ArgumentOutOfRangeException(nameof(motion), motion.Effect, "A loop's effect has no keyframes."),
        };
        var timing = motion.Curve is { } curve ? TokenCss.Bezier(curve) : "linear";
        var delay = motion.Phase == 0 ? "" : $" {TokenCss.Number(-(motion.Phase * motion.DurationMs))}ms";
        var direction = motion.Repeat == AnimationRepeat.Reverse ? " alternate" : "";
        return $"{keyframes} {motion.DurationMs}ms {timing}{delay} infinite{direction}";
    }
    /// <summary>
    /// The cap a FILL child puts on itself, walked the same way <see cref="Fills"/> walks the fill
    /// — 0 when there is none.
    /// <para>
    /// A wrapper stands in for its child in the parent's layout, so it has to carry the whole
    /// width contract and not half of it. Taking the 100% and dropping the max-width made the
    /// wrapper full width with a narrower block inside: the child hugged the start edge, and a row
    /// centring its children had an item already filling the row, which is nothing to centre.
    /// Measured on a real page before it was believed — a card capped at 980 inside a 1392 wrapper.
    /// </para>
    /// </summary>
    private SizeValue CapsAt(VisualNode node) => node switch
    {
        Box box => box.Style.MaxWidth,
        Pressable pressable => CapsAt(pressable.Child),
        Hoverable hoverable => CapsAt(hoverable.Child),
        DropTarget target => CapsAt(target.Child),
        ContextTarget target => CapsAt(target.Child),
        Listener listener => CapsAt(listener.Child),
        RawGestureDetector detector => CapsAt(detector.Child),
        Focus focus => CapsAt(focus.Child),
        FocusScope scope => CapsAt(scope.Child),
        Sortable sortable => CapsAt(sortable.Child),
        SortableItem item => CapsAt(item.Child),
        DropZone zone => CapsAt(zone.Child),
        DragItem item => CapsAt(item.Child),
        Adjustable adjustable => CapsAt(adjustable.Child),
        Progress progress => CapsAt(progress.Child),
        LiveRegion live => CapsAt(live.Child),
        Group group => CapsAt(group.Child),
        Control control => CapsAt(control.Child),
        MergeSemantics merge => CapsAt(merge.Child),
        ExcludeSemantics exclude => CapsAt(exclude.Child),
        LabelPart part => CapsAt(part.Child),
        DescriptionPart part => CapsAt(part.Child),
        Semantics part => CapsAt(part.Child),
        Flexible flexible => CapsAt(flexible.Child),
        LoopMotion motion => CapsAt(motion.Child),
        Link link => CapsAt(link.Child),
        // The three <see cref="Fills"/> gained one round ago. Adding them THERE and not here is the
        // half-contract this file already records twice: the host takes the child's 100% and drops
        // its maximum, so a role-bearing one announces a box wider than the bar it names.
        Simulated simulated => CapsAt(simulated.Child),
        OpacityMask opacityMask => CapsAt(opacityMask.Child),
        InFlow inFlow => CapsAt(inFlow.Child),
        Hero hero => CapsAt(hero.Child),
        InView inView => CapsAt(inView.Child),
        Measured measured => CapsAt(measured.Child),
        // A value that moves draws no box of its own: the cap is its child's, as the TypeScript `capsAt` walks it.
        AnimatedBuilder animated => CapsAt(animated.Builder(animated.ArrivalValue)),
        // A value for a subtree draws nothing of its own, as the TypeScript `capsAt` walks it.
        InheritedComponent inherited => CapsAt(inherited.Child),
        _ => SizeValue.Hug,
    };

    /// <summary>The accessible name <paramref name="label"/> gives, or null: an empty label names nothing, and an empty
    /// <c>aria-label</c> in the page would be a name the browser's side does not write.</summary>
    private static string? Name(string? label) => string.IsNullOrEmpty(label) ? null : label;

    /// <summary>
    /// Whether a lowered subtree already carries an interactive ELEMENT, in which case a Pressable
    /// around it must not become a second one. HTML forbids a button inside a button (and an anchor
    /// inside an anchor): the parser closes the outer one and hands back an empty shell, so the
    /// wrapper renders as nothing and the hydrated tree disagrees with the served HTML about the
    /// whole subtree.
    /// <para>
    /// FORM CONTROLS count for the same reason, and it is not a style preference: the content model
    /// forbids interactive content inside a <c>button</c>, and Chromium presses the button at every
    /// space typed in a field it holds (#2819).
    /// </para>
    /// </summary>
    private bool WrapsAnInteractive(IComponent node) =>
        node is RealizedElement element
        && (element.Tag is "button" or "a" or "input" or "select" or "textarea"
            // A control that is not a button element and says it is one: an input shape of a drawing
            // (#674), or a pressable that already yielded.
            || element.Role == "button"
            || element.Children.Any(WrapsAnInteractive));

    /// <summary>
    /// The one control a pressable's content IS (TS twin: <c>controlAtRoot</c>, #2319): the element another pressable
    /// lowers to at the content's root, through boxes that only hold it, which Photon reads as that pressable. A
    /// <c>&lt;button&gt;</c>, or the span of a pressable that yielded to a control of its own, whatever role it states
    /// beside the class every pressable carries; never a tree item, nor a link or a drawing's input shape, which are no
    /// pressable: a link would navigate as well, and a shape's keyboard runs its own press alone. Only an enabled one: a
    /// disabled span swallows no click, so a control a reader hears as disabled would still run the press around it.
    /// Null when the content says anything besides that control, text of its own or a name, or holds more than one thing.
    /// </summary>
    internal static RealizedElement? ControlAtRoot(IComponent node)
    {
        var at = node as RealizedElement;
        while (at is not null)
        {
            if (at.Tag is "button" || YieldedPressable(at))
                return at.Disabled == true || at.AriaDisabled == true ? null : at;
            // A group, a live region or a set of radios says its role and its name in the attributes it writes verbatim.
            if (at.Tag is "a" || !string.IsNullOrEmpty(at.InnerHtml) || at.AriaLabelledBy is not null || at.Children.Count != 1
                || MergedReading.Attribute(at, "role") is not null || MergedReading.Attribute(at, "aria-label") is not null
                || MergedReading.Attribute(at, "aria-labelledby") is not null)
                return null;
            at = at.Children[0] as RealizedElement;
        }
        return null;
    }

    /// <summary>Whether an element is a control as wide as what it holds, through what draws no box: a button, or a press that
    /// already hugs one. A button that asks for the whole width is not one: a press that hugged it would leave it no width to
    /// ask for. Each arm of an <see cref="AdaptiveNode"/> has to be (TS twin: <c>isControl</c>).</summary>
    private static bool IsControl(HtmlElement element) =>
        (element is RealizedElement { Tag: "button" } && element.Style?.Width != "100%")
        || (element.ClassName ?? "").Split(' ').Contains(PressableAround)
        || (DrawsNoBox(element) && element.Children.Count > 0
            && element.Children.All(inner => inner is HtmlElement held && IsControl(held)));

    /// <summary>The span a pressable lowers to when it yields to a control inside it, whatever role it states but a tree
    /// item's (TS twin: <c>yieldedPressable</c>, #2319).</summary>
    private static bool YieldedPressable(RealizedElement element) =>
        element is { Tag: "span", Role: { } role } && role != "treeitem"
        && (element.ClassName ?? "").Split(' ').Contains(PressableReset);

    /// <summary>
    /// Enters a control, a <see cref="Pressable"/> or a <see cref="Control"/>, and answers what to put back on
    /// leaving it. A disabled control shows no state, pictured or real (#508, #2602): its boxes write none, up to
    /// an enabled control nested in it. A control nested in another is masked under a picture of the outer one,
    /// as a real press or focus of the outer stops at it (#616).
    /// </summary>
    private (SimulatedState, bool, bool, bool, bool, int) EnterControl(bool disabled, bool severalNodes)
    {
        var outer = (_simulated, _inDisabledControl, _inControl, _inEnabledControl, _inControlNode, _controlDepth);
        if (disabled || _inControl) _simulated = SimulatedState.None;
        _inDisabledControl = disabled;
        _inControl = true;
        _inEnabledControl = !disabled;
        _inControlNode = severalNodes;
        if (severalNodes) _controlDepth++;
        return outer;
    }

    private void LeaveControl((SimulatedState, bool, bool, bool, bool, int) outer) =>
        (_simulated, _inDisabledControl, _inControl, _inEnabledControl, _inControlNode, _controlDepth) = outer;

    /// <summary>
    /// One control of several nodes (#2602): a host that draws no box, carrying the class its boxes' rules select.
    /// A disabled one writes the same host with no class, so its tree has the same shape. The TypeScript twin is
    /// <c>lowerControl</c>.
    /// </summary>
    private HtmlElement LowerControl(Control control, bool? horizontalAxis)
    {
        var outer = EnterControl(control.Disabled, severalNodes: true);
        var depth = _controlDepth;
        HtmlElement? child;
        try
        {
            child = Lower(control.Child, horizontalAxis, LoweringPath.Child);
        }
        finally
        {
            LeaveControl(outer);
        }

        var host = new RealizedElement("div")
        {
            ClassName = StyleSink.ControlClasses(control.Disabled, depth, control.Populated),
            Style = new HtmlStyle { Display = Display.Contents },
        };
        if (child is not null) host.Children.Add(child);
        return host;
    }

    private HtmlElement LowerPressable(Pressable pressable)
    {
        var fills = Fills(pressable.Child);
        var cap = CapsAt(pressable.Child);
        var outer = EnterControl(pressable.Disabled, severalNodes: false);
        // What THIS control is pictured as: its ring below reads it, so a nested control under a
        // picture of the one around it draws no ring either.
        var pictured = _simulated;
        HtmlElement? child;
        try
        {
            child = Lower(pressable.Child, horizontalAxis: null, LoweringPath.Child);
        }
        finally
        {
            LeaveControl(outer);
        }

        // A Pressable AROUND a control — a Menu making its trigger open the panel — is ordinary
        // composition, and the trigger is usually a Button. The OUTER one yields: it keeps the
        // press, the child keeps being the real control, and the markup stays legal.
        var wrapping = child is not null && WrapsAnInteractive(child);
        // A pressable whose content IS one control, a Menu around the icon button that opens it, is that control (TS twin,
        // #2319): the control keeps its role and its place in the Tab order and takes the pressable's name and state, and
        // the pressable keeps the press, which the control's own click reaches as it bubbles. A span that is a button
        // holding a button is two controls nested, which axe calls nested-interactive and a reader meets as two stops. One
        // that may not take the keyboard lends itself too: the control answers for the keyboard (#2646).
        var lent = wrapping && pressable.Role == PressableRole.Button && !pressable.Disabled
            ? ControlAtRoot(child!)
            : null;
        // A tree item is a div (#1529): ARIA in HTML refuses role="treeitem" on a button, and its
        // keyboard is the tree's, so nothing a button would add is missed.
        var treeItem = pressable.Role == PressableRole.TreeItem;
        // A browser sends no mousedown from a disabled button, to it or to anything around it, and takes the keyboard
        // from whatever has it all the same. So one that may not take the keyboard says it is disabled, as what is no
        // button does, and its press is still cancelled (TS twin: lowerPressable, #1122).
        var saysDisabled = wrapping || treeItem || !pressable.CanRequestFocus;
        var element = new RealizedElement(treeItem ? "div" : wrapping ? "span" : "button")
        {
            // The UA button's chrome neutralized, so the child carries ALL visuals (as native), by the
            // class every pressable carries: the reset is the same on every one of them, so the theme's
            // stylesheet states it once (ThemeStylesheet.PressableReset) instead of each button naming its
            // seven atomic classes (#2283). A control is a target by definition, and the reset says so
            // because `none` inherits from any transparent row above it.
            ClassName = PressableReset,
            Style = new HtmlStyle
            {
                // A Fill child needs the 100% chain to pass through the button (scrim et al.).
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                Height = fills.Height ? "100%" : null,
            },
            Disabled = pressable.Disabled && !saysDisabled ? true : null,
            AriaDisabled = pressable.Disabled && saysDisabled ? true : null,
            // What a reader hears of the control, on the control the pressable lent itself to when it did (below).
            AriaLabel = lent is null ? Name(pressable.Label) : null,
            // Selection stated, not merely painted — a fill colour says nothing to a screen reader.
            AriaPressed = lent is null && pressable.Selected is { } selected ? (selected ? "true" : "false") : null,
            // Disclosure stated the same way: a rotated chevron is paint, aria-expanded is the answer.
            // A radio and an option have no such state in ARIA.
            AriaExpanded = lent is null && pressable.Role is not (PressableRole.Radio or PressableRole.Option) ? pressable.Expanded : null,
            OnClick = pressable.Disabled ? null : pressable.OnPressed,
        };

        // Interaction states (spec §01): mechanics live in the GENERATED stylesheet — every enabled
        // pressable carries the class (the :focus-visible double ring is an accessibility DEFAULT).
        // A pressed FILL is no mechanic of the control's: it is the Pressed diff of the box it fills,
        // an atomic rule in the pressed family like every other member of that diff (#616).
        if (!pressable.Disabled)
        {
            // eq-focused carries the ring :focus-visible draws — see TokenCss. It is added, not
            // substituted, so a simulated control still behaves like the control it is picturing. A
            // simulated PRESS needs no marker: its boxes lay their Pressed diff inline. A pressable that lent
            // itself to its control is no stop of the keyboard's, so the picture rings the control, where a real
            // focus lands (#2493).
            var focused = pictured.HasFlag(SimulatedState.Focused);
            element.ClassName = "eq-pressable" + (focused && lent is null ? " eq-focused" : "") + " " + PressableReset;
            if (focused && lent is not null) lent.ClassName = $"eq-focused {lent.ClassName}";
            if (child is not null) LiftThroughBoxlessWrappers(child);
        }
        // A press around a control and nothing else hugs it, as a button hugs what it holds (#2763).
        if (wrapping && !treeItem && IsControl(child!)) element.ClassName += " " + PressableAround;

        if (lent is not null)
        {
            // With no words of the pressable's, the control keeps its own name.
            lent.AriaLabel = Name(pressable.Label) ?? lent.AriaLabel;
            // A button's word and no other role's: a checkbox says what it is in aria-checked (#2803).
            if (pressable.Selected is { } pressed && lent.Role is null or "button") lent.AriaPressed = pressed ? "true" : "false";
            if (pressable.Expanded is { } expanded && lent.Role is not ("radio" or "option")) lent.AriaExpanded = expanded;
        }

        // A span that acts as a button says so, and takes the keyboard the same way, unless it lent itself to its control.
        if (wrapping && lent is null)
        {
            element.Role = "button";
            if (!pressable.Disabled) element.TabIndex = 0;
        }

        // One choice of an exclusive set (role: radio): the wrapping Adjustable is the one Tab
        // stop, so the item leaves the tab order (roving) and states its selection as
        // checked-ness, not pressed-ness. TS twin emits the same three attributes.
        if (pressable.Role == PressableRole.Radio)
        {
            element.Role = "radio";
            element.AriaChecked = pressable.Selected == true ? "true" : "false";
            element.AriaPressed = null;
            element.TabIndex = -1;
        }

        // One tab of a tablist — the radio's twin (roving, the wrapping Adjustable is the one Tab
        // stop), except a tab is PICKED, not checked: aria-selected is its word.
        if (pressable.Role == PressableRole.Tab)
        {
            element.Role = "tab";
            element.AriaSelected = pressable.Selected == true;
            element.AriaPressed = null;
            element.TabIndex = -1;
        }

        // Panel item rows: out of the Tab order — the keyboard lives on the TRIGGER while the
        // panel is up, and the highlight travels as aria-activedescendant (see LowerAnchored).
        if (pressable.Role == PressableRole.MenuItem)
        {
            element.Role = "menuitem";
            element.AriaPressed = null;
            element.TabIndex = -1;
        }
        if (pressable.Role == PressableRole.Option)
        {
            element.Role = "option";
            element.AriaSelected = pressable.Selected == true;
            element.AriaPressed = null;
            element.TabIndex = -1;
        }

        // One cell of a 2-D composite: PICKED like a tab or an option (design system C15 asks for
        // gridcell + selected), and out of the Tab order because the enclosing Navigable is the
        // composite's one stop — 42 days must not be 42 tab presses.
        if (pressable.Role == PressableRole.GridCell)
        {
            element.Role = "gridcell";
            element.AriaSelected = pressable.Selected == true;
            element.AriaPressed = null;
            element.TabIndex = -1;
        }

        // One item of a tree (#1529): picked like a cell when it says so, out of the Tab order because
        // the tree is the one stop, and PLACED, because the tree's rows are a flat list of its visible
        // items and a reader cannot infer from it how deep this one stands. A div cannot be disabled,
        // so it says so instead.
        if (treeItem)
        {
            element.Role = "treeitem";
            element.AriaSelected = pressable.Selected;
            element.AriaPressed = null;
            element.TabIndex = -1;
            // A press keeps the keyboard on the TREE (#1530): the host is the one stop, and the element
            // aria-activedescendant has to be read from, so a press must not move the focus to the item.
            // The runtime cancels the item's own focus and focuses the tree; the server never dispatches
            // a mousedown and declares it all the same, so the parity net notices the client losing it.
            element.OnMouseDown = static _ => { };
            if (pressable.TreePlace is { } place)
            {
                element.RawAttributes ??= new Dictionary<string, string>();
                element.RawAttributes["aria-level"] = place.Level.ToString(CultureInfo.InvariantCulture);
                element.RawAttributes["aria-posinset"] = place.PositionInSet.ToString(CultureInfo.InvariantCulture);
                element.RawAttributes["aria-setsize"] = place.SizeOfSet.ToString(CultureInfo.InvariantCulture);
            }
        }

        // A navigation destination keeps its Tab stop (a nav is a list of links, not a composite)
        // and says WHERE YOU ARE, which is the one thing aria-pressed/selected/checked cannot say.
        // Only the current one carries the attribute: aria-current="false" on the others is legal
        // and pure noise, and every destination announcing "not current" is worse than silence.
        if (pressable.Role == PressableRole.Destination)
        {
            element.AriaPressed = null;
            if (pressable.Selected == true) element.AriaCurrent = "page";
        }

        // A check states its state as an ATTRIBUTE, never in the name — a name that changes when
        // the state does reads as a different control. Unlike a radio it keeps its own Tab stop
        // (the button element already is one): a checkbox is not one choice of a composite.
        if (pressable.Role is PressableRole.Checkbox or PressableRole.Switch)
        {
            element.Role = pressable.Role == PressableRole.Switch ? "switch" : "checkbox";
            // "mixed" exists for checkboxes and nothing else — ARIA's own rule, enforced here so a
            // Switch cannot half-say something the role has no word for.
            element.AriaChecked =
                pressable.Mixed && pressable.Role == PressableRole.Checkbox ? "mixed"
                : pressable.Selected == true ? "true" : "false";
            element.AriaPressed = null;
        }

        // A pressable that may not take the keyboard (Flutter's canRequestFocus) leaves the Tab
        // order, unless it lent itself to its control, whose place it is. The press's own focus move is
        // cancelled by the runtime's mousedown, which lets a press on that control through, and which the
        // server never dispatches and declares all the same, so the parity net notices the client losing
        // it. TS twin: lowerPressable.
        if (!pressable.CanRequestFocus)
        {
            if (lent is null) element.TabIndex = -1;
            element.OnMouseDown = static _ => { };
        }

        if (child is not null) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// Pointer-presence callback (S5 programmable): a layout-transparent div carrying
    /// mouseenter/mouseleave — the events the low-level element pipeline already hydrates. The
    /// child owns all visuals; display:contents would break the events, so the div participates
    /// as a plain wrapper passing Fill through like Pressable's button does.
    /// </summary>
    private HtmlElement LowerHoverable(Hoverable hoverable)
    {
        var fills = Fills(hoverable.Child);
        var cap = CapsAt(hoverable.Child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                // A control is a target by definition, and says so because `none` inherits from
                // any transparent row above it.
                PointerEvents = "auto",
                Height = fills.Height ? "100%" : null,
            },
            OnMouseEnter = _ => hoverable.OnChanged(true),
            OnMouseLeave = _ => hoverable.OnChanged(false),
        };
        if (Lower(hoverable.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// Whether the router warms a destination on hover: an app-internal path, rooted and not
    /// protocol-relative, which is the line <see cref="RenderChannels.ResolveDestination"/> draws too.
    /// <c>//cdn.example.com</c> starts with a slash and is somebody else's server, and it was warmed.
    /// One rule for a <see cref="Link"/> and a run that links, and its TypeScript twin
    /// (<c>warmsOnHover</c> in <c>lowering/interaction.ts</c>) answers the same.
    /// </summary>
    private static bool WarmsOnHover(string destination) =>
        destination.StartsWith('/') && !destination.StartsWith("//", StringComparison.Ordinal);

    /// <summary>
    /// Navigation semantics: a REAL <c>&lt;a href&gt;</c> (SSR-crawlable, router-intercepted) whose
    /// UA chrome is neutralized — the child owns all visuals, exactly the Pressable contract. A Fill
    /// child gets the 100% pass-through chain the same way.
    /// <para>
    /// It is as wide as what it holds, as on Photon, where an anchor is a block, as wide as whatever holds it, and
    /// answered the pointer far past what it drew (#3252). Where what holds it gives it a width
    /// (<see cref="GivenItsWidth"/>) and what it holds takes the one it is given, it says none and is stretched. One that
    /// hugs is no wider than its room, as Photon lays it out: a one-line text cannot wrap, so <c>fit-content</c> alone grows
    /// to the whole of it and its ellipsis never shows. Whether what it holds fills the width, and up to where, is read off
    /// what it lowered to as well, because a component says neither before it has built.
    /// </para>
    /// </summary>
    private HtmlElement LowerLink(Link link)
    {
        var child = Lower(link.Child, horizontalAxis: null, LoweringPath.Child);
        var (fillsWidth, fillsHeight) = Fills(link.Child);
        fillsWidth |= child is not null && AnArmFills(child, horizontal: true);
        var cap = Size(CapsAt(link.Child)) ?? (child is null ? null : AsksForAll(child).Cap);
        var hugs = !fillsWidth && !(_givenItsWidth && Spans(link.Child, child));
        // The render's link policy — the language prefix, when the app asked for one. Applied HERE
        // so an author writes `/pricing` once and the href is right in every language.
        var destination = RenderChannels.Resolve(link.Destination, _channels?.LinkPolicy);
        var element = new RealizedElement("a")
        {
            ClassName = "eq-link",
            Style = new HtmlStyle
            {
                Width = fillsWidth ? "100%" : hugs ? "fit-content" : null,
                MaxWidth = !hugs ? cap : cap is null or "100%" ? "100%" : $"min({cap}, 100%)",
                // A control is a target by definition, and says so because `none` inherits from
                // any transparent row above it.
                PointerEvents = "auto",
                Height = fillsHeight ? "100%" : null,
            },
            AriaLabel = Name(link.Label),
            // A destination whose scheme an href never carries is no href (#1286).
            RawAttributes = destination is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["href"] = destination },
        };
        // Read by the router when it decides where the new page starts. On the anchor rather than in
        // a side table because the router meets the ANCHOR — a delegated click listener, one for the
        // whole document, which is also what makes server-rendered links work with no wiring.
        if (link.KeepsPosition) element.RawAttributes["data-eq-keep-position"] = "";
        // WARM ON HOVER. The router has always had a prefetch seam and nothing ever marked a link
        // for it, so it was dead code and every navigation paid the module import in full — which is
        // most of what a click costs. The router asks once per link and swallows failures, so the
        // worst case is the work the click was going to do anyway, done slightly earlier.
        //
        // App-internal destinations only: an absolute URL belongs to somebody else's server.
        if (destination is not null && WarmsOnHover(destination)) element.RawAttributes["data-prefetch"] = "";
        // The page you are ON. Only the current link carries it — aria-current="false" on the other
        // nine is legal, useless, and read out loud.
        if (link.Current) element.AriaCurrent = "page";
        // Beside the page (#941): a new tab, cut from this one, which the router leaves to the browser.
        // Written in this order on both sides, so the attributes the server sends are the ones the
        // browser's lowering would write.
        if (link.OpensBeside)
        {
            element.RawAttributes["target"] = "_blank";
            element.RawAttributes["rel"] = "noopener noreferrer";
        }
        if (child is not null) element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// Enter motion (spec §06): NO wrapper element — the mount-playing animation class rides the
    /// lowered child's own root, so flex/stack layout is untouched and the reconciler's in-place
    /// patching never restarts the animation on unrelated re-renders (it replays only on a real
    /// re-insertion — exactly the declarative-presence contract).
    /// </summary>
    private HtmlElement? LowerPresence(Presence presence, bool? horizontalAxis)
    {
        if (Lower(presence.Child, horizontalAxis, LoweringPath.Child) is not { } child) return null;
        var slide = presence.Enter == PresenceMotion.SlideUp;
        var cls = slide ? "eq-presence-slideup" : "eq-presence-fade";
        child.ClassName = string.IsNullOrEmpty(child.ClassName) ? cls : $"{cls} {child.ClassName}";
        // The EXIT marker: the reconciler defers this element's removal (reparented to body inside
        // its fixed overlay layer) while the reverse animation plays.
        if (child is RealizedElement realized)
        {
            realized.RawAttributes ??= new Dictionary<string, string>();
            realized.RawAttributes["data-eq-exit"] = slide ? "slideup" : "fade";
        }
        return child;
    }

    /// <summary>
    /// The hit slop lies UNDER a control's content, and the stylesheet lifts the content above it by
    /// positioning the pressable's child (TokenCss.HitSlop). A child that draws no box of its own
    /// (<c>display: contents</c>: an InView, an Adaptive's arms, a light and dark Image) cannot be
    /// positioned, so its content stayed under the slop: under a mouse the centre of a card inside
    /// <c>Pressable(InView(card))</c> hit the pressable, and the card never matched <c>:hover</c>
    /// (#622). The lift goes THROUGH such wrappers, any chain of them, to the first descendants that
    /// draw a box, which carry <c>eq-lift</c>. The TypeScript twin marks the same elements.
    /// </summary>
    private static void LiftThroughBoxlessWrappers(HtmlElement child)
    {
        if (!DrawsNoBox(child)) return;
        foreach (var inner in child.Children.OfType<HtmlElement>())
        {
            if (DrawsNoBox(inner)) LiftThroughBoxlessWrappers(inner);
            else inner.ClassName = string.IsNullOrEmpty(inner.ClassName) ? "eq-lift" : $"eq-lift {inner.ClassName}";
        }
    }

    /// <summary>An element that lays out as its children and draws no box: <c>display: contents</c>,
    /// or an Adaptive arm's gate, whose rules make it contents in its range and nothing outside it.</summary>
    private static bool DrawsNoBox(HtmlElement element) =>
        element.Style?.Display == Display.Contents || element is IAdaptiveGated { AdaptiveGate: not null };

    /// <summary>
    /// A continuous gesture: the child carries its RULES as data, and one document-level controller
    /// in the runtime does the tracking. The rest offset is markup, so a row that is already open
    /// renders open on the server too, before any script has run.
    /// </summary>
    private HtmlElement? LowerDraggable(Draggable draggable,
        bool? horizontalAxis)
    {
        if (Lower(draggable.Child, horizontalAxis, LoweringPath.Child) is not RealizedElement child) return null;

        // A drag surface takes the pointer, so the node that carries the gesture declares itself:
        // `none` inherits from any transparent row above it, and a surface that is not a target
        // never receives the pointerdown the drag starts from.
        child.Style ??= new HtmlStyle();
        child.Style.PointerEvents = "auto";

        var culture = System.Globalization.CultureInfo.InvariantCulture;
        child.RawAttributes ??= new Dictionary<string, string>();
        child.RawAttributes["data-eq-drag"] = draggable.Axis == DragAxis.Horizontal ? "x" : "y";
        child.RawAttributes["data-eq-drag-min"] = draggable.Min.ToString(culture);
        child.RawAttributes["data-eq-drag-max"] = draggable.Max.ToString(culture);
        child.RawAttributes["data-eq-drag-rest"] = draggable.RestOffset.ToString(culture);
        if (draggable.Normalized) child.RawAttributes["data-eq-drag-normalized"] = "1";
        if (!draggable.Follows) child.RawAttributes["data-eq-drag-follows"] = "0";
        if (draggable.OnMoved is not null) child.RawAttributes["data-eq-drag-moves"] = "1";

        // A gesture the caller paints itself is already where it belongs — translating the rest as
        // well would move it twice.
        if (draggable.Follows)
        {
            child.Style ??= new HtmlStyle();
            // The individual `translate` property, which CSS applies TOGETHER with `transform`. The
            // offset used to be written into the transform, and the two replaced each other: a box
            // with a resting transform inside an open row lost it, and the box's hover rule (0,2,0)
            // beat the offset's class (0,1,0), sliding an open row closed under the pointer (#511).
            // Photon translates the subtree it wraps and composes the box's own transforms inside it.
            if (draggable.RestOffset != 0)
            {
                // A NORMALIZED rest is a fraction of the surface's own extent, which a percentage of
                // its own box is: written as pixels it rested a fraction of a pixel from zero.
                var offset = draggable.Normalized
                    ? $"{TokenCss.Number(draggable.RestOffset * 100)}%"
                    : TokenCss.Px(draggable.RestOffset);
                // Horizontal travel is toward the END (Draggable.Axis), so a horizontal rest is written
                // through --eq-inline and mirrors under rtl; the controller negates the finger's travel
                // by the same direction. A vertical rest is physical, as it always was.
                child.Style.Translate = draggable.Axis == DragAxis.Horizontal ? TokenCss.TowardEnd(offset) : $"0 {offset}";
            }
            // Declared at zero too: a release hands the position back to this markup, and the
            // surface glides to its rest from wherever the finger left it. JOINED to the box's own
            // list, since an element keeps one `transition` as well, and the glide used to replace
            // the box's colour fade.
            var glide = $"translate {TokenCss.MotionTime(Motion.BaseMs)}";
            child.Style.Transition = child.Style.Transition is { Length: > 0 } own ? $"{own}, {glide}" : glide;
        }

        // The release callback rides the SSR bridge the same way every other handler does; the
        // client half reads the offset off the event the controller dispatches.
        if (draggable.OnReleased is { } released)
        {
            child.CustomEvents["eq-drag-released"] = released;
        }

        if (draggable.OnMoved is { } moved)
        {
            child.CustomEvents["eq-drag-moved"] = moved;
        }

        return child;
    }

    /// <summary>
    /// Gestures v2 (SSR half): the drag marker rides the child's own root — the CLIENT runtime's
    /// pointer-capture controller drives the actual drag (the server only emits the marker; the
    /// dismiss callback attaches client-side through the lowering mirror's custom event).
    /// </summary>
    private HtmlElement? LowerDragDismiss(DragDismiss drag, bool? horizontalAxis)
    {
        if (Lower(drag.Child, horizontalAxis, LoweringPath.Child) is not { } child) return null;
        if (child is RealizedElement target)
        {
            // Same rule as Draggable: the surface the gesture starts on declares itself a target,
            // because `none` inherits from any transparent row above it.
            target.Style ??= new HtmlStyle();
            target.Style.PointerEvents = "auto";
        }
        if (child is RealizedElement realized)
        {
            realized.RawAttributes ??= new Dictionary<string, string>();
            realized.RawAttributes["data-eq-drag-dismiss"] =
                DragDismiss.ThresholdDp.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        return child;
    }

    /// <summary>
    /// A drop area (<see cref="DropTarget"/>): the same layout-transparent div as a
    /// <see cref="Hoverable"/>, marked so the runtime knows what it is. The drag events are the
    /// browser's alone, so the server declares them and runs none, and the client twin
    /// (<c>lowerDropTarget</c>) attaches the handlers that read the files.
    /// </summary>
    private HtmlElement LowerDropTarget(DropTarget target)
    {
        var fills = Fills(target.Child);
        var cap = CapsAt(target.Child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                // The area is a target, and says so because `none` inherits from any transparent
                // row above it.
                PointerEvents = "auto",
                Height = fills.Height ? "100%" : null,
            },
            RawAttributes = new Dictionary<string, string>
            {
                ["data-eq-drop"] = target.Enabled ? "on" : "off",
            },
        };
        foreach (var drag in (ReadOnlySpan<string>)["dragenter", "dragover", "dragleave", "drop"])
            element.CustomEvents[drag] = ClientDispatches;
        if (Lower(target.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// What a person asks the menu of (<see cref="ContextTarget"/>, #1531): the same layout-transparent div as a
    /// drop area, marked for the runtime's context controller (<c>dom/context-request.ts</c>), which answers the
    /// browser's <c>contextmenu</c> and a finger's hold over it and dispatches the request. The server declares
    /// the event and runs none; the client twin (<c>lowerContextTarget</c>) turns it into the C# callback.
    /// </summary>
    private HtmlElement LowerContextTarget(ContextTarget target)
    {
        var fills = Fills(target.Child);
        var cap = CapsAt(target.Child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                // A target, saying so because `none` inherits from any transparent row above it.
                PointerEvents = "auto",
                Height = fills.Height ? "100%" : null,
            },
            RawAttributes = new Dictionary<string, string>
            {
                ["data-eq-context"] = target.Enabled ? "on" : "off",
            },
        };
        element.CustomEvents["eq-context-requested"] = ClientDispatches;
        if (Lower(target.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        return element;
    }

    /// <summary>What a browser says of two fingers that pinch a trackpad: a wheel with the Control key, and Safari's own
    /// events.</summary>
    private static readonly string[] PinchEvents = ["wheel", "gesturestart", "gesturechange"];

    /// <summary>
    /// What hears the raw pointer over a subtree (<see cref="Listener"/>, #1562): the same layout-transparent div
    /// as a context target, marked with its behaviour for the runtime's pointer controller
    /// (<c>dom/pointer-listener.ts</c>), which hit-tests the listeners under every pointer event and dispatches
    /// what each one hears. The server declares the event and runs none; the client twin (<c>lowerListener</c>)
    /// turns it into the C# callbacks.
    /// </summary>
    private HtmlElement LowerListener(Listener listener)
    {
        var fills = Fills(listener.Child);
        var cap = CapsAt(listener.Child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                // In the browser's hit test, saying so because `none` inherits from any transparent row above it.
                PointerEvents = "auto",
                Height = fills.Height ? "100%" : null,
            },
            RawAttributes = new Dictionary<string, string>
            {
                ["data-eq-listener"] = ListenerMark(listener.Behavior),
            },
        };
        // A drag that went down on it holds the pointer (#1664): the runtime's pointer controller asks the browser's
        // lock on it.
        if (listener.HoldsPointer) element.RawAttributes["data-eq-holds-pointer"] = "true";
        // It hears a trackpad's gesture (#1662): the runtime tells it a swipe as that and not as a scroll, and on these
        // events of the browser's it keeps a pinch over the listener from zooming the page.
        if (listener.HearsPanZoom)
        {
            element.RawAttributes["data-eq-pan-zoom"] = "true";
            foreach (var pinched in PinchEvents) element.CustomEvents[pinched] = ClientDispatches;
        }
        element.CustomEvents["eq-pointer"] = ClientDispatches;
        if (Lower(listener.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        return element;
    }

    /// <summary>
    /// Gestures of the app's own over a subtree (<see cref="RawGestureDetector"/>, #1563): the same layout-transparent
    /// div as a listener, marked with its behaviour as a listener is, so the browser's hit test reads it by the same
    /// rule, and marked <c>data-eq-gestures</c> for the runtime's arena (<c>dom/gesture-arena.ts</c>), which asks it
    /// for its factories through <c>eq-gestures</c> before its recognizers hear anything. The server declares the
    /// event and answers none: the recognizers are the client's. The client twin is <c>lowerRawGestureDetector</c>.
    /// </summary>
    private HtmlElement LowerRawGestureDetector(RawGestureDetector detector)
    {
        var fills = Fills(detector.Child);
        var cap = CapsAt(detector.Child);
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Width = fills.Width ? "100%" : null,
                MaxWidth = Size(cap),
                // In the browser's hit test, as a listener says it.
                PointerEvents = "auto",
                Height = fills.Height ? "100%" : null,
            },
            RawAttributes = new Dictionary<string, string>
            {
                ["data-eq-listener"] = ListenerMark(detector.Behavior),
                ["data-eq-gestures"] = "",
            },
        };
        element.CustomEvents["eq-gestures"] = ClientDispatches;
        if (Lower(detector.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        return element;
    }

    /// <summary>The behaviour as the runtime's controller reads it from the mark (the client twin writes the same).</summary>
    private static string ListenerMark(HitTestBehavior behavior) => behavior switch
    {
        HitTestBehavior.Opaque => "opaque",
        HitTestBehavior.Translucent => "translucent",
        _ => "defer",
    };

    /// <summary>
    /// A list a pointer sorts (#1535, TS twin: <c>lowerSortable</c>): no element of its own, its CHILD marked as
    /// the container the runtime's sortable controller finds by <c>data-eq-sort</c> (the group), with its id,
    /// its axis and whether it nests. The controller's reports are custom events the client dispatches; the
    /// server declares them and runs none, so the parity net notices the client losing one.
    /// </summary>
    private HtmlElement? LowerSortable(Sortable sortable, bool? horizontalAxis)
    {
        if (Lower(sortable.Child, horizontalAxis, LoweringPath.Child) is not RealizedElement child) return null;
        child.RawAttributes ??= new Dictionary<string, string>();
        child.RawAttributes["data-eq-sort"] = sortable.Group;
        child.RawAttributes["data-eq-sort-id"] = sortable.Id;
        child.RawAttributes["data-eq-sort-axis"] = sortable.Axis == DragAxis.Horizontal ? "x" : "y";
        if (sortable.Label.Length > 0)
        {
            child.RawAttributes["data-eq-sort-label"] = sortable.Label;
            // A named list is a labelled group to a reader, unless what it marks already says what it is
            // (a tree's host). TS twin: lowerSortable.
            if (child.Role is null && !child.RawAttributes.ContainsKey("role"))
            {
                child.Role = "group";
                child.AriaLabel ??= sortable.Label;
            }
        }
        if (sortable.Nests) child.RawAttributes["data-eq-sort-nests"] = "1";
        // A list whose items have depths (#1594): how far across the axis one depth is indented, which the controller
        // divides the pointer's travel across by. A list without depths writes none.
        if (SortPlacement.HasDepths(sortable.Indent)) child.RawAttributes["data-eq-sort-indent"] = TokenCss.Number(sortable.Indent);
        if (!sortable.Enabled) child.RawAttributes["data-eq-sort-off"] = "1";
        // The words a reader hears while the keyboard sorts (#1564), which the controller reads from the list the
        // item was picked up from. A list with none says nothing.
        if (sortable.Announcements is { } words)
        {
            child.RawAttributes["data-eq-sort-say-instructions"] = words.Instructions;
            child.RawAttributes["data-eq-sort-say-picked-up"] = words.PickedUp;
            child.RawAttributes["data-eq-sort-say-moved"] = words.Moved;
            child.RawAttributes["data-eq-sort-say-moved-into"] = words.MovedInto;
            child.RawAttributes["data-eq-sort-say-refused"] = words.Refused;
            child.RawAttributes["data-eq-sort-say-dropped"] = words.Dropped;
            child.RawAttributes["data-eq-sort-say-dropped-into"] = words.DroppedInto;
            child.RawAttributes["data-eq-sort-say-put-back"] = words.PutBack;
        }
        // The list's own look of a carried item (#1602), each member it sets, which the controller lays over the
        // browser's theme when it lifts an item from this list (SortPlacement.Look, the arithmetic both targets
        // run). A list with no style of its own writes none, and takes the theme's.
        if (sortable.Style is { } own)
        {
            if (own.LiftedOpacity is { } lifted) child.RawAttributes["data-eq-sort-look-lifted"] = TokenCss.Number(lifted);
            if (own.CopyOpacity is { } copy) child.RawAttributes["data-eq-sort-look-copy-opacity"] = TokenCss.Number(copy);
            if (own.CopyElevation is { } level)
                child.RawAttributes["data-eq-sort-look-copy-elevation"] = level.ToString(CultureInfo.InvariantCulture);
            if (own.MaxLean is { } lean) child.RawAttributes["data-eq-sort-look-lean"] = TokenCss.Number(lean);
        }
        child.CustomEvents["eq-sort-dropped"] = ClientDispatches;
        if (sortable.OnHovered is not null) child.CustomEvents["eq-sort-hovered"] = ClientDispatches;
        if (sortable.Accepts is not null) child.CustomEvents["eq-sort-accepts"] = ClientDispatches;
        return child;
    }

    /// <summary>
    /// One item a pointer picks up (#1535, TS twin: <c>lowerSortableItem</c>): its child marked with the
    /// item's key, and a target for the pointer, which a transparent row above it would otherwise take away
    /// (`none` inherits), as a drag surface declares itself.
    /// </summary>
    private HtmlElement? LowerSortableItem(SortableItem item, bool? horizontalAxis)
    {
        if (Lower(item.Child, horizontalAxis, LoweringPath.Child) is not RealizedElement child) return null;
        child.Style ??= new HtmlStyle();
        child.Style.PointerEvents = "auto";
        child.RawAttributes ??= new Dictionary<string, string>();
        child.RawAttributes["data-eq-sort-item"] = item.Id;
        // The name the keyboard's steps say, when the item has one of its own (#1538); the controller reads it
        // before what the item's subtree says.
        if (item.Name is { Length: > 0 } name) child.RawAttributes["data-eq-sort-name"] = name;
        // The item's depth in a list whose items have depths (#1594); 0, the top, is written as nothing.
        if (item.Depth > 0) child.RawAttributes["data-eq-sort-depth"] = item.Depth.ToString(CultureInfo.InvariantCulture);
        if (!item.Enabled) child.RawAttributes["data-eq-sort-off"] = "1";
        // The keyboard sorts an item from its focus (#1536): one that takes none of its own (a box, not a
        // button or a link) becomes a Tab stop. The TS twin decides by the same tags.
        else if (child.TabIndex is null && child.Tag is not ("button" or "a" or "input" or "select" or "textarea"))
            child.TabIndex = 0;
        return child;
    }
}
