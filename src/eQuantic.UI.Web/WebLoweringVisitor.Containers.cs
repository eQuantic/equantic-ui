using System.Linq;

using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Containers and layout — the fourteen words that place other words. Their helpers live here with
/// them: the flex mapping Row and Column share, the anchor panel, the pinned layers, and the
/// box-style machinery the audit measured as the bulk of this realizer.
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>
    /// A Stack child as the STACK sees it: a component is expanded to what it builds, so a
    /// `Positioned` returned by one still positions. Only for the positioning decision — the node
    /// that comes back is lowered normally, inside the position of the component that built it
    /// (<see cref="ElementFrame.Enter"/>), null when no component did or the tree has no frame.
    /// </summary>
    private (VisualNode Node, ComponentElement? Within) ResolveForPositioning(VisualNode child)
    {
        if (child is not UiComponent component) return (child, null);

        // NAMED HERE TOO, because this is the one place a component is expanded WITHOUT the
        // ordinary component visit: the stack has to know whether what the child builds is a
        // `Positioned` before it can place it, so it expands the child itself and lowers the
        // result. The server's traversal therefore did not see a prefetching component inside a
        // Stack at all — no load, no payload entry, and no diagnosis, on a container nobody would
        // think twice about using. Both sides skipped it identically, so nothing drifted, which is
        // exactly why it would never have been noticed. In a frame of a live tree the name goes to
        // the instance the position keeps, as Visit(UiComponent) gives it.
        // Each step of a chain of components is read inside the position the step before it found,
        // as Visit(UiComponent) reads it, so the chain descends to where its engine stopped it.
        if (_frame is { } frame)
        {
            var (kept, built, position) = frame.At(component);
            _channels?.Expansion?.Name(kept, frame.KeyOf(position));
            if (built is null) return (child, null);
            using (frame.Enter(position))
            {
                var (node, within) = ResolveForPositioning(built);
                return (node, within ?? position);
            }
        }

        // Through the boundary's bound rather than a hop count of this method's own: the loop
        // it replaces stopped ITSELF spinning after eight hops and then handed a still
        // unresolved component back, which `LowerStack` lowered straight into the same chain.
        return _measurer.Boundary.ExpandContained(component, _context, this,
            static (built, visitor) => visitor.ResolveForPositioning(built));
    }

    /// <summary>
    /// Spec A3 lowering: single-cell CSS grid — every NON-positioned child sits in cell 1/1
    /// (overlapping, painted in child order) with <c>place-items</c> carrying the alignment;
    /// Positioned children wrap in <c>position:absolute</c> against the stack's
    /// <c>position:relative</c> frame, with signed offsets (End→right, Start→left).
    /// </summary>
    private HtmlElement LowerStack(Stack stack)
    {
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Display = Display.Grid,
                Position = Position.Relative,
                Width = Size(stack.Width),
                Height = Size(stack.Height, vertical: true),
                FlexShrink = Rigid(stack.Width, stack.Height),
            },
        };

        // Spec A3: paint order IS child order. On web that needs an EXPLICIT z-index per cell —
        // a child carrying backdrop-filter/filter/opacity creates a stacking context, which CSS
        // paints as if positioned at z-index 0, i.e. ABOVE every plain sibling that follows it in
        // the DOM. (A blurred scrim would otherwise cover the dialog it sits behind.)
        var depth = 0;
        foreach (var raw in stack.Children)
        {
            depth++;
            var at = depth;
            if (At(LoweringPath.Item(depth - 1), () => LowerLayer(stack, raw, at)) is { } layer) element.Children.Add(layer);
        }

        return element;
    }

    /// <summary>
    /// One LAYER of a stack at <paramref name="depth"/>: a Positioned child anchored at its
    /// offsets, anything else in the single cell. An AdaptiveNode is no layer of its own — its gates
    /// are display:contents, so each ARM is a layer, placed by this same rule inside its gate at the
    /// node's depth (#671).
    /// </summary>
    private HtmlElement? LowerLayer(Stack stack, VisualNode raw, int depth)
    {
        // Through the COMPONENT to what it builds. `Positioned` is a contract with the parent — like
        // a flex weight, it means nothing anywhere else — and asking `child is Positioned` missed
        // the moment one came out of a component. It then degraded to its child and joined the
        // flow: a corner button rendered ABOVE the slab it belonged to, silently, which is worse
        // than not rendering at all.
        var asked = _measurer.Asks;
        var (child, within) = ResolveForPositioning(raw);
        // What the component built is lowered inside its position, as Visit(UiComponent) lowers it.
        using var entered = _frame?.Enter(within) ?? default;
        // Counted HERE for a component this stack expanded itself, to see a Positioned through it:
        // Visit(UiComponent) never runs for one, so a measured component in a Stack was adopted with
        // the zeros it was built on. Counted before the resolved node lowers, so the components
        // inside it answer for themselves.
        var unmeasured = _measurer.Asks > asked;
        if (child is AdaptiveNode)
        {
            // Checked AFTER the component is resolved, because a component may build one: the arms
            // are then the layers of the stack the component stands in.
            var arms = Place(child, arm => LowerLayer(stack, arm, depth));
            if (unmeasured && arms is not null) MarkUnmeasured(arms);
            return Decorate(raw, child, arms);
        }

        if (child is Positioned positioned)
        {
            var lowered = Lower(positioned.Child, horizontalAxis: null, LoweringPath.Child);
            if (lowered is null) return null;
            // An absolutely-positioned box with ONE edge shrink-wraps its content; with two it spans
            // between them. Native measures a positioned child against the stack's full extent, so a
            // child that FILLS gets the stack's width there and 64px of button here — the same tree,
            // two geometries. Pinning the opposite edge gives the box the definite width its filling
            // child is asking to be 100% of.
            var (fillsWidth, fillsHeight) = Fills(positioned.Child);
            var spanX = fillsWidth && positioned.AnchorsStart != positioned.AnchorsEnd;
            var spanY = fillsHeight && positioned.AnchorsTop != positioned.AnchorsBottom;
            // A translate's percentages are of the element's own box. The anchor shrink-wraps its
            // child, except when both edges of an axis stretch it around a child that does not fill:
            // then the shift goes on a child-sized wrapper, so -0.5 is half the CHILD, as Photon
            // moves it.
            var stretched = (positioned.AnchorsStart && positioned.AnchorsEnd && !fillsWidth)
                || (positioned.AnchorsTop && positioned.AnchorsBottom && !fillsHeight);
            var shift = TokenCss.Shift(positioned.ShiftX, positioned.ShiftY);
            var anchor = new RealizedElement("div")
            {
                ClassName = Layer,
                Style = new HtmlStyle
                {
                    Position = Position.Absolute,
                    // A point, a fraction of the stack, or both (`calc`); the stack is the containing
                    // block, so a percentage is of ITS box, as on Photon.
                    Top = TokenCss.Edge(positioned.Top, positioned.TopFraction) ?? (spanY ? "0" : null),
                    // The start and the end from the side the text starts and ends on, so they mirror (#1568).
                    InsetInlineEnd = TokenCss.Edge(positioned.End, positioned.EndFraction) ?? (spanX ? "0" : null),
                    Bottom = TokenCss.Edge(positioned.Bottom, positioned.BottomFraction) ?? (spanY ? "0" : null),
                    InsetInlineStart = TokenCss.Edge(positioned.Start, positioned.StartFraction) ?? (spanX ? "0" : null),
                    Transform = stretched ? null : shift,
                    // Spec S7: explicit stacking WINS; otherwise the child's own depth.
                    ZIndex = (positioned.Layer != 0 ? positioned.Layer : depth).ToString(),
                },
            };
            // The ANCHOR is marked, not what it holds: its offsets came from the same Build.
            if (unmeasured) MarkUnmeasured(anchor);
            if (stretched && shift is not null)
            {
                var shifted = new RealizedElement("div")
                {
                    Style = new HtmlStyle { Width = fillsWidth ? null : "fit-content", Transform = shift },
                };
                shifted.Children.Add(lowered);
                anchor.Children.Add(shifted);
            }
            else
            {
                anchor.Children.Add(lowered);
            }
            // The ANCHOR is the Positioned's element, the one place its offsets live, so it carries
            // what the funnel writes on every node's element: its key, its bookmark and its origin.
            // The stack builds it without dispatching the Positioned, so nothing wrote them, and a
            // link to the Positioned's bookmark, or a rule on its id, found nothing (#940).
            return Decorate(raw, child, Decorate(positioned, anchor));
        }

        // What the component built is the component's element too, as the funnel decorates it.
        var content = Decorate(raw, child, Lower(child, horizontalAxis: null));
        if (content is null) return null;
        if (unmeasured) MarkUnmeasured(content);
        var (capsWidth, capsHeight) = CappedByTheStack(child);
        // The cell IS the stack's available space (the native MeasureStack contract): it stretches
        // to the single grid cell and aligns its child via flex — so a Fill child covers the stack
        // while a hug child sits at the Stack.Align anchor.
        var cell = new RealizedElement("div")
        {
            ClassName = Layer,
            Style = new HtmlStyle
            {
                GridArea = "1 / 1",
                Display = Display.Flex,
                JustifyContent = AlignmentJustify(stack.Align),
                AlignItems = AlignmentAlign(stack.Align),
                Width = "100%",
                Height = "100%",
                // …and the cell may not grow PAST it, on an axis the stack caps its layer. A grid
                // item's automatic minimum size is its min-content size, so one layer holding a
                // scroller sizes the track to the scroller's content and the whole stack swells to
                // the widest line in the file — the scrollbar disappears and the overflow is clipped
                // by whatever ancestor happens to be smaller. Native measures that layer against the
                // stack's own extent, which is exactly what min-0 restores. On any other axis the
                // layer's size counts toward the stack's own minimum, as it does natively: written
                // on every cell, min-0 let a line squeeze a hugging stack to nothing while its
                // content overflowed at the same edge (#698).
                MinWidth = capsWidth ? "0" : null,
                MinHeight = capsHeight ? "0" : null,
                // A grid item takes z-index without needing `position` — this is what keeps a
                // filtered child from jumping above the siblings drawn after it.
                ZIndex = depth.ToString(),
            },
        };
        cell.Children.Add(content);
        // The cell is the sibling a reorder of the layers matches, so it carries the layer's key (TS twin, #2566).
        CarryKey(raw, cell);
        return cell;
    }

    /// <summary>
    /// The axes a Stack caps a layer on, where Photon measures the layer against the stack's own
    /// extent and takes the answer: one its child fills, one a scroller hugs, since a scroller is as
    /// wide as the smaller of its content and the room it has, and either axis of a layer that holds
    /// a scroller further down, whose content would size the track the same way (TS twin:
    /// <c>cappedByTheStack</c>).
    /// </summary>
    private (bool Width, bool Height) CappedByTheStack(VisualNode child)
    {
        var (width, height) = Fills(child);
        if (child is ScrollView scroller)
            return (width || scroller.Width.Kind == SizeKind.Hug, height || scroller.Height.Kind == SizeKind.Hug);
        // A size the layer fixed bounds the track already, and counts toward the stack's minimum: a
        // scroller inside a box 44 wide swells nothing past 44.
        var (fixedWidth, fixedHeight) = FixedSize(child);
        return HoldsAScroller(child) ? (!fixedWidth, !fixedHeight) : (width, height);
    }

    /// <summary>Whether a layer declares a fixed size on each axis, seen through what takes its
    /// child's size (TS twin: <c>fixedSize</c>).</summary>
    private static (bool Width, bool Height) FixedSize(VisualNode node) => node switch
    {
        Box box => (box.Style.Width.Kind == SizeKind.Fixed, box.Style.Height.Kind == SizeKind.Fixed),
        FlexNode flex => (flex.Width.Kind == SizeKind.Fixed, flex.Height.Kind == SizeKind.Fixed),
        SingleChildNode wrapper when wrapper.IsLayoutTransparent() => FixedSize(wrapper.Child),
        _ => (false, false),
    };

    /// <summary>
    /// A node a stack expanded itself from a component <paramref name="raw"/>, decorated as the funnel
    /// decorates a component: its key, bookmark and origin on the element of what it built, after that
    /// node's own. A stack never dispatches the component, so they were dropped (#940).
    /// </summary>
    private HtmlElement? Decorate(VisualNode raw, VisualNode resolved, HtmlElement? lowered) =>
        ReferenceEquals(raw, resolved) ? lowered : Decorate(raw, lowered);

    /// <summary>Whether a scroller stands in this layer, down through what takes its children's size
    /// (TS twin: <c>holdsAScroller</c>). What a component builds is its own: a stack resolves the
    /// layer's component, and the ones further down have not built yet, on either side.</summary>
    private static bool HoldsAScroller(VisualNode node) => node switch
    {
        ScrollView or TableViewport => true,
        Box { Child: { } child } => HoldsAScroller(child),
        FlexNode flex => flex.Children.Any(HoldsAScroller),
        SingleChildNode wrapper when wrapper.IsLayoutTransparent() => HoldsAScroller(wrapper.Child),
        _ => false,
    };

    /// <summary>
    /// Wave 3 anchored overlay: a position:relative host wrapping the anchor; while Open, an
    /// invisible fixed scrim (a real Pressable — tap-outside dismisses through the ordinary event
    /// pipeline) and the absolute panel, positioned by the generated placement classes. The gap rides
    /// the margin on the placement axis as an atomic declaration. The classes hold until the runtime runs: it
    /// draws every open panel over the page and places it in the window (#2806), in <c>dom/anchor-panels.ts</c>.
    /// </summary>
    private HtmlElement LowerAnchored(Anchored anchored)
    {
        var host = new RealizedElement("div")
        {
            // Hover reveal (wave 3b, the Tooltip mechanism): the panel stays in the DOM and the
            // generated .eq-hoverreveal rules show it on :hover — pure CSS, no scrim, no state.
            ClassName = anchored.OpenOnHover ? "eq-anchorhost eq-hoverreveal" : "eq-anchorhost",
        };
        // The tooltip semantics need the PANEL's id before the anchor renders, and the id needs
        // the panel's words, which a component in the panel says only once it is built: so the panel is
        // lowered FIRST, once, and its words (or, with none, its place in the tree) name it. The anchor's
        // aria-describedby and the panel's id are then one value read from one lowered panel.
        var describedBy = (string?)null;
        RealizedElement? hoverPanel = null;
        if (anchored is { DescribesAnchor: true, OpenOnHover: true })
        {
            hoverPanel = OutsideTheSlot(() => BuildAnchorPanel(anchored));
            var words = WordsOf(hoverPanel);
            describedBy = words.Length > 0
                ? $"eq-tip-{StyleAtomizer.Hash(words)}"
                : $"eq-tip-at-{LoweringPath.Scope(_path)}";
        }

        // The menu/listbox panel's id is its place in the tree, as a label's and a cell's are, and the client writes the
        // same one: a panel with a motion is in the server's page while it is closed, so hydration compares it (#2913). Not
        // a hash of its words: an adaptive shell draws the same menu twice, and two panels of one id would send
        // aria-activedescendant to whichever stands first.
        var panelId = anchored.PanelRole != AnchorPanelRole.None ? $"eq-panel-{LoweringPath.Scope(_path)}" : null;

        // The name a listbox takes from the textarea it completes (TS twin): a combobox names the list it controls,
        // and a textbox does not, so the list is named after the field, as a web autocomplete labels its listbox by
        // its input.
        string? listName = null;
        if (Lower(anchored.Anchor, horizontalAxis: null, LoweringPath.Child) is { } anchor)
        {
            // What a screen reader reads AFTER the control's name — whether or not the panel is
            // visually revealed. On the anchor's root, which for the ordinary Tooltip(child:
            // IconButton) IS the focusable button, or on the control a pressable at the root lent
            // itself to (#2319): that wrapper is no stop, the control is.
            if (describedBy is not null) (LentControlOf(anchor) ?? anchor).AriaDescribedBy = describedBy;

            // The anchor's half of the menu/listbox pattern, on the element the keyboard is in while
            // the panel shows: the trigger button at the anchor's root, or the text control of a field
            // the anchor holds, which keeps the focus while the arrows walk the list (#1083). A screen
            // reader follows an aria-activedescendant only on the focused element.
            if (panelId is not null)
            {
                // A trigger a pressable made of a control (a Menu's icon button) is that control, which carries it (#2319).
                var keyed = TextControlIn(anchor) ?? LentControlOf(anchor) ?? anchor;
                keyed.AriaHasPopup = anchored.PanelRole switch
                {
                    AnchorPanelRole.Listbox => "listbox",
                    AnchorPanelRole.Dialog => "dialog",
                    _ => "menu",
                };
                // A Select's FIELD is the combobox — the role rides the trigger, not the panel. A textarea stays
                // the textbox it is: HTML allows it no other role, so neither the combobox role nor the
                // aria-expanded only a combobox takes. The list it controls and the option it points at say one is
                // showing, as a code surface's own options make its door say (TS twin).
                var textarea = keyed is RealizedElement { Tag: "textarea" };
                if (anchored.PanelRole == AnchorPanelRole.Listbox && !textarea) keyed.Role = "combobox";
                if (anchored.PanelRole == AnchorPanelRole.Listbox && keyed is RealizedElement { Tag: "textarea" } field)
                    listName = field.AriaLabel ?? field.RawAttributes?.GetValueOrDefault("aria-label");
                // A text control has no Pressable to say whether its list shows, so it says so here; a trigger
                // says it itself (Pressable.Expanded).
                if (anchored.PanelRole == AnchorPanelRole.Listbox && !ReferenceEquals(keyed, anchor) && !textarea)
                    keyed.AriaExpanded = anchored.Open;
                if (anchored.Open)
                {
                    keyed.AriaControls = panelId;
                    // The highlight the arrows move, stated — otherwise it is only paint, and a
                    // screen reader following the keyboard hears nothing move.
                    if (anchored.ActiveIndex >= 0)
                        keyed.AriaActiveDescendant = $"{panelId}-{anchored.ActiveIndex}";
                }
                // A code surface's door a listbox hangs from (a formula bar's field, whose list stands outside its
                // clip, #989): while its list shows, a field that completes from it (TS twin).
                if (anchored.PanelRole == AnchorPanelRole.Listbox && !ReferenceEquals(keyed, anchor) && anchored.Open
                    && keyed is RealizedElement { ClassName: "eq-code-input", RawAttributes: { } door })
                    door["aria-autocomplete"] = "list";
            }
            // A painted scrim dims the PAGE, never its own anchor — the anchor lifts above it.
            // Snap panels gate the class on Open (position+z the closed state shouldn't pay for);
            // Motion panels keep it ALWAYS — the scrim is still fading out after close, and an
            // anchor that dropped behind it would dim mid-exit.
            if (anchored is { ScrimStyle: not null, OnDismiss: not null }
                && (anchored.Open || anchored.Motion is not null))
                anchor.ClassName = string.IsNullOrEmpty(anchor.ClassName)
                    ? "eq-anchor-above" : $"{anchor.ClassName} eq-anchor-above";
            host.Children.Add(anchor);
        }

        if (anchored.OpenOnHover)
        {
            hoverPanel ??= OutsideTheSlot(() => BuildAnchorPanel(anchored));
            if (describedBy is not null)
            {
                hoverPanel.Role = "tooltip";
                hoverPanel.Id = describedBy;
            }
            host.Children.Add(hoverPanel);
            return host;
        }

        // Open/close MOTION keeps the panel and scrim MOUNTED in both states (same tree shape →
        // element identity survives the swap → the CSS transitions glide); without it, closed
        // renders nothing (the historical snap).
        if (!anchored.Open && anchored.Motion is null) return host;

        // Mega-menu dimming: ScrimStyle PAINTS the outside-tap scrim (background/gradient/
        // backdrop-blur, a full Box) instead of the historical invisible one — one element serves
        // both the dismissal and the page veil.
        var scrimBox = new Box((anchored.ScrimStyle ?? default) with { Width = SizeValue.Fill, Height = SizeValue.Fill });
        if (anchored.OnDismiss is { } dismiss
            && OutsideTheSlot(() => Lower(
                new Pressable(scrimBox, dismiss, label: "Dismiss"), horizontalAxis: null, LoweringPath.Scrim)) is { } scrim)
        {
            scrim.ClassName = string.IsNullOrEmpty(scrim.ClassName)
                ? "eq-anchor-scrim" : $"{scrim.ClassName} eq-anchor-scrim";
            if (anchored.Motion is { } scrimMotion)
            {
                // The scrim cross-fades with the panel; closed it is hidden — invisible, out of
                // hit-testing AND the focus order (visibility rides the transition on the way out).
                scrim.Style ??= new HtmlStyle();
                scrim.Style.Transition = MotionTransition(scrimMotion, withTransform: false, anchored.Open);
                if (!anchored.Open)
                {
                    scrim.Style.Opacity = "0";
                    scrim.Style.Visibility = "hidden";
                    scrim.Style.PointerEvents = "none";
                    if (scrim is RealizedElement realized) (realized.RawAttributes ??= [])["inert"] = "";
                }
            }
            host.Children.Add(scrim);
        }

        var openPanel = OutsideTheSlot(() => BuildAnchorPanel(anchored));
        if (panelId is not null)
        {
            openPanel.Role = anchored.PanelRole switch
            {
                AnchorPanelRole.Listbox => "listbox",
                // A panel holding a COMPOSITE (C15's calendar): focus moves INTO it, so it is a
                // dialog, and its rows are not items the trigger's activedescendant can point at.
                AnchorPanelRole.Dialog => "dialog",
                _ => "menu",
            };
            openPanel.Id = panelId;
            if (listName is { Length: > 0 }) openPanel.AriaLabel = listName;
            // Number the item rows IN TREE ORDER — the ids aria-activedescendant points at. Tree
            // order is the one thing both producers agree on without sharing any state.
            var next = 0;
            NumberItemRows(openPanel, panelId, ref next);
        }
        host.Children.Add(openPanel);
        return host;
    }

    /// <summary>Walks the lowered panel and ids every menuitem/option row: <c>{panelId}-0</c>,
    /// <c>-1</c>… in tree order — the TS twin numbers the same way.</summary>
    private void NumberItemRows(HtmlElement element, string panelId, ref int next)
    {
        if (element.Role is "menuitem" or "option")
        {
            element.Id = $"{panelId}-{next}";
            next++;
        }
        foreach (var child in element.Children)
            if (child is HtmlElement childElement)
                NumberItemRows(childElement, panelId, ref next);
    }

    /// <summary>The words a LOWERED element says, in reading order: the text of the element and of every
    /// element under it. What the tooltip's id hashes (<see cref="LowerAnchored"/>), read after the panel is
    /// lowered because a component in it has no words before it is built. TS twin: <c>wordsOf</c>.</summary>
    private string WordsOf(IComponent node)
    {
        if (node is not HtmlElement element) return "";
        return string.Concat(element.InnerHtml, string.Concat(element.Children.Select(WordsOf)));
    }

    /// <summary>The panel's visible text, flattened — what the menu's panel id hashes. Walking the
    /// VISUAL tree (not the lowered one) keeps the answer identical on both producers.
    /// <para>
    /// PlainContent, not Content: a paragraph built from RUNS has an empty Content, so every
    /// styled panel hashed the same empty string and shared one id with all the others — and the
    /// aria-describedby pointing at it then named somebody else's panel.
    /// </para></summary>
    private string TextContentOf(VisualNode node) => node switch
    {
        Text text => text.PlainContent,
        Box box => box.Child is { } child ? TextContentOf(child) : "",
        FlexNode flex => string.Concat(flex.Children.Select(TextContentOf)),
        Pressable pressable => TextContentOf(pressable.Child),
        Group group => TextContentOf(group.Child),
        Control control => TextContentOf(control.Child),
        MergeSemantics merge => TextContentOf(merge.Child),
        ExcludeSemantics exclude => TextContentOf(exclude.Child),
        Semantics part => TextContentOf(part.Child),
        _ => "",
    };

    private RealizedElement BuildAnchorPanel(Anchored anchored)
    {
        var top = anchored.Placement is AnchorPlacement.TopStart or AnchorPlacement.TopEnd
            or AnchorPlacement.TopCenter;
        // HOVER BRIDGE: for hover-open panels the gap must be PADDING (part of the hoverable
        // area), not margin — crossing a margin gap leaves the host's :hover for a few pixels and
        // the panel vanishes before the pointer reaches it. Click-open panels keep the margin
        // (padding would catch the outside-tap on the gap strip).
        var bridge = anchored.OpenOnHover;
        // A panel at a point of the anchor (#1531) takes no edge's class: its corner stands at the point, plus the
        // gap on both axes, as Photon places it. TS twin: lowerAnchored.
        var at = anchored.At;
        if (at is not null) top = false;
        var panel = new RealizedElement("div")
        {
            ClassName = "eq-anchor-panel" + (at is null ? " " + PlacementClass(anchored.Placement) : "")
                + (anchored.MatchAnchorWidth ? " eq-anchor-match" : ""),
            Style = new HtmlStyle
            {
                Top = at is { } point ? TokenCss.Px(point.Y) : null,
                Left = at is { } corner ? TokenCss.Px(corner.X) : null,
                MarginLeft = at is not null && !bridge ? TokenCss.Px(anchored.Gap) : null,
                MarginTop = !top && !bridge ? TokenCss.Px(anchored.Gap) : null,
                MarginBottom = top && !bridge ? TokenCss.Px(anchored.Gap) : null,
                PaddingTop = !top && bridge ? TokenCss.Px(anchored.Gap) : null,
                PaddingBottom = top && bridge ? TokenCss.Px(anchored.Gap) : null,
                // A hover panel at rest is HIDDEN, not only transparent: opacity takes it out of
                // sight and leaves it in the accessibility tree, so a reader met a closed tooltip as a
                // line of its own (#1329). The theme's reveal rules show it on hover and on keyboard
                // focus, and it stays the anchor's description while hidden (aria-describedby reads a
                // hidden element it names).
                Visibility = bridge ? "hidden" : null,
            },
        };
        // A press on what the panel holds that is no control moves no keyboard: the browser would end the editing of the
        // field behind the panel. DECLARED here, as the server dispatches none and the parity net compares the lowered
        // tree; the client twin installs the handler (lowerAnchored).
        panel.OnMouseDown = static _ => { };
        if (anchored.Motion is { } motion && !anchored.OpenOnHover)
        {
            // Open/close glide: fade + a MotionLiftDp nudge toward the anchor (up for bottom
            // placements, down for top). Closed ends visibility:hidden — gone from hit-testing
            // and the Tab order once the exit completes. It is inert too, as a closed overlay is: its controls are no
            // stops of the focus manager's, so an autofocus in it asks each time the panel opens, as on Photon, which
            // draws no closed panel (#2913).
            panel.Style.Transition = MotionTransition(motion, withTransform: true, anchored.Open);
            if (!anchored.Open)
            {
                panel.Style.Opacity = "0";
                panel.Style.Transform = $"translateY({TokenCss.Px(top ? Anchored.MotionLiftDp : -Anchored.MotionLiftDp)})";
                panel.Style.Visibility = "hidden";
                panel.Style.PointerEvents = "none";
                panel.RawAttributes = new Dictionary<string, string> { ["inert"] = "" };
            }
        }
        // A layer of a live tree is SHOWN before it lowers, so its components build in the slot
        // that keeps them; a frame that lowers no panel leaves the slot to be taken out at its end.
        var layer = _frame?.Show(anchored, anchored.Panel) ?? anchored.Panel;
        // A panel is a layer of its own on Photon, so it is a scope here too: a dialog panel takes the parts inside it, as
        // a modal layer does, and any other panel drops them (#1916, TS twin).
        var mark = _naming.Begin();
        // The panel is a layer of its own: no box outside it claims a mark inside it (#3011).
        var around = _cutout;
        _cutout = null;
        var shown = Lower(layer, horizontalAxis: null, LoweringPath.Second);
        _cutout = around;
        if (shown is { } content)
            panel.Children.Add(content);
        if (anchored.PanelRole == AnchorPanelRole.Dialog) _naming.Container(mark, panel);
        else _naming.Boundary(mark);
        return panel;
    }

    /// <summary>
    /// The transition list of a layer kept mounted while it is closed (an overlay, an anchored panel, its scrim): opacity
    /// (+ transform for the panel), each on the entry of the motion its channel takes (#2728), and visibility on the way OUT
    /// alone, on the fade's, where it flips at the fade's end, which is what parks a closed layer outside hit-testing and the
    /// focus order without JS. A browser takes the transition of the style it changes to, so an opening layer is visible at
    /// once. With visibility in that list too it was still hidden in the frame it opened in, at the transition's start, and
    /// the browser refused the focus of everything in it (#2913). A motion of one entry moves all three whatever channels it
    /// names, as it always did.
    /// </summary>
    private static string MotionTransition(TransitionSpec motion, bool withTransform, bool open)
    {
        var whole = motion.Others is null ? TokenCss.Timing(motion) : null;
        var fade = whole ?? TokenCss.Timing(motion, StyleChannels.Opacity);
        var move = withTransform ? whole ?? TokenCss.Timing(motion, StyleChannels.Transform) : null;
        var visibility = open ? null : fade ?? move;
        var list = string.Join(", ", new[] { ("opacity", fade), ("transform", move), ("visibility", visibility) }
            .Where(entry => entry.Item2 is not null)
            .Select(entry => $"{entry.Item1} {entry.Item2}"));
        return list.Length > 0 ? list : "none";
    }

    private string PlacementClass(AnchorPlacement placement) => placement switch
    {
        AnchorPlacement.BottomEnd => "eq-anchor-b-end",
        AnchorPlacement.TopStart => "eq-anchor-t-start",
        AnchorPlacement.TopEnd => "eq-anchor-t-end",
        AnchorPlacement.BottomCenter => "eq-anchor-b-center",
        AnchorPlacement.TopCenter => "eq-anchor-t-center",
        _ => "eq-anchor-b-start",
    };

    /// <summary>
    /// The system's own margins, which only the HOST knows — so the browser fills them:
    /// <c>env(safe-area-inset-*)</c> is zero on a display with no cutouts and the real number on one
    /// that has them. An edge the caller left out gets its own padding, or none.
    /// </summary>
    private HtmlElement LowerSafeArea(SafeArea safeArea)
    {
        string Inset(SafeEdges edge, string name, float extra)
        {
            var env = $"env(safe-area-inset-{name}, 0px)";
            if (!safeArea.Edges.HasFlag(edge)) return TokenCss.Px(extra);
            return extra == 0 ? env : $"calc({env} + {TokenCss.Px(extra)})";
        }

        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                PaddingTop = Inset(SafeEdges.Top, "top", safeArea.Extra.Top),
                PaddingBottom = Inset(SafeEdges.Bottom, "bottom", safeArea.Extra.Bottom),
                PaddingLeft = Inset(SafeEdges.Start, "left", safeArea.Extra.Start),
                PaddingRight = Inset(SafeEdges.End, "right", safeArea.Extra.End),
            },
        };

        if (Lower(safeArea.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
        {
            // Transparent to its child's size, as Photon measures it: the insets go around whatever
            // the child takes, so a child that fills makes the area fill, the insets inside it. Read
            // off what the child LOWERED to, because the child is a component as often as not (a
            // rail, a page), and only what it built says whether it fills. Without it the area hugged
            // on the web: a page beside an overlay stood at its content's width, and a rail stopped
            // at its last destination instead of reaching the bottom of the window.
            // The whole width contract, as every wrapper carries it: a fill AND its cap, or a capped
            // child would sit at the start of a full-width area with nothing to centre it.
            if (TakeAllItAsksFor(element.Style, child)) element.Style.BoxSizing = "border-box";
            element.Children.Add(child);
        }
        return element;
    }

    /// <summary>
    /// Gives a wrapper's own style the axes the child it holds asks its parent for all of (<see cref="AsksForAll"/>), with
    /// the child's cap, and answers whether it asked for any. The TypeScript twin is <c>takeAllItAsksFor</c>.
    /// </summary>
    private static bool TakeAllItAsksFor(HtmlStyle style, HtmlElement child)
    {
        var (width, height, cap) = AsksForAll(child);
        // FILL means the parent's extent, never more, as LowerFlex writes it: a flex item's
        // automatic minimum would let one long line grow the wrapper past its parent.
        if (width) (style.Width, style.MaxWidth, style.MinWidth) = ("100%", cap ?? style.MaxWidth, "0");
        if (height) (style.Height, style.MinHeight) = ("100%", "0");
        return width || height;
    }

    /// <summary>
    /// The axes a lowered element asks its parent for all of (`100%`), and its width cap, read
    /// through every element that draws no box (<see cref="DrawsNoBox"/>): the display:contents
    /// wrapper a reporting wrapper lowers to, and an <see cref="AdaptiveNode"/>'s gates, where every
    /// arm has to ask it, because the page's media rules show one arm at a time and the parent cannot
    /// know which. Photon lays out the one arm its window resolves; an area around arms that all
    /// fill fills there whichever it is (the Wallet's page, with a bar on a phone and a rail on a
    /// desktop). The TypeScript twin is <c>asksForAll</c>.
    /// </summary>
    private static (bool Width, bool Height, string? Cap) AsksForAll(HtmlElement element)
    {
        if (DrawsNoBox(element))
        {
            var inner = element.Children.OfType<HtmlElement>().Select(AsksForAll).ToList();
            return inner.Count switch
            {
                0 => (false, false, null),
                1 => inner[0],
                _ => (inner.All(arm => arm.Width), inner.All(arm => arm.Height), null),
            };
        }
        return (element.Style?.Width == "100%", element.Style?.Height == "100%", element.Style?.MaxWidth);
    }

    /// <summary>
    /// Whether a lowered element takes the width its parent gives it, as a block with no width of its own does: a
    /// <c>div</c>, or a text, which is a block whatever its tag. A button, a link, a picture and a drawing are as wide
    /// as what they hold. Read through every element that draws no box, as <see cref="AsksForAll"/> reads it. The
    /// TypeScript twin is <c>takesTheWidthItIsGiven</c>.
    /// </summary>
    private static bool TakesTheWidthItIsGiven(HtmlElement element)
    {
        if (DrawsNoBox(element))
        {
            var inner = element.Children.OfType<HtmlElement>().ToList();
            return inner.Count > 0 && inner.All(TakesTheWidthItIsGiven);
        }
        return element.Style?.Width is null
            && (element is RealizedElement { Tag: "div" }
                || element.Style?.Display is Display.Block or Display.WebkitBox);
    }

    /// <summary>
    /// The stacking PLANES, because CSS gives you one number and a page needs three.
    /// <para>
    /// CONTENT is elevation 1–5 — the design system's own scale, and the only one an author names.
    /// CHROME is above all of it: a pinned header is not a raised card, and nothing an author does
    /// inside the content should be able to scroll over it. Overlays sit above chrome, positioned
    /// by their own layer rather than by a number.
    /// </para>
    /// <para>
    /// Chrome is TWO bands, not one. A floating header and a pinned rail are both chrome, and on
    /// one number they TIE — so the winner is whichever comes later in the document, which is the
    /// page's structure deciding a paint order nobody chose. Reported by the site: a rail pinned on
    /// one page painted over the open mega menu of the header, and the header's own panel could not
    /// climb out because its z-index lives inside the header's stacking context. Floating chrome
    /// outranks pinned chrome by construction, because a header whose dropdown falls behind the
    /// page is not a trade-off anybody wants to be offered.
    /// </para>
    /// <para>
    /// Photon draws the same planes by paint order instead of a number (#2160): a node's other children
    /// first, then its pinned ones, then its floating ones (<c>EmitVisitor</c>), so a pinned header is
    /// above the rows scrolled under it on both targets.
    /// </para>
    /// <para>
    /// Every pinned header is written at this one number. A header inside a section that scrolls under another
    /// header is one step lower: the runtime counts what it stands under once the page is in the document
    /// (<c>pinned-layers.ts</c>, #2337), since how the two stand is a fact of the whole page, and the theme's sheet
    /// subtracts it.
    /// </para>
    /// </summary>
    internal const string PinnedLayer = "100";

    /// <summary>Floating chrome — see <see cref="PinnedLayer"/> for why it is a band of its own.</summary>
    private const string FloatingChromeLayer = "110";

    /// <summary>Spec S7: scroll-anchored chrome — in flow until scrolling would push it out, then
    /// pinned at <c>Offset</c> from the viewport start (CSS <c>position: sticky</c>; v1 vertical).</summary>
    private HtmlElement LowerPinned(Pinned pinned)
    {
        // A COLLAPSING header scrolls away by its collapse range before it sticks, so it pins that much above its
        // Offset: a negative `top`, which a sticky box honours (#1558). A floating header is fixed to the viewport and
        // scrolls nowhere, so it has nothing to give up. The TypeScript twin is `lowerPinned`.
        var collapses = !pinned.Float && pinned.CollapseExtent > 0;
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                // FLOATING chrome (the fixed header) paints above the page and takes no layout
                // space; plain pinned stays in flow and pins when scrolling reaches it.
                Position = pinned.Float ? Position.Fixed : Position.Sticky,
                Top = TokenCss.Px(collapses ? pinned.Offset - pinned.CollapseExtent : pinned.Offset),
                Left = pinned.Float ? "0" : null,
                Right = pinned.Float ? "0" : null,
                // As tall as its content, whatever holds it: a sticky box travels inside its parent, and one stretched to
                // its parent's height, by a Flexible's slot or a row that stretches, has nowhere to go (#2590).
                Height = pinned.Float ? null : "fit-content",
                // CHROME, above anything the CONTENT can reach. Plain pinned used to sit at 1, one
                // step above nothing, which is a number competing with other numbers: a raised card
                // (elevation carries 1–5 now) or a deep enough stack cell would out-stack the pinned
                // header and scroll straight over it. Chrome is not "slightly raised content", it is
                // a different plane, and saying so here is what keeps the author out of the argument.
                // FLOATING chrome is a band above PINNED chrome, so a header and a rail on one page
                // do not tie and let document order pick the winner.
                ZIndex = pinned.Float ? FloatingChromeLayer : PinnedLayer,
                // Spec S6: the scrolled swap GLIDES (the design's transparent-until-scrolled bar
                // fades its veil in) instead of flipping in one frame.
            },
        };

        // SCROLL-LINKED diff: every member of it, through the builder a box's states use, over the
        // header's own base (#506). It wrote four members of seven and a border alone, so an
        // Elevation, the one a developer reaches for first (Flutter's `scrolledUnderElevation`), a
        // Gradient, a Transform and the Shadows did nothing. Each declaration lands in the scrolled
        // variant, which applies while the runtime marks the header scrolled.
        // A header's chrome is no box and states no size, so a scrolled style that sets one is refused (#2569).
        // The header's chrome, as a box's: its scrolled state over no resting style, which is where its border finds
        // no room and draws inside the header's edge (#712).
        var chrome = new BoxStyle { Transition = pinned.Transition, Scrolled = pinned.ScrolledStyle };
        StyleDiff.RequireStatedSize(chrome);
        var glides = new GlideTimings(pinned.Transition, GlideTimings.NamedBy(pinned.ScrolledStyle));
        element.Style!.Transition = TokenCss.WholeList(glides);
        foreach (var (property, value) in glides.Declarations()) Declare(element.Style!, property, value);
        // A scrolled border is drawn in the border's slot, which the header declares and reads as a box does.
        if (DeclareBorderSlot(element.Style!, chrome)) element.Style!.BoxShadow = ShadowList(chrome);
        if (pinned.ScrolledStyle is { IsEmpty: false } scrolled)
        {
            element.ScrolledDeclarations.AddRange(DiffDeclarations(scrolled, chrome));
            // The header says no foreground at rest, so a section under it reads the scrolled one from the cascade.
            if (scrolled.Foreground is not null) element.ScrolledDeclarations.Add((InkVariable, InheritedInk));
            // And a header that paints is in the way of what scrolls under it, where the stack it is a layer of is not (#2865).
            if (Paints(scrolled)) element.ScrolledDeclarations.Add(("pointer-events", "auto"));
        }

        if (Lower(pinned.Child, horizontalAxis: null, LoweringPath.Child) is { } child)
            element.Children.Add(child);
        // Marked so the runtime can MEASURE it: a bookmark keeps room above itself equal to the
        // chrome that would cover it, and the height of a content-sized bar is not knowable here.
        // Emitted by SSR too, or the hydrated DOM would differ from this one by an attribute.
        (element.DataAttributes ??= new Dictionary<string, string>())["eq-pinned"] = "1";
        // And how far it collapses, for the runtime to publish the fraction the boxes inside blend by (#1558).
        if (collapses) element.DataAttributes["eq-collapse"] = TokenCss.Number(pinned.CollapseExtent);

        return element;
    }

    /// <summary>Spec A6 lowering: native browser scrolling — <c>overflow-y/x: auto</c> on the axis
    /// (the browser owns physics, momentum and the scrollbar); the cross axis stays hidden so content
    /// never leaks. The offset the view starts at is not written here: a page is sent at the top, and the
    /// runtime scrolls the element once it is there (scroll-viewports.ts).</summary>
    private HtmlElement LowerScrollView(ScrollView scroll, bool? horizontalAxis)
    {
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                // A scroller takes the pointer — the wheel, the drag, the touch — so it declares
                // itself a target: `none` inherits from any transparent row above it, and a
                // scroller that is not a target does not scroll.
                PointerEvents = "auto",
                Width = Size(scroll.Width),
                // A scroll view IS the window its parent gives it — never its content. Native gets
                // that from layout (bounds in, clip always); an auto-height overflow div grows with
                // the content instead and scrolls nothing, so the web mirror defaults to 100%.
                Height = Size(scroll.Height, vertical: true) ?? "100%",
                OverflowY = scroll.Axis is ScrollAxis.Vertical or ScrollAxis.Both ? "auto" : "hidden",
                OverflowX = scroll.Axis is ScrollAxis.Horizontal or ScrollAxis.Both ? "auto" : "hidden",
                // …and it must never be PUSHED wider than that window either. A flex item's
                // min-width is `auto` by default, so one long line of code (the playground's
                // generated module) grew the scroller, its ancestors, and the whole 1440px page
                // to 3134px instead of scrolling. min-width:0 + max-width:100% break the chain
                // exactly where the promise lives; native gets it from layout for free.
                MinWidth = "0",
                MinHeight = "0",
                MaxWidth = "100%",
                // That lets a line squeeze it, and a size the app fixed on the line's axis is not
                // squeezed: fixed is fixed, on both targets (see Rigid, #1186). On the other axis the
                // line has nothing to take, and a hugging scroller still gives way.
                FlexShrink = (horizontalAxis is true && scroll.Width.Kind == SizeKind.Fixed)
                    || (horizontalAxis is false && scroll.Height.Kind == SizeKind.Fixed) ? "0" : null,
                // The offset is the app's and the reader's, never the browser's guess. Scroll
                // anchoring moved it whenever a windowed list swapped the rows above what was on
                // screen, and a match the code editor's find had brought into view slid back out.
                // Photon anchors nothing (TS twin: lowerScrollView).
                OverflowAnchor = "none",
            },
        };
        var horizontal = scroll.Axis == ScrollAxis.Horizontal;
        // Content that FILLS the viewport is the item of the scroller's flex line, and so is each ARM of
        // an adaptive child, whose gates are display:contents (TS twin: lowerScrollView).
        var child = scroll.FillViewport
            ? At(LoweringPath.Child, () => Place(scroll.Child, arm => FillsViewport(Lower(arm, horizontalAxis: null), horizontal)))
            : Lower(scroll.Child, horizontalAxis: null, LoweringPath.Child);
        if (child != null) element.Children.Add(child);
        // A scroll view nothing inside of which takes the keyboard is a Tab stop itself, so a person without a pointer
        // can scroll it with the keys a focused scroller takes, as a browser's own scrollers now are (#2433, TS twin).
        if (child is HtmlElement content && !Focusables.Holds(content)) (element.RawAttributes ??= new())["tabindex"] = "0";
        if (scroll.FillViewport)
        {
            // A flex line on the axis: the content grows to the content box, which a scrollbar that
            // takes space is outside of, so it never makes a scroller around it scroll, and needs no
            // percentage to resolve. Across, the line's stretch gives it the breadth.
            element.Style!.Display = Display.Flex;
            element.Style.FlexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
        }
        return element;
    }

    /// <summary>
    /// An item of a scroller's line that fills its viewport (TS twin: <c>fillsViewport</c>): it never shrinks
    /// under its content, and it grows to the viewport on the scroll axis unless it states a length there, a
    /// fixed size or the window's (<c>px</c>, <c>100vh</c> or <c>calc</c>), which stands, as it does on Photon and across
    /// under the line's stretch. So does a <see cref="Pinned"/>'s height, its content's (#2590); a WIDTH of the content's is
    /// a wrapper's, whose child may fill. Its own flex-shrink is replaced, never joined. Through a wrapper that draws no
    /// box, the items are the first descendants that draw one (#1158).
    /// </summary>
    private static HtmlElement? FillsViewport(HtmlElement? lowered, bool horizontal)
    {
        if (lowered is null) return null;
        // A wrapper that draws no box (an InView, an arm's gate) is not the line's item: its children are.
        if (DrawsNoBox(lowered))
        {
            foreach (var inner in lowered.Children.OfType<HtmlElement>()) FillsViewport(inner, horizontal);
            return lowered;
        }
        lowered.Style ??= new HtmlStyle();
        var own = (horizontal ? lowered.Style.Width : lowered.Style.Height)?.Trim();
        if (own is null || !(own.EndsWith("px", StringComparison.Ordinal) || own.EndsWith("vh", StringComparison.Ordinal)
                || own.EndsWith("vw", StringComparison.Ordinal) || own.StartsWith("calc(", StringComparison.Ordinal)
                || (!horizontal && own == "fit-content")))
            lowered.Style.FlexGrow = "1";
        lowered.Style.FlexShrink = "0";
        return lowered;
    }

    // The two halves of CSS `place-items` = "<align> <justify>" (vertical then horizontal).
    /// <summary>Horizontal anchor of the 9-point alignment → flex justify-content.</summary>
    private JustifyContent AlignmentJustify(Alignment align) => ((int)align % 3) switch
    {
        1 => JustifyContent.Center,
        2 => JustifyContent.FlexEnd,
        _ => JustifyContent.FlexStart,
    };

    /// <summary>Vertical anchor of the 9-point alignment → flex align-items.</summary>
    private AlignItem AlignmentAlign(Alignment align) => ((int)align / 3) switch
    {
        1 => AlignItem.Center,
        2 => AlignItem.FlexEnd,
        _ => AlignItem.FlexStart,
    };
    /// <summary>
    /// Phase C viewport layer: a generated fixed inset-0 stacking layer (.eq-overlay) — the child
    /// owns its composition (scrim, centering) from the ordinary vocabulary. Fixed positioning
    /// escapes the page flow visually without a portal; keep Overlays out of transformed subtrees
    /// (LoopMotion) — CSS transforms re-anchor fixed descendants.
    /// </summary>
    private HtmlElement LowerOverlay(Overlay overlay)
    {
        var element = new RealizedElement("div")
        {
            ClassName = overlay.Modal ? "eq-overlay" : "eq-overlay eq-overlay-passthrough",
        };
        // §10 dialog semantics + the trap marker (TS twin: lowerOverlay). A modal, OPEN layer is a
        // dialog: aria-modal is what tells assistive tech the page behind is inert, tabindex=-1
        // makes the container able to hold the focus when it has no control, and data-eq-trap is the marker the
        // client's controller discovers after each pass — SSR emits no listeners, exactly as
        // Pressable's click and Shortcut's chord don't. A toast layer is none of this, and a
        // closed one is not a dialog right now.
        if (overlay.Modal && overlay.Open)
        {
            // alertdialog is the assertive sibling — a destructive confirm interrupts; everything
            // else about the layer is identical. The label is the dialog's NAME: without one a
            // screen reader says a wall appeared but not which.
            element.Role = overlay.Alert ? "alertdialog" : "dialog";
            element.AriaModal = true;
            element.AriaLabel = Name(overlay.Label);
            element.TabIndex = -1;
            element.RawAttributes = new Dictionary<string, string> { ["data-eq-trap"] = "" };
        }
        if (overlay.Motion is { } motion)
        {
            // Keep-mounted open/close (the Anchored.Motion twin): the layer fades both ways, and a
            // closed one is hidden — gone from hit-testing and the focus order. It is inert too, which is how the focus
            // manager's driver knows its controls are no stops: visibility is a style, and reading one costs a layout.
            element.Style = new HtmlStyle { Transition = MotionTransition(motion, withTransform: false, overlay.Open) };
            if (!overlay.Open)
            {
                element.Style.Opacity = "0";
                element.Style.Visibility = "hidden";
                element.Style.PointerEvents = "none";
                element.RawAttributes = new Dictionary<string, string> { ["inert"] = "" };
            }
        }
        var layer = _frame?.Show(overlay, overlay.Child) ?? overlay.Child;
        // A layer is a room of its own: no box outside it claims a mark inside it (#3011).
        var around = _cutout;
        _cutout = null;
        var shown = Lower(layer, horizontalAxis: null, LoweringPath.Child);
        _cutout = around;
        if (shown is { } child)
            element.Children.Add(child);
        return element;
    }
    /// <summary>
    /// A box that paints NOTHING and holds nothing is the vocabulary's way of saying "draw nothing"
    /// — `if (!Open) return new Box();` in Drawer, `if (field is null) return new Box();` in
    /// FormInput, and the same line in the docs for a capability a target does not have.
    /// <para>
    /// Saying it must also mean "intercept nothing". Inside a Stack the element is stretched to the
    /// whole cell and given the layer's z-index, so a CLOSED drawer covered the viewport with an
    /// invisible, fully interactive rectangle: on a phone the shell's own menu button could not be
    /// tapped, and every tap landed on a layer that was not there. Programmatic clicks in tests hit
    /// the element directly, which is why nothing noticed.
    /// </para>
    /// <para>
    /// The ELEMENT stays: removing it would change child counts, and the pressed/focus mechanics
    /// select `> :first-child`. Only its ability to be a target goes.
    /// </para>
    /// </summary>
    private bool PaintsNothing(Box box) =>
        box.Child is null
        && box.Style.Background is null
        && box.Style.Border.IsNone
        && box.Style.Elevation == 0;

    /// <summary>Whether a state's look paints a surface, a fill, a border or a shadow, on a box that has none.</summary>
    private static bool Paints(StyleDiff diff) =>
        diff.Background is not null || diff.Border is { IsNone: false } || diff.Elevation > 0 || diff.Shadows is { Count: > 0 };

    /// <summary>
    /// The box's <c>transition</c>. What its collapsed look names is left out, since it follows the scroll exactly (#1558).
    /// A change to or from a fill that is not one colour applies at once (#2528), and CSS takes the transition from the
    /// style arrived at, so a box that can show such a fill, at rest or in a state, leaves <c>background-color</c> out too:
    /// entering the state and leaving it, the colour under the images changes with them. Where that leaves nothing and a
    /// state sets the fill, it says so all the same, because the first child of a pressable glides <c>background-color</c>
    /// by the theme's sheet. The twin is <c>boxTransition</c> in lowering/containers.ts.
    /// </summary>
    private static string? BoxTransition(in BoxStyle style, CollapsedLook? collapsed, GlideTimings glides)
    {
        var states = StateFills(style);
        var layered = !IsOneColor(style.Background) || states.Any(fill => !IsOneColor(fill));
        // A border drawn with an outline has its colour glide with the colours too.
        var outline = new StateBorders(style).HasOutline && collapsed?.Properties.Contains("outline-color") != true
            ? TokenCss.OutlineColorTransition(glides)
            : null;
        // A gap a state opens glides on the geometry channel (#3011).
        if (style.StatesCutout) outline = Joined(outline, TokenCss.CutoutTransition(glides));
        // The type a state changes glides with the geometry (#3010), where the motion names it.
        if (StyleDiff.ChangesType(style)) outline = Joined(outline, TokenCss.TypeTransition(glides));
        if (!layered && collapsed is null)
            return Joined(TokenCss.WholeList(glides), outline);

        var left = new HashSet<string>(collapsed?.Properties ?? (IEnumerable<string>)[], StringComparer.Ordinal);
        if (layered) left.Add("background-color");
        var kept = TokenCss.TransitionList(glides, TokenCss.Glided, left);
        var swaps = layered && (glides.Moves || states.Any(fill => fill is not null));
        return Joined(kept, outline) ?? (swaps ? "background-color 0s" : TokenCss.SaysNone(glides));
    }

    private static string? Joined(string? list, string? more) =>
        list is null ? more : more is null ? list : $"{list}, {more}";

    /// <summary>The fill each state of a box states, or null where it states none.</summary>
    private static Brush?[] StateFills(in BoxStyle style) =>
        [style.Hover?.Background, style.Focus?.Background, style.Pressed?.Background, style.Scrolled?.Background,
            style.Populated?.Background];

    /// <summary>Whether a fill is nothing or one colour, which a <c>background-color</c> alone draws.</summary>
    private static bool IsOneColor(Brush? fill) => fill is null or SolidBrush;

    /// <summary>
    /// A custom layout (#1556): the room is a box that fills, as a builder's is, positioned so its children's
    /// wrappers are placed against it, and hidden until they are. Each child stands in a wrapper at the origin that
    /// passes the pointer through, and inside it the box its bounds are set on. The browser sets each wrapper to the
    /// room the delegate gives the child, reads the box, and moves the wrapper to the child's offset.
    /// </summary>
    private HtmlElement LowerCustomLayout(IReadOnlyList<LayoutId> children)
    {
        var element = LowerBox(UnbuiltBuilder);
        var style = element.Style ??= new HtmlStyle();
        style.Position = Position.Relative;
        style.Visibility = "hidden";
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (At(LoweringPath.Item(i), () => LowerLaidOutChild(child)) is { } wrapper) element.Children.Add(wrapper);
        }
        return element;
    }

    /// <summary>
    /// One child of a custom layout: a wrapper at the origin, a flex column that starts its child at its corner, as
    /// the room Photon measures a child's box in, and the child's box inside it, which takes the pointer.
    /// </summary>
    private HtmlElement? LowerLaidOutChild(LayoutId child)
    {
        var box = LowerBox(new Box(default, child.Child));
        (box.Style ??= new HtmlStyle()).PointerEvents = "auto";
        var wrapper = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                Position = Position.Absolute,
                Top = "0",
                Left = "0",
                Display = Display.Flex,
                FlexDirection = FlexDirection.Column,
                AlignItems = AlignItem.FlexStart,
                PointerEvents = "none",
            },
        };
        wrapper.Children.Add(box);
        // The wrapper is the LayoutId's element, which nothing dispatches, so it carries what every node's element
        // does: its key, which a reorder of the children matches, its bookmark and its origin (TS twin, #2566).
        return Decorate(child, wrapper);
    }

    /// <summary>
    /// The class every layout box carries, a Box and a Row or Column alike: its rule in the theme's stylesheet says
    /// `box-sizing: border-box` and `pointer-events: auto`, the two declarations every box made (#2283). A box that
    /// paints nothing outranks the second with an atomic `pointer-events: none`. The TypeScript twin writes the same
    /// name (<c>LAYOUT_BOX</c>).
    /// </summary>
    internal const string LayoutBox = "eq-box";

    /// <summary>The class of the element a stack puts around each of its layers, the cell of one it aligns and the anchor of
    /// one it places. It draws nothing, so the theme's stylesheet makes it no target: a press beside what the layer draws
    /// belongs to what lies under the layer, as in Flutter, whose RenderStack answers false for itself (#2865). What the layer
    /// holds speaks for itself. TS twin: <c>LAYER</c>.</summary>
    internal const string Layer = "eq-layer";

    private HtmlElement LowerBox(Box box)
    {
        var style = box.Style;
        // A state's size needs both of the box's own (#2569): the box then stands in a slot of its resting size.
        var sized = StyleDiff.RequireStatedSize(style);
        var corners = new StateCorners(style).Resting;
        var collapsed = CollapsedLookOf(style);
        var border = new CssBorder(style.Border);
        // A box whose border states a cutout draws its line by the pieces around the child it claims (#3011).
        var cut = style.StatesCutout ? new CssCutout(style.Border) : (CssCutout?)null;
        var padding = cut?.Padding(style.Padding) ?? border.Padding(style.Padding);
        var glides = GlidesOf(style);
        var element = new RealizedElement("div")
        {
            // Photon borders draw INSIDE the bounds, so border-box is the CSS-parity contract, and a box
            // that paints is a target: both are what every box declares, stated once by the class every
            // layout box carries (ThemeStylesheet, #2283) rather than as two atomic classes on each.
            ClassName = LayoutBox,
            Style = new HtmlStyle
            {
                // A CAP with no decided height bounds the child, as the layout engine does: as a
                // flex column, a child that may shrink takes the capped height, and any other keeps the
                // content height a block gave it. A child that asks for all the height is laid out by
                // LayOutAFillingChild instead, once it is lowered.
                Display = CapsItsChild(box) ? Display.Flex : null,
                FlexDirection = CapsItsChild(box) ? FlexDirection.Column : null,
                // A box in a slot takes the slot's size at rest, so whatever the parent does to the slot it does to the
                // box, and a state's rule states its own (#2569).
                Width = sized ? "100%" : Size(style.Width),
                Height = sized ? "100%" : Size(style.Height, vertical: true),
                FlexShrink = Rigid(style.Width, style.Height),
                // FILL is a CEILING: a flex/grid item's automatic minimum size overrides width,
                // so a Fill box grew past its parent to fit its longest content. An explicit
                // MinWidth still wins — the author asked for it.
                MinWidth = style.MinWidth > 0 ? TokenCss.Px(style.MinWidth)
                    : style.Width.Kind == SizeKind.Fill ? "0" : null,
                MinHeight = style.MinHeight > 0 ? TokenCss.Px(style.MinHeight)
                    : style.Height.Kind == SizeKind.Fill ? "0" : null,
                // The caps go through the same axis-aware translation as the sizes: Hug is
                // unbounded (null), a number is dp, and the window kind becomes a `calc` the
                // browser resolves per window.
                // In a slot, a Fill cap is the slot's to hold: here it would be a share of the resting size, and hold a
                // state's size to it.
                MaxWidth = sized && style.MaxWidth.Kind == SizeKind.Fill ? null : Size(style.MaxWidth),
                MaxHeight = sized && style.MaxHeight.Kind == SizeKind.Fill ? null : Size(style.MaxHeight, vertical: true),
                // Physical when the start and the end are equal, logical when they differ, so it mirrors (#1568).
                // The room a border keeps that CSS's border does not take is padding too (#712).
                Padding = TokenCss.Padding(padding),
                PaddingBlock = TokenCss.PaddingBlock(padding),
                PaddingInline = TokenCss.PaddingInline(padding),
                // The foreground the text and icons inside inherit when they name none (#614): CSS's
                // own inheritance is DefaultTextStyle's, so it is one declaration here.
                Color = style.Foreground is { } fg ? TokenCss.Value(fg) : null,
                BorderRadius = corners.IsZero ? null : TokenCss.Radius(corners),
                // The box's own shadows over its elevation's, as one box-shadow list (#2482).
                BoxShadow = ShadowList(style),
                // The container side of loop motion: children clip to the rrect (native PushClip twin).
                Overflow = style.Clip ? "hidden" : null,
                // Spec S1 — group opacity (native PushLayer twin), the center-anchored static
                // transform (paint-only), and the one-axis-derives aspect ratio.
                Opacity = style.Opacity is { } alpha && alpha < 1f ? TokenCss.Number(alpha) : null,
                // Spec S3 frosted glass (native BackdropBlur pass-split twin).
                BackdropFilter = style.BackdropBlur > 0 ? $"blur({TokenCss.Px(style.BackdropBlur)})" : null,
                // ELEMENT blur (blur-3xl glow washes) — this box's own pixels.
                Filter = style.Blur > 0 ? $"blur({TokenCss.Px(style.Blur)})" : null,
                Transform = style.Transform is { } transform ? TokenCss.Transform(transform) : null,
                AspectRatio = style.AspectRatio > 0 ? TokenCss.Number(style.AspectRatio) : null,
                // Spec S6 — changes to the covered channels GLIDE (hover diffs, the scrolled
                // variant, re-rendered values). Native fence: the style interpolator (snap).
                Transition = BoxTransition(style, collapsed, glides),
                // The CSS cursor mirror (Photon twin: a cursor region the host answers from).
                Cursor = style.Cursor != PointerCursor.Default ? TokenCss.Cursor(style.Cursor) : null,
                // "Draw nothing" means intercept nothing — see PaintsNothing. And the other
                // half, which the transparent-layout rule makes necessary: a box that DOES paint
                // has to say it is a target, because `none` inherits and any ancestor row may now
                // be carrying it. Targets declare themselves, through the layout box's class (which
                // says `auto`); everything else is passed through, by an atomic `none` that outranks it.
                PointerEvents = PaintsNothing(box) ? "none" : null,
            },
        };
        // The fill: its bottom colour as background-color and the layers over it as background images, the
        // first on top as CSS composes them (#1937, #2528).
        new BackgroundLayers(style.Background, _section, DrawsBorder(style)).WriteInto(element.Style!);
        // The border: CSS's own where it keeps room inside, an outline where it takes none (CssBorder).
        foreach (var (property, value) in cut is { } line
                     ? line.Declarations().Concat(CssCutout.Corners(corners)).Concat(CssCutout.Glide(glides, collapsed?.Properties))
                     : border.Declarations())
            Declare(element.Style!, property, value);
        if (cut is null) DeclareBorderSlot(element.Style!, style);
        // A channel a state states a motion for is a custom property, declared at rest and by the state's rule (#3012).
        foreach (var (property, value) in glides.Declarations()) Declare(element.Style!, property, value);
        // The colour of the caret of an entry inside, which CSS hands down (#3010).
        if (style.Content?.Caret is { } caret) element.Style!.CaretColor = TokenCss.Value(caret);
        if (StyleDiff.ChangesType(style)) StateRestingType(element, style);

        // ELEVATION DECIDES WHAT IS ON TOP, not just how deep the shadow is.
        //
        // It used to draw a shadow and nothing else, which is half a sentence: a raised surface that
        // anything drawn after it covers is not raised. The case that names it is chrome that pins
        // while the page scrolls — content passes over the header, and the only cures on offer were
        // a z-index on the node (CSS vocabulary, which the abstract layer does not speak) or moving
        // the chrome into a layer of its own (which is what Overlay is, and a pinned header is not).
        // Elevation is the word the design system already has for "above".
        if (style.Elevation > 0)
        {
            element.Style!.ZIndex = style.Elevation.ToString(System.Globalization.CultureInfo.InvariantCulture);
            // z-index needs a positioned box, and `relative` is the one that changes nothing else.
            // A box that already positions itself — pinned chrome, an absolute anchor — keeps its own.
            element.Style.Position ??= Position.Relative;
        }

        // A SIMULATED state REPLACES the base declarations; otherwise the diff rides the
        // pseudo-class it belongs to. Replacing rather than adding a second class of the same
        // property matters: atomic classes all have equal specificity, so two of them on one
        // element are decided by stylesheet insertion order — which depends on what the rest of
        // the page happened to emit first.
        var simulated = _simulated;
        if (box.Style.Hover is { IsEmpty: false } hover && !_inDisabledControl)
        {
            // Inside a control the hover is the control's, as the focus and the press are (#614); outside every
            // control it is the box's own. A disabled control shows none (#2602).
            if (simulated.HasFlag(SimulatedState.Hovered)) ApplyDiff(element.Style, hover, box.Style);
            else AppendDiff(element,
                _inControlNode ? StyleSink.NodeHover : _inEnabledControl ? StyleSink.ControlHover : ":hover",
                hover, box.Style);
        }
        // Focus and press are the CONTROL's states, so they go to the families that select every box
        // inside the control (#508), and they are laid over the base in the handoff's order: a
        // simulated press is written last, and wins, as the real one wins by specificity.
        if (box.Style.Focus is { IsEmpty: false } focus && !_inDisabledControl)
        {
            if (simulated.HasFlag(SimulatedState.Focused)) ApplyDiff(element.Style, focus, box.Style);
            else AppendDiff(element, _inControlNode ? StyleSink.NodeFocus : StyleSink.ControlFocus, focus, box.Style);
        }
        if (box.Style.Pressed is { IsEmpty: false } pressed && !_inDisabledControl)
        {
            if (simulated.HasFlag(SimulatedState.Pressed)) ApplyDiff(element.Style, pressed, box.Style);
            else AppendDiff(element, _inControlNode ? StyleSink.NodePressed : StyleSink.ControlPressed, pressed, box.Style);
        }
        // The control's POPULATED state (#3010), under the states above and over the scroll and the collapse: a rule on
        // the control, never a flag of this walk, so the server's page of a field with a value is populated before any
        // script runs. Outside every Control it never applies. A SIMULATED state was written into the resting
        // declarations, which this rule outweighs, so it is laid over the diff here, as over the scroll's below.
        if (box.Style.Populated is { IsEmpty: false } populated && _controlDepth > 0)
        {
            if (!_inDisabledControl && simulated.HasFlag(SimulatedState.Hovered) && box.Style.Hover is { IsEmpty: false } overHover)
                populated = LaidOver(populated, overHover);
            if (!_inDisabledControl && simulated.HasFlag(SimulatedState.Focused) && box.Style.Focus is { IsEmpty: false } overFocus)
                populated = LaidOver(populated, overFocus);
            if (!_inDisabledControl && simulated.HasFlag(SimulatedState.Pressed) && box.Style.Pressed is { IsEmpty: false } overPress)
                populated = LaidOver(populated, overPress);
            AppendDiff(element, StyleSink.NodePopulated + _controlDepth.ToString(System.Globalization.CultureInfo.InvariantCulture),
                populated, box.Style);
        }
        // The HEADER's scroll (#1769): the nearest pinned header around the box decides, whoever
        // lowers it, so it is a rule on the header's attribute and never a flag of this walk, which a
        // component boundary would hide. Its weight puts it under every state above.
        if (box.Style.Scrolled is { IsEmpty: false } headerScrolled)
        {
            // A SIMULATED state was written into the resting declarations above, which the scrolled
            // rule outweighs, so the state it pictures is laid over the scroll here, in the order a
            // real one wins, as Photon lays it.
            if (!_inDisabledControl && simulated.HasFlag(SimulatedState.Hovered) && box.Style.Hover is { IsEmpty: false } shownHover)
                headerScrolled = LaidOver(headerScrolled, shownHover);
            if (!_inDisabledControl && simulated.HasFlag(SimulatedState.Focused) && box.Style.Focus is { IsEmpty: false } shownFocus)
                headerScrolled = LaidOver(headerScrolled, shownFocus);
            if (!_inDisabledControl && simulated.HasFlag(SimulatedState.Pressed) && box.Style.Pressed is { IsEmpty: false } shownPress)
                headerScrolled = LaidOver(headerScrolled, shownPress);
            AppendDiff(element, StyleSink.HeaderScrolled, headerScrolled, box.Style);
        }
        // The HEADER's collapse (#1558), over its scroll and under the states above: ordinary rules that blend the
        // box into its collapsed look as the header the box is in publishes how far it has collapsed.
        if (collapsed is not null)
            foreach (var (property, value) in collapsed.Declarations())
                element.PseudoDeclarations.Add((StyleSink.HeaderCollapsed, property, value));
        // A foreground only a state says reaches a section below through the cascade (InkVariable).
        var says = element.Style!.Color is not null;
        if (!says)
            element.PseudoDeclarations.AddRange([.. element.PseudoDeclarations.Where(state => state.Prop == "color")
                .Select(state => (state.Pseudo, InkVariable, InheritedInk))]);

        var around = _cutout;
        var claim = cut is null ? null : new CutoutClaim();
        if (claim is not null) _cutout = claim;
        var lowered = box.Child is null ? null : LowerUnderItsLook(box, says);
        _cutout = around;
        if (lowered is { } child)
        {
            if (BoundsItsHeight(style) && AnArmFillsTheHeight(child))
                LayOutAFillingChild(element.Style, child, CapsItsChild(box) ? RoomUnderItsCap(style) : null);
            // A box with a DECIDED height hands that height to an auto-sized container child — the
            // native twin of this is the block stretch the layout engine applies on both axes. CSS
            // gives it for free on the width (a div's child div is full-width) and nothing on the
            // height, so the height is said out loud.
            //
            // `100%` rather than a number because CSS then answers the indeterminate case the same
            // way the layout does: inside a parent whose own height is auto, a percentage height
            // computes to auto, and the child hugs exactly as it did before.
            if (StretchesChildHeight(style, box.Child!))
            {
                child.Style ??= new HtmlStyle();
                child.Style.Height ??= "100%";
            }
            element.Children.Add(child);
        }
        if (claim is not null) MakeWay(element, claim, CssCutout.HoldsALineUnder(style));
        return sized ? Slot(element, style, glides) : element;
    }

    /// <summary>The class of the room a box a state resizes stands in (<see cref="Slot"/>). Its rules, and the control's
    /// rules that reach the box through it, are the theme stylesheet's. The TypeScript twin is <c>STATE_SLOT</c>.</summary>
    internal const string StateSlot = "eq-slot";

    /// <summary>
    /// The room a box a state resizes takes in its parent (#2569): a slot of the box's resting size, which takes its place in
    /// layout and whatever a parent sets on its child, holding the box centred on it, so a state's size moves nothing around
    /// it. The box keeps its classes, its states and its children. The TypeScript twin is <c>sizedSlot</c>.
    /// </summary>
    private RealizedElement Slot(RealizedElement box, BoxStyle style, GlideTimings glides)
    {
        var slot = new RealizedElement("div")
        {
            ClassName = StateSlot,
            Style = new HtmlStyle
            {
                Width = Size(style.Width),
                Height = Size(style.Height, vertical: true),
                FlexShrink = Rigid(style.Width, style.Height),
                MinWidth = style.MinWidth > 0 ? TokenCss.Px(style.MinWidth) : null,
                MinHeight = style.MinHeight > 0 ? TokenCss.Px(style.MinHeight) : null,
                MaxWidth = Size(style.MaxWidth),
                MaxHeight = Size(style.MaxHeight, vertical: true),
                // A resting size that changes glides here, where it is: the box fills the slot and follows.
                Transition = TokenCss.SizeTransition(glides),
            },
        };
        // The slot reads the size's motion as the box does, and takes it from the same states' rules (#3012).
        var size = GlideTimings.Channels.Single(entry => entry.Channel == StyleChannels.Size).Variable;
        foreach (var (property, value) in glides.Declarations())
            if (property == size) Declare(slot.Style!, property, value);
        foreach (var declaration in box.PseudoDeclarations)
            if (declaration.Prop == size) slot.PseudoDeclarations.Add(declaration);
        slot.Children.Add(box);
        return slot;
    }

    /// <summary>The box's child, lowered with the box's look laid over the look around it (#1577) and under its
    /// foreground when it says one at rest (<paramref name="saysForeground"/>), and what was around the box back after,
    /// whatever the child's lowering did.</summary>
    private HtmlElement? LowerUnderItsLook(Box box, bool saysForeground)
    {
        var around = _content;
        var inherited = _typeInherited;
        var underForeground = _underForeground;
        _content = ContentStyle.Merge(around, box.Style.Content);
        if (StyleDiff.ChangesType(box.Style)) _typeInherited = true;
        else if (box.Style.Content is { Role: not null } or { Type: not null }) _typeInherited = false;
        _underForeground |= saysForeground;
        try
        {
            return Lower(box.Child!, horizontalAxis: null, LoweringPath.Child);
        }
        finally
        {
            _content = around;
            _typeInherited = inherited;
            _underForeground = underForeground;
        }
    }

    /// <summary>Whether a box bounds its height without stating it: a least or a greatest height, on a box that hugs or
    /// that fills what may state none (TS twin: <c>boundsItsHeight</c>).</summary>
    private static bool BoundsItsHeight(in BoxStyle style) =>
        style.Height.Kind is SizeKind.Hug or SizeKind.Fill
        && (style.MinHeight > 0 || style.MaxHeight.Kind != SizeKind.Hug);

    /// <summary>
    /// Whether a box's child fills its height, or an arm of the adaptive node it is does. A page is sent with every arm and
    /// shows one, which the box cannot know, so one that fills is enough for the box to share its height, and each of the
    /// others keeps its own (<see cref="KeepItsOwnSize"/>). Where every arm had to fill, the one shown stood at the top until
    /// the browser held it alone. TS twin: <c>anArmFillsTheHeight</c>.
    /// </summary>
    private static bool AnArmFillsTheHeight(HtmlElement element) =>
        DrawsNoBox(element)
            ? element.Children.OfType<HtmlElement>().Any(AnArmFillsTheHeight)
            : element.Style?.Height == "100%";

    /// <summary>
    /// Lays out the child that fills a box whose height is only bounded (<see cref="BoundsItsHeight"/>), as the layout
    /// engine does: the child is as tall as the box, its least height included, and never taller than its greatest. CSS
    /// reads neither as a height, so the child's <c>height: 100%</c> was of none and it stood at the top, as tall as what
    /// it held (#3108). One row that shares the box's height is one, and it is a height to everything further down that
    /// fills too, where a flex item's is not: a scroller in a box that fills a capped box grew with its content, was cut,
    /// and scrolled nothing. The column is the box's width, as a block's is. TS twin: <c>CELL</c>.
    /// </summary>
    private static void LayOutAFillingChild(HtmlStyle style, HtmlElement child, string? room)
    {
        MakeCell(style);
        style.FlexDirection = null;
        KeepItsOwnSize(child, room);
    }

    /// <summary>
    /// Gives an item of the grid the size the box gives it when it holds it alone, as the browser does once the page has
    /// hydrated. What fills is laid out by this grid then too, and it stretches over the column, where a block leaves a
    /// button as wide as what it holds, and a link, which is a block, as wide as the box. What does not fill is laid out by
    /// a block, or by the column a capped box is (<paramref name="room"/> says the height that box leaves it, and is null
    /// for any other): it is as tall as what it holds, and a column stretches it over its width and shrinks what states a
    /// height or cuts what it holds. A layer is held to the window, so none of this is said to it. Said by each element that
    /// draws a box, so each arm of an adaptive node answers for its own size. TS twin: <c>keepItsOwnSize</c>.
    /// </summary>
    private static void KeepItsOwnSize(HtmlElement element, string? room)
    {
        if (DrawsNoBox(element))
        {
            foreach (var inner in element.Children.OfType<HtmlElement>()) KeepItsOwnSize(inner, room);
            return;
        }
        if (StandsOutOfTheFlow(element)) return;
        var style = element.Style ??= new HtmlStyle();
        var inAColumn = room is not null && style.Height != "100%";
        if (!inAColumn && style.Width is null && !TakesTheWidthItIsGiven(element) && element is not RealizedElement { Tag: "a" })
            style.JustifySelf = "start";
        if (style.Height is null) style.AlignSelf = "start";
        if (inAColumn && style.FlexShrink is null && (style.Height ?? style.Overflow) is not null)
            style.MaxHeight = style.MaxHeight is { } own ? $"min({own}, {room})" : "100%";
    }

    /// <summary>Whether an element is held to the window or to a corner instead of taking a place among its siblings: an
    /// overlay's layer, whose class says so, or what states its position. TS twin: <c>standsOutOfTheFlow</c>.</summary>
    private static bool StandsOutOfTheFlow(HtmlElement element) =>
        element.Style?.Position is Position.Fixed or Position.Absolute
        || (element.ClassName ?? "").Split(' ').Contains("eq-overlay");

    /// <summary>The height a capped box leaves what it holds, as a term of a CSS sum: its cap, less the padding and the room
    /// its border keeps. A share of the box around it is the row's own height. TS twin: <c>roomUnderItsCap</c>.</summary>
    private string RoomUnderItsCap(BoxStyle style)
    {
        var kept = style.Border.Room;
        var edges = style.Padding.Top + style.Padding.Bottom + kept.Top + kept.Bottom;
        var cap = Size(style.MaxHeight, vertical: true)!;
        return edges > 0 && style.MaxHeight.Kind != SizeKind.Fill ? $"{cap} - {TokenCss.Px(edges)}" : cap;
    }

    /// <summary>Whether this box bounds its child by a cap alone: a height cap, no decided height,
    /// and a child to bound (see <see cref="LowerBox"/>; the TypeScript twin is
    /// <c>capsItsChild</c>).</summary>
    private static bool CapsItsChild(Box box) =>
        box.Child is not null
        && box.Style.Height.Kind == SizeKind.Hug
        && box.Style.MaxHeight.Kind != SizeKind.Hug;

    /// <summary>
    /// Whether this box hands its height down: the box decided one, and the child is an auto-sized
    /// CONTAINER. Text, images and icons size themselves; a button, a link or an input hugs, which
    /// is the inline-block fence the width stretch has always respected.
    /// </summary>
    private bool StretchesChildHeight(BoxStyle style, VisualNode child)
    {
        if (style.Height.Kind == SizeKind.Hug) return false;
        return child switch
        {
            Box inner => inner.Style.Height.Kind == SizeKind.Hug,
            FlexNode flex => flex.Height.Kind == SizeKind.Hug,
            _ => false,
        };
    }

    /// <summary>
    /// What each channel of a box glides on: its own transition, and the channels of the states it lowers a rule or a
    /// declaration for that state a motion (#3012). A disabled control's boxes show no hover, focus or press, and outside
    /// every control nothing is populated.
    /// </summary>
    private GlideTimings GlidesOf(in BoxStyle style) => new(style.Transition, GlideTimings.NamedBy(
        _inDisabledControl ? null : style.Hover,
        _inDisabledControl ? null : style.Focus,
        _inDisabledControl ? null : style.Pressed,
        _controlDepth > 0 ? style.Populated : null,
        style.Scrolled));

    /// <summary>Declares the slot a state's inset border is drawn in, blank at rest so that a box around this one does not
    /// hand it down (#712), and answers whether the style's states draw in one. The list that reads it is
    /// <see cref="ShadowList"/>'s.</summary>
    private static bool DeclareBorderSlot(HtmlStyle target, in BoxStyle style)
    {
        if (!StateBorders.StatesABorder(style) || new StateBorders(style) is not { SlotLayers: > 0 } states) return false;
        Declare(target, TokenCss.BorderInsetVariable, states.SlotValue(null));
        return true;
    }

    /// <summary>
    /// The ONE box-shadow list of a box (#2482): the focus ring's slot, then the outer layers and the inner ones, each the
    /// box's own before its elevation's (null when it has none). A shadow with nothing to draw is left out. The TypeScript
    /// twin is <c>shadowList</c>, and the two must write the same string, because the class a declaration hashes to is how
    /// hydration recognises the server's markup.
    /// </summary>
    private string? ShadowList(in BoxStyle style)
    {
        // Most boxes have no shadow and no state that draws one, and every box asks.
        if (style.Elevation <= 0 && style.Shadows is not { Count: > 0 } && !StateBorders.StatesABorder(style)) return null;
        var layers = ShadowLayer.Of(_context.Theme, style.Elevation, style.Shadows);
        // The focus ring's slot leads the list, so a focused control draws the ring beside its own
        // shadows rather than instead of them (#508).
        var slots = ShadowSlots.Of(_context.Theme, style);
        return layers.Count == 0 && !slots.BorderSlot ? null : slots.Css(layers);
    }

    /// <summary>
    /// The box's shadow list while a state is active, or null when the state changes no shadow and the
    /// base's list stands (#504). CSS replaces <c>box-shadow</c> whole, so a state that changes one
    /// part writes every part again: a hover that only raised the elevation used to write the
    /// elevation's shadow alone and took the glow away under the pointer. The state's own shadows
    /// replace the base's. When the state leaves nothing to draw it writes the focus ring's slot alone,
    /// which is how a hover drops a shadow and keeps the ring (#508). What a state's border draws with a
    /// shadow is not here: it is the border's slot, a custom property the list reads (#712).
    /// </summary>
    private string? StateShadowList(in BoxStyle style, StyleDiff diff)
    {
        if (diff.Elevation is null && diff.Shadows is null) return null;
        var layers = ShadowLayer.Of(_context.Theme, diff.Elevation ?? style.Elevation, diff.Shadows ?? style.Shadows);
        return ShadowSlots.Of(_context.Theme, style).Css(layers);
    }

    /// <summary>Whether the box draws a CSS border, under which CSS starts a gradient laid in the padding box again. An
    /// outline is no border of CSS's, so the padding box is the box itself under one.</summary>
    private static bool DrawsBorder(in BoxStyle style) => new CssBorder(style.Border).Widths != EdgeInsets.Zero;

    /// <summary>
    /// The declarations a state's diff carries, over the base it changes — ONE builder for the
    /// pseudo-class path and the simulated one, so a preview shows exactly what a real hover writes.
    /// A list the base composes (the shadows, the background layers) is composed again from the
    /// state's members and the base's, since CSS replaces the property whole (#504).
    /// </summary>
    private List<(string Property, string Value)> DiffDeclarations(StyleDiff diff, in BoxStyle style, string variants = "s")
    {
        var declarations = new List<(string, string)>();
        if (diff.Foreground is { } fg) declarations.Add(("color", TokenCss.Value(fg)));
        // The type the box hands down while the state is active (#3010): the texts under it inherit it.
        if (diff.Type is { } type) declarations.AddRange(TypeDeclarations(type));
        // The state's border in place of the box's, in the room the resting one keeps (#712, StateBorders).
        var borders = new StateBorders(style);
        var cut = style.StatesCutout;
        var stateWidths = !cut && diff.Border is { } stated ? borders.WidthsUnder(stated) : (EdgeInsets?)null;
        // A cut-out box's border is its custom properties, at rest and in every state that states one (#3011).
        if (diff.Border is { } border)
            declarations.AddRange(cut ? new CssCutout(border).Declarations() : borders.Declarations(border));
        // A box whose states draw inset sides: every state that states a border writes the slot, blank where it needs
        // none, so that the later of two states holds it, and a state of shadows alone leaves it as it is.
        if (!cut && diff.Border is { } drawn && borders.SlotLayers > 0)
            declarations.Add((TokenCss.BorderInsetVariable, borders.SlotValue(drawn)));
        if (StateShadowList(style, diff) is { } shadows) declarations.Add(("box-shadow", shadows));
        if (diff.Opacity is { } alpha) declarations.Add(("opacity", TokenCss.Number(alpha)));
        // A state's fill replaces the base's whole: CSS replaces each background property on its own, so every
        // list it writes, the base's included, is written again for the state's layers (#2528).
        if (diff.Background is { } fill)
        {
            var bordered = DrawsBorder(style) || (stateWidths is { } widths && widths != EdgeInsets.Zero);
            Brush?[] fills = [style.Background, .. StateFills(style)];
            var others = fills.Select(other => new BackgroundLayers(other, _section, bordered)).ToList();
            declarations.AddRange(new BackgroundLayers(fill, _section, bordered, variants).Replacing(others));
        }
        // A border only the state draws: the resting gradient runs under it, as under one the box always has. CSS starts
        // it again inside a border unless its origin says otherwise, which a box with no border at rest does not say.
        else if (stateWidths is { } only && only != EdgeInsets.Zero && !DrawsBorder(style)
            && new BackgroundLayers(style.Background, _section, bordered: true).Origins is { } origins)
            declarations.Add(("background-origin", origins));
        if (diff.BackdropBlur is { } blur)
        {
            var filter = blur > 0 ? $"blur({TokenCss.Px(blur)})" : "none";
            declarations.Add(("backdrop-filter", filter));
            declarations.Add(("-webkit-backdrop-filter", filter));
        }
        // An identity transform is "none": it is how a state undoes the base's transform.
        if (diff.Transform is { } transform) declarations.Add(("transform", TokenCss.Transform(transform) ?? "none"));
        if (new StateCorners(style).Of(diff) is { } corners)
        {
            declarations.Add(("border-radius", TokenCss.Radius(corners)));
            // A cut-out box's line has the box's corners, which a state changes with no word of the line (#3011).
            if (cut) declarations.AddRange(CssCutout.Corners(corners));
        }
        // The box's own rectangle, centred in its slot (#2569).
        // The motion into the state, and while it holds (#3012).
        if (diff.Transition is { } motion) declarations.AddRange(GlideTimings.Declarations(motion));
        if (diff.Width is { } width) declarations.Add(("width", OverItsSlot(width, style.Width.Value)));
        if (diff.Height is { } height) declarations.Add(("height", OverItsSlot(height, style.Height.Value)));
        return declarations;
    }

    /// <summary>The declarations a type is, on a box whose states change the one it hands down (#3010): its size, line box,
    /// weight and tracking, and a face or a slant where it names one, else the box's stand. The TypeScript twin is
    /// <c>typeEntries</c>.</summary>
    private static IEnumerable<(string Property, string Value)> TypeDeclarations(TypeStyle type)
    {
        yield return ("font-size", TokenCss.FontSize(type));
        yield return ("line-height", TokenCss.LineHeight(type));
        yield return ("font-weight", ((int)type.Weight).ToString(System.Globalization.CultureInfo.InvariantCulture));
        yield return ("letter-spacing", TokenCss.LetterSpacing(type));
        if (FaceName.Usable(type.Family?.Name) is { } face) yield return ("font-family", TokenCss.Face(face, type.Mono));
        else if (type.Mono) yield return ("font-family", TokenCss.MonoStack);
        if (type.Italic) yield return ("font-style", "italic");
    }

    /// <summary>
    /// What a box whose states change the type it hands down says it hands down at rest (#3010): the type of its look, as
    /// declarations, else the class of its role, which carries the face, so the texts under it inherit one and a state's
    /// rule reaches them. A box inside another such box that states no type of its own inherits it, and says nothing. The
    /// TypeScript twin is <c>stateRestingType</c>.
    /// </summary>
    private void StateRestingType(RealizedElement element, in BoxStyle style)
    {
        if (_typeInherited && style.Content is not ({ Role: not null } or { Type: not null })) return;
        var handed = ContentStyle.Merge(_content, style.Content);
        if (handed?.Type is { } type)
        {
            foreach (var (property, value) in TypeDeclarations(type)) Declare(element.Style!, property, value);
            return;
        }
        element.ClassName += $" eq-type-{(handed?.Role ?? TypeRole.BodyL).ToString().ToLowerInvariant()}";
    }

    /// <summary>
    /// A state's side, written as what it adds to the resting one over the slot the box fills (#2569). The resting size
    /// glides on the slot and the state's on the box, so the two add up, as Photon's two tracks do; a length here glided
    /// toward a 100% that was gliding too, and fell under both ends on the way. The twin is <c>overItsSlot</c>.
    /// </summary>
    private static string OverItsSlot(float side, float resting) =>
        side == resting ? "100%"
        : side > resting ? $"calc(100% + {TokenCss.Px(side - resting)})"
        : $"calc(100% - {TokenCss.Px(resting - side)})";

    /// <summary>
    /// The same members, written over the BASE style — what a simulated state does. They are
    /// <see cref="DiffDeclarations"/>'s, the ones a real hover writes as a pseudo-class, so a
    /// preview shows the declarations a real hover would produce rather than an approximation.
    /// </summary>
    private void ApplyDiff(HtmlStyle? style, StyleDiff diff, in BoxStyle boxStyle)
    {
        if (style is null) return;
        foreach (var (property, value) in DiffDeclarations(diff, boxStyle))
            Declare(style, property, value);
    }

    /// <summary>One declaration written into the element's own style, by its CSS name.</summary>
    private static void Declare(HtmlStyle style, string property, string value)
    {
        switch (property)
        {
            case "background-color": style.BackgroundColor = value; break;
            case "color": style.Color = value; break;
            case "font-size": style.FontSize = value; break;
            case "line-height": style.LineHeight = value; break;
            case "font-weight": style.FontWeight = value; break;
            case "letter-spacing": style.LetterSpacing = value; break;
            case "font-family": style.FontFamily = value; break;
            case "font-style": style.FontStyle = value; break;
            case "border": style.Border = value; break;
            case "border-block-style": style.BorderBlockStyle = value; break;
            case "border-inline-style": style.BorderInlineStyle = value; break;
            case "border-block-color": style.BorderBlockColor = value; break;
            case "border-inline-color": style.BorderInlineColor = value; break;
            case "outline": style.Outline = value; break;
            case "outline-offset": style.OutlineOffset = value; break;
            case "padding": style.Padding = value; break;
            case "padding-block": style.PaddingBlock = value; break;
            case "padding-inline": style.PaddingInline = value; break;
            case "border-width": style.BorderWidth = value; break;
            case "border-block-width": style.BorderBlockWidth = value; break;
            case "border-inline-width": style.BorderInlineWidth = value; break;
            case "border-style": style.BorderStyle = value; break;
            case "border-color": style.BorderColor = value; break;
            case "box-shadow": style.BoxShadow = value; break;
            case "opacity": style.Opacity = value; break;
            case "background-image": style.BackgroundImage = value; break;
            case "background-size": style.BackgroundSize = value; break;
            case "background-repeat": style.BackgroundRepeat = value; break;
            case "background-position": style.BackgroundPosition = value; break;
            case "background-origin": style.BackgroundOrigin = value; break;
            // HtmlStyle writes both spellings from the one property.
            case "background-clip": style.BackgroundClip = value; break;
            case "-webkit-background-clip": break;
            case "background-attachment": style.BackgroundAttachment = value; break;
            // A varying image's custom property, which the state's image reads.
            case var custom when custom.StartsWith("--", StringComparison.Ordinal):
                style.CustomProperties ??= new Dictionary<string, string>(StringComparer.Ordinal);
                style.CustomProperties[custom] = value;
                break;
            // HtmlStyle writes both spellings from the one property.
            case "backdrop-filter": style.BackdropFilter = value; break;
            case "-webkit-backdrop-filter": break;
            case "transform": style.Transform = value; break;
            case "border-radius": style.BorderRadius = value; break;
            case "width": style.Width = value; break;
            case "height": style.Height = value; break;
            default: throw new InvalidOperationException($"A state declaration with no HtmlStyle property: {property}.");
        }
    }

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s, each one it sets replacing
    /// the other's: what a box shows with both states active, the later one winning (#1769). Photon's
    /// twin is its effective style, which lays one diff after the other over the base.
    /// </summary>
    private static StyleDiff LaidOver(StyleDiff under, StyleDiff over) => under with
    {
        Background = over.Background ?? under.Background,
        Foreground = over.Foreground ?? under.Foreground,
        Border = over.Border ?? under.Border,
        Elevation = over.Elevation ?? under.Elevation,
        Opacity = over.Opacity ?? under.Opacity,
        BackdropBlur = over.BackdropBlur ?? under.BackdropBlur,
        Transform = over.Transform ?? under.Transform,
        Shadows = over.Shadows ?? under.Shadows,
        CornerRadius = over.CornerRadius ?? under.CornerRadius,
        Width = over.Width ?? under.Width,
        Height = over.Height ?? under.Height,
        Type = over.Type ?? under.Type,
        Transition = TransitionSpec.Merge(under.Transition, over.Transition),
    };

    /// <summary>Spec S5: a StyleDiff's set members as pseudo-state declarations (base values keep).</summary>
    private void AppendDiff(RealizedElement element, string pseudo, StyleDiff diff, in BoxStyle style)
    {
        foreach (var (property, value) in DiffDeclarations(diff, style, VariantsOf(pseudo)))
            element.PseudoDeclarations.Add((pseudo, property, value));
    }

    /// <summary>
    /// The letter of the custom properties a state's varying image reads: one per state, since two states can
    /// apply at once, and a shared name would let one state's image read the other's artwork.
    /// </summary>
    private static string VariantsOf(string pseudo) => pseudo switch
    {
        StyleSink.ControlFocus => "f",
        StyleSink.ControlPressed => "a",
        StyleSink.HeaderScrolled => "c",
        _ when pseudo.StartsWith(StyleSink.NodePopulated, StringComparison.Ordinal) => "p",
        _ => "h",
    };
    private HtmlElement LowerFlex(FlexNode flex)
    {
        var horizontal = flex is Row;
        // A gap below zero overlaps the children (#814), and CSS takes no negative gap: each child starts that much
        // early by a margin, and the container's start padding gives back the one before the first child of each line.
        var overlap = MathF.Min(flex.Gap, 0);
        var lineOverlap = flex.Wrap ? MathF.Min(flex.RunGap ?? flex.Gap, 0) : 0;
        var padding = flex.Padding with
        {
            Start = flex.Padding.Start - (horizontal ? overlap : lineOverlap),
            Top = flex.Padding.Top - (horizontal ? lineOverlap : overlap),
        };
        var element = new RealizedElement("div")
        {
            // border-box, and a target when it paints, by the layout box's class (#2283), as a Box.
            ClassName = LayoutBox,
            Style = new HtmlStyle
            {
                Display = Display.Flex,
                FlexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column,
                // Spec S3 wrap: CSS gap is "row-gap column-gap" — the RUN gap rides the axis the
                // lines stack on (rows stack vertically for a Row, horizontally for a Column).
                FlexWrap = flex.Wrap ? FlexWrap.Wrap : null,
                Gap = GapValue(flex, horizontal),
                // Safe, because CSS's own center and flex-end push the start of what overflows out of any scroller's
                // reach (#2596), where Photon starts it at the line's start.
                JustifyContent = flex.Main switch
                {
                    MainAlign.Center => JustifyContent.SafeCenter,
                    MainAlign.End => JustifyContent.SafeFlexEnd,
                    MainAlign.SpaceBetween => JustifyContent.SpaceBetween,
                    _ => JustifyContent.FlexStart,
                },
                AlignItems = flex.Cross switch
                {
                    CrossAlign.Start => AlignItem.FlexStart,
                    CrossAlign.Center => AlignItem.Center,
                    CrossAlign.End => AlignItem.FlexEnd,
                    _ => AlignItem.Stretch,
                },
                Width = Size(flex.Width),
                Height = Size(flex.Height, vertical: true),
                FlexShrink = Rigid(flex.Width, flex.Height),
                // FILL means "the parent's extent, never more" — and a flex ITEM's automatic
                // minimum size OVERRIDES width, so one long line of content grew a Fill row past
                // its parent (the playground's panes laid out at 3134px inside a 1440px page).
                // min-width/min-height 0 is what makes Fill mean what it says on the axis it fills.
                MinWidth = flex.Width.Kind == SizeKind.Fill ? "0" : null,
                MinHeight = flex.Height.Kind == SizeKind.Fill ? "0" : null,
                // Physical when the start and the end are equal, logical when they differ, so it mirrors (#1568).
                Padding = TokenCss.Padding(padding),
                PaddingBlock = TokenCss.PaddingBlock(padding),
                PaddingInline = TokenCss.PaddingInline(padding),
                // A layout node that PAINTS NOTHING is not a hit target — the framework's
                // inspiration decides it this way, and the two runtimes disagree by default:
                // Flutter's RenderBox.hitTestSelf answers false, so a Row is invisible to a tap
                // and only its children register, while every DOM element is a target whether it
                // draws or not. Following the DOM here made a full-width transparent band swallow
                // clicks meant for what is behind it — the reason a page had to reach for
                // `pointer-events` by hand and could not, because the vocabulary has no such word
                // and must not: it has to mean the same on a target with no CSS at all.
                PointerEvents = flex.Background is null ? "none" : null,
                BorderRadius = flex.CornerRadius.IsZero ? null : TokenCss.Radius(flex.CornerRadius),
            },
        };
        new BackgroundLayers(flex.Background, _section, bordered: false).WriteInto(element.Style!);

        Func<VisualNode, HtmlElement?> item = child => LowerFlexItem(child, horizontal, overlap, lineOverlap);
        for (var index = 0; index < flex.Children.Count; index++)
        {
            var child = flex.Children[index];
            if (At(LoweringPath.Item(index), () => Place(child, item)) is { } lowered) element.Children.Add(lowered);
        }
        return element;
    }

    /// <summary>One item of a flex line: lowered on the line's axis, aligned on its own when it
    /// says so (spec S1 align-self — the child overrides the container's Cross for itself), and started early by the
    /// overlap of a gap below zero.</summary>
    private HtmlElement? LowerFlexItem(VisualNode child, bool horizontal, float overlap, float lineOverlap)
    {
        if (Lower(child, horizontal) is not { } lowered) return null;
        // A floating Pinned is out of the flow (#2161), so it overlaps nothing.
        if ((overlap < 0 || lineOverlap < 0) && child is not Pinned { Float: true })
        {
            var (start, top) = horizontal ? (overlap, lineOverlap) : (lineOverlap, overlap);
            lowered.Style ??= new HtmlStyle();
            if (start < 0) lowered.Style.MarginInlineStart = TokenCss.Px(start);
            if (top < 0) lowered.Style.MarginTop = TokenCss.Px(top);
        }
        if (child.AlignSelf is { } self)
        {
            lowered.Style ??= new HtmlStyle();
            lowered.Style.AlignSelf = self switch
            {
                CrossAlign.Start => "flex-start",
                CrossAlign.Center => "center",
                CrossAlign.End => "flex-end",
                _ => "stretch",
            };
        }
        return lowered;
    }

    /// <summary>
    /// A container's DIRECT child, placed by the container's own <paramref name="rule"/> for one —
    /// and the one door that sees through an AdaptiveNode. Its gates are display:contents, so to the
    /// browser every ARM is the container's child, laid out by it, and owed the same rule: a flex's
    /// axis and align-self, a grid's span, a stack's anchor or cell. Lowered as a node of its own
    /// instead, an arm stood nowhere: a Spacer had no axis and vanished (#670), and a Positioned
    /// degraded into the flow (#671). The wrapper is still the node's element, so it carries the
    /// node's own key, bookmark and origin. Photon's twin is the container reading the one arm its
    /// window resolves.
    /// <para>
    /// A component stands where it stands and builds in its own visit, once, so the rule waits for
    /// what it builds (<see cref="_placing"/>): an AdaptiveNode out of a component is placed like one
    /// written there, and anything else ends the wait in <see cref="Lower(VisualNode, bool?)"/> (#738).
    /// </para>
    /// </summary>
    private HtmlElement? Place(VisualNode child, Func<VisualNode, HtmlElement?> rule)
    {
        if (child is AdaptiveNode adaptive) return PlaceArms(adaptive, rule);
        if (child is not UiComponent) return rule(child);

        var outer = _placing;
        _placing = rule;
        try
        {
            return rule(child);
        }
        finally
        {
            _placing = outer;
        }
    }

    private HtmlElement? PlaceArms(AdaptiveNode adaptive, Func<VisualNode, HtmlElement?> rule) =>
        Decorate(adaptive, LowerAdaptive(adaptive, arm => Place(arm, rule)));

    /// <summary>Spec S6: every DECLARED variant renders, each inside a gate whose fixed media rules
    /// show it only in its size-class range (display:contents keeps gates transparent to flex/grid).
    /// The ranges encode the same fallback chain the native Resolve uses — zero JS, zero listeners.
    /// Each arm is lowered by <paramref name="place"/>, the rule of the parent that lays it out.</summary>
    private HtmlElement LowerAdaptive(AdaptiveNode adaptive, Func<VisualNode, HtmlElement?> place)
    {
        var wrapper = new RealizedElement("div") { Style = new HtmlStyle { Display = Display.Contents } };

        void AddVariant(VisualNode variant, string gate, int index)
        {
            if (Arm(variant, place, index) is not { } lowered) return;
            // Keyed by the arm's index, as the browser keys it: once a page has hydrated the browser holds
            // the one arm its window resolves (#1783), and the key is how its render keeps that arm's box.
            var gated = new RealizedElement("div") { AdaptiveGate = gate, Key = $"arm{index}" };
            gated.Children.Add(lowered);
            wrapper.Children.Add(gated);
        }

        // A lone Compact needs no gating — it IS the tree at every size.
        if (adaptive.Medium is null && adaptive.Expanded is null)
            return Arm(adaptive.Compact, place, 0) ?? wrapper;

        // Ranges chain off the DECLARED variants and the node's own thresholds (a design that
        // switches at 1024 gets 1024 gates, not the spec's 600/840).
        AddVariant(adaptive.Compact, AdaptiveGates.CompactUntil(
            adaptive.Medium is not null ? adaptive.MediumFrom : adaptive.ExpandedFrom), 0);
        if (adaptive.Medium is { } medium)
            AddVariant(medium, AdaptiveGates.MediumFrom(
                adaptive.MediumFrom, adaptive.Expanded is not null ? adaptive.ExpandedFrom : 0), 1);
        if (adaptive.Expanded is { } expanded)
            AddVariant(expanded, AdaptiveGates.ExpandedFrom(adaptive.ExpandedFrom), 2);
        return wrapper;
    }

    /// <summary>
    /// One arm of an adaptive node, one step down at its place among the arms (compact, medium,
    /// expanded), as the browser's. Every arm is a position on the web, so each lowers from what its
    /// positions built.
    /// </summary>
    private HtmlElement? Arm(VisualNode arm, Func<VisualNode, HtmlElement?> place, int index) =>
        At(LoweringPath.Item(index), () => LowerArm(() => place(arm)));

    /// <summary>Spec S4: CSS Grid — tracks as "px | minmax(min, Nfr) | auto" or one auto-fill repeat, the gap pair, spans
    /// per child.</summary>
    private HtmlElement LowerGrid(Grid grid)
    {
        var unit = WeightUnit(grid.Columns);
        var tracks = string.Join(" ", grid.Columns.Select(t => t.Kind switch
        {
            // An auto-fill track is the whole list: as many columns as fit the minimum, sharing the rest.
            // `min(…, 100%)`: in a grid narrower than one track the column is the grid's width, as
            // Photon draws it, rather than the minimum overflowing it.
            _ when t.Repeats => $"repeat(auto-fill, minmax(min({TokenCss.Px(t.Min)}, 100%), {TokenCss.Number(t.Value)}fr))",
            SizeKind.Fixed => TokenCss.Px(t.Value),
            // `minmax(0, …)`, or the track's own minimum: a bare `fr` is `minmax(auto, fr)`, and a child wider than its
            // share widened the track and shrank the others, where Photon holds every flexible track to its share (#2554).
            SizeKind.Fill => $"minmax({(t.Min > 0 ? TokenCss.Px(t.Min) : "0")}, {TokenCss.Number(t.Value / unit)}fr)",
            _ => "auto",
        }));
        var rowGap = grid.RowGap ?? grid.Gap;
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                BoxSizing = "border-box",
                Display = Display.Grid,
                GridTemplateColumns = tracks,
                Gap = rowGap != grid.Gap ? $"{TokenCss.Px(rowGap)} {TokenCss.Px(grid.Gap)}"
                    : grid.Gap > 0 ? TokenCss.Px(grid.Gap) : null,
                Width = Size(grid.Width),
                Height = Size(grid.Height, vertical: true),
                FlexShrink = Rigid(grid.Width, grid.Height),
                // Physical when the start and the end are equal, logical when they differ, so it mirrors (#1568).
                Padding = TokenCss.Padding(grid.Padding),
                PaddingBlock = TokenCss.PaddingBlock(grid.Padding),
                PaddingInline = TokenCss.PaddingInline(grid.Padding),
            },
        };
        for (var index = 0; index < grid.Children.Count; index++)
        {
            var child = grid.Children[index];
            if (At(LoweringPath.Item(index), () => Place(child, LowerGridItem)) is { } lowered) element.Children.Add(lowered);
        }
        return element;
    }

    /// <summary>
    /// What a grid's weights are divided by, so that the least of them is written as <c>1fr</c> at least: CSS counts weights
    /// that add up to less than 1 as 1, and once a track is held at its minimum the ones left can, so a part of the width
    /// went to no column, where Photon shares it all (#2722, TS twin: <c>weightUnit</c>).
    /// </summary>
    private static float WeightUnit(IReadOnlyList<GridTrack> tracks)
    {
        var unit = 1f;
        foreach (var track in tracks)
            if (track is { Kind: SizeKind.Fill, Value: > 0 }) unit = MathF.Min(unit, track.Value);
        return unit;
    }

    /// <summary>One cell of a grid: the child, spanning as many columns as it asks for (spec S4).</summary>
    private HtmlElement? LowerGridItem(VisualNode child)
    {
        if (Lower(child, horizontalAxis: null) is not { } lowered) return null;
        if (child.GridSpan > 1)
        {
            lowered.Style ??= new HtmlStyle();
            lowered.Style.GridColumn = $"span {child.GridSpan}";
        }
        return lowered;
    }

    /// <summary>The gap declaration: single value normally; "run main" pair when wrapping with a
    /// distinct RunGap (row-gap column-gap in the stacking order of the container's axis).</summary>
    private string? GapValue(FlexNode flex, bool horizontal)
    {
        // Below zero is written as margins (LowerFlex), and as nothing here.
        var run = MathF.Max(flex.RunGap ?? flex.Gap, 0);
        var gap = MathF.Max(flex.Gap, 0);
        if (flex.Wrap && run != gap)
        {
            return horizontal
                ? $"{TokenCss.Px(run)} {TokenCss.Px(gap)}"
                : $"{TokenCss.Px(gap)} {TokenCss.Px(run)}";
        }
        return flex.Gap > 0 ? TokenCss.Px(flex.Gap) : null;
    }
    private HtmlElement LowerFlexible(Flexible flexible, bool? horizontalAxis)
    {
        // flex: n s basis. A basis of 0 (the default) matches the native engine's leftover-by-weight
        // distribution, and min-size 0 lets text children shrink to ellipsis instead of pushing
        // siblings (the truncation contract).
        //
        // A POSITIVE basis is the size the line breaker measures against, which is the only way a
        // wrapping row can decide to break rather than squeeze — so it has to reach the CSS. Both it
        // and Shrink were hardcoded here (`{Flex} 1 0%`) while the TS twin emitted them, so SSR and
        // hydration disagreed on the class, and on the first paint a wrapping row measured ZERO for
        // a child asking for 220: it never broke the line and shrank the child to nothing instead.
        //
        // A ZERO weight takes no share (#680): it keeps its basis, and without one it starts from
        // its content, `auto`. `0%` would size an item that never grows at nothing, where Photon
        // measures the child, as Flutter lets an inflexible child determine its own size.
        //
        // The item is a grid of ONE cell, the slot (#2590): a child without a size of its own is stretched to the cell on
        // both axes and a fixed one keeps its size, as Photon's slot lays them. A block gave its child the width and left
        // it as tall as its content, and a button or a text hugged on both axes. WebLoweringVisitor.Slot.cs carries the
        // slot through the wrappers around the child.
        var basis = flexible.Basis > 0 ? TokenCss.Px(flexible.Basis)
            : flexible.Flex == 0 ? "auto"
            : "0%";
        var element = new RealizedElement("div")
        {
            Style = new HtmlStyle
            {
                // Spec B14 value transitions: weight changes animate Base/standard; the component
                // omits the flag on a regression so the change SNAPS (forward-only honesty).
                Transition = flexible.AnimateChanges
                    ? "flex-grow var(--eq-motion-base) var(--eq-curve-standard)"
                    : null,
                Flex = $"{flexible.Flex} {flexible.Shrink} {basis}",
                MinWidth = horizontalAxis is not false ? flexible.KeepsContent ? "max-content" : "0" : null,
                MinHeight = horizontalAxis is false ? flexible.KeepsContent ? "max-content" : "0" : null,
            },
        };
        MakeCell(element.Style);
        if (LowerSlotted(flexible.Child, horizontalAxis) is { } child)
            element.Children.Add(child);
        return element;
    }

    private HtmlElement? LowerSpacer(Spacer spacer, bool? horizontalAxis)
    {
        if (horizontalAxis is null) return null; // layout-only outside a flex container

        // Spec B14: a weighted spacer is the ratio's COUNTERWEIGHT (ProgressBar), so its weight changes
        // must animate exactly like the Flexible fill's — otherwise the fill glides while the spacer
        // snaps, and SSR loses class identity against the TS twin (lowerSpacer).
        var style = spacer.Flex > 0
            ? new HtmlStyle
            {
                Transition = spacer.AnimateChanges
                    ? "flex-grow var(--eq-motion-base) var(--eq-curve-standard)"
                    : null,
                Flex = $"{spacer.Flex} 1 0%",
            }
            : horizontalAxis.Value
                ? new HtmlStyle { Width = TokenCss.Px(spacer.FixedLength), FlexShrink = "0" }
                : new HtmlStyle { Height = TokenCss.Px(spacer.FixedLength), FlexShrink = "0" };
        return new RealizedElement("div") { Style = style, AriaHidden = true };
    }

    /// <summary>
    /// A FIXED size does not shrink. CSS disagrees by default — a flex item's `flex-shrink` is 1,
    /// so a box with `width: 68px` next to an overflowing sibling is quietly squeezed, and
    /// everything inside it moves. Photon never does that: fixed is fixed, on both targets.
    /// (The code editor's gutter was the symptom — line numbers slid left on exactly the lines whose
    /// code ran past the viewport, and slid back when a scroll took those lines out of the window.)
    /// </summary>
    private string? Rigid(SizeValue width, SizeValue height) =>
        width.Kind == SizeKind.Fixed || height.Kind == SizeKind.Fixed ? "0" : null;

    /// <summary>The control a pressable around it lent its name and its state to (TS twin: <c>lentControlOf</c>, #2319): the
    /// anchor's own control when the anchor is a pressable that wraps one and took no role, the element the keyboard is in
    /// and a reader hears.</summary>
    private static HtmlElement? LentControlOf(HtmlElement anchor) =>
        anchor is RealizedElement { Tag: "span", Role: null } span && span.Children.Count == 1
        && (span.ClassName ?? "").Split(' ').Contains("eq-pressable")
            ? ControlAtRoot(span.Children[0])
            : null;

    /// <summary>The text control <paramref name="element"/> holds, an <c>input</c> or a <c>textarea</c>, or
    /// null (TS twin: <c>textControlOf</c>).</summary>
    private static HtmlElement? TextControlIn(HtmlElement element)
    {
        if (element is RealizedElement { Tag: "input" or "textarea" }) return element;
        foreach (var child in element.Children)
            if (child is HtmlElement inner && TextControlIn(inner) is { } found) return found;
        return null;
    }

    /// <summary>The element an anchored node's lowering made the combobox, its trigger's (#2061).</summary>
    private static HtmlElement? ComboboxIn(HtmlElement element)
    {
        if (element.Role == "combobox") return element;
        foreach (var child in element.Children)
            if (child is HtmlElement inner && ComboboxIn(inner) is { } found) return found;
        return null;
    }
}
