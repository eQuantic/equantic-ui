using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>The flex algorithm, which is long enough to be its own reading: one pass for a single
/// line and one for a wrapped run of them.</summary>
internal sealed partial class MeasureVisitor
{
    private LayoutNode MeasureFlex(FlexNode flex, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var (stretchW, stretchH) = (constraints.Width.Stretch, constraints.Height.Stretch);
        if (flex.Wrap) return MeasureFlexWrapped(flex, constraints, ctx, at);

        var result = ctx.Node(flex);
        var horizontal = flex is Row;

        var (mainMax, crossMax) = horizontal ? (constraints.MaxWidth, constraints.MaxHeight) : (constraints.MaxHeight, constraints.MaxWidth);
        var mainSize = horizontal ? flex.Width : flex.Height;
        var crossSize = horizontal ? flex.Height : flex.Width;
        var padMain = horizontal ? flex.Padding.Horizontal : flex.Padding.Vertical;
        var padCross = horizontal ? flex.Padding.Vertical : flex.Padding.Horizontal;

        var mainAvail = mainSize.Kind == SizeKind.Fixed ? mainSize.Value - padMain
            : !float.IsPositiveInfinity(mainMax) ? mainMax - padMain
            : float.PositiveInfinity;

        // "Leftover" for Flexible/Spacer children exists when the main extent is pinned (Fixed, or Fill
        // in bounded space) — AND when a Hug container holding flexible children sits in FINITE space:
        // flexibles declare the intent to fill, so the container takes the available extent (CSS parity —
        // a stretched row with a flex-grow child distributes over the stretched width). Flexibles
        // collapse to 0 only in genuinely unbounded space (e.g. inside scroll content), and Spacers
        // additionally "lose to content" when space is tight (leftover floors at 0). A Flexible of
        // weight ZERO declares no such intent: it takes no share, so it is a rigid item (#680).
        // What the line lays out: an AdaptiveNode's place is its arm's (see LaidOutChildren).
        var children = new LaidOutChildren(flex.Children, ctx, at);
        var hasFlexibles = false;
        for (var i = 0; i < children.Count; i++)
            if (children[i] is Flexible { Flex: > 0 } or Spacer { Flex: > 0 }) { hasFlexibles = true; break; }
        // On an INDETERMINATE main axis the available maximum is not a size anyone granted — it is
        // the measuring parent's upper bound. Distributing leftover against it made a Flexible
        // spacer swallow the viewport: an option row's Fill (inherited-indeterminate) inside a
        // hugging Select panel measured its spacer against 1180dp of "available" and dragged every
        // hugging ancestor to the width of the window.
        var mainIndeterminateNow = horizontal ? constraints.Width.Indeterminate : constraints.Height.Indeterminate;
        var mainBounded = mainSize.Kind == SizeKind.Fixed
                          || (!float.IsPositiveInfinity(mainAvail)
                              && !mainIndeterminateNow
                              && (mainSize.Kind == SizeKind.Fill || hasFlexibles));

        var crossAvail = crossSize.Kind == SizeKind.Fixed ? crossSize.Value - padCross
            : !float.IsPositiveInfinity(crossMax) ? crossMax - padCross
            : float.PositiveInfinity;

        // The flags this container hands its CHILDREN — the same restatement MeasureBox makes, on
        // flex axes: Fixed decides the axis, Hug decides nothing (unless the parent stretched this
        // container, which makes the auto size a real one), and Fill passes the question through.
        // Without this a row with a FIXED width told its children nothing (they inherited whatever
        // the context said), and a hugging row told them the viewport was theirs to fill.
        var crossIndeterminateNow = horizontal ? constraints.Height.Indeterminate : constraints.Width.Indeterminate;
        var mainStretchedIn = horizontal ? stretchW : stretchH;
        var crossStretchedIn = horizontal ? stretchH : stretchW;
        var childIndetMain = mainSize.Kind switch
        {
            SizeKind.Fixed => false,
            SizeKind.Hug => !(mainStretchedIn != StretchKind.None && !mainIndeterminateNow && !float.IsPositiveInfinity(mainMax)),
            _ => mainIndeterminateNow,
        };
        var childIndetCross = crossSize.Kind switch
        {
            SizeKind.Fixed => false,
            SizeKind.Hug => !(crossStretchedIn != StretchKind.None && !crossIndeterminateNow && !float.IsPositiveInfinity(crossMax)),
            _ => crossIndeterminateNow,
        };
        var (childIndetW, childIndetH) = horizontal ? (childIndetMain, childIndetCross) : (childIndetCross, childIndetMain);

        // Whether THIS container decides the child's cross size for it. Only when the container's
        // own cross extent is known: a hugging container has nothing to hand out, and CSS agrees —
        // stretch there means "as wide as the widest sibling", which is a second pass, not a size.
        bool StretchesCross(VisualNode child)
        {
            if ((child.AlignSelf ?? flex.Cross) != CrossAlign.Stretch) return false;
            if (float.IsPositiveInfinity(crossAvail)) return false;
            return !childIndetCross;
        }

        // The CROSS stretch this container grants a child, answered rather than written onto a
        // context for `Measure` to pick up on the way past.
        (StretchKind W, StretchKind H) CrossStretch(VisualNode child) =>
            !StretchesCross(child) ? (StretchKind.None, StretchKind.None)
            : horizontal ? (StretchKind.None, StretchKind.Flex)
            : (StretchKind.Flex, StretchKind.None);

        // Every child measures under the flags THIS container restated. A flexible's share is a
        // size the container genuinely granted, so the main axis is determinate inside the slot
        // regardless of how the container itself is sized. A zero weight without a basis is the
        // opposite case: its main size is its content's, so that axis is decided by the content.
        LayoutNode MeasureChild(VisualNode child, float w, float h, Element? childAt,
            bool mainGranted = false, StretchKind stretchW = StretchKind.None,
            StretchKind stretchH = StretchKind.None, bool truncating = false, bool contentMain = false,
            bool ceiling = false)
        {
            var forChild = constraints.ForChild(w, h)
                .DecidedByContent(
                    (childIndetW && !(mainGranted && horizontal)) || (contentMain && horizontal),
                    (childIndetH && !(mainGranted && !horizontal)) || (contentMain && !horizontal))
                .Stretched(stretchW, stretchH) with { WidthIsACeiling = ceiling };
            return Measure(child, truncating ? forChild.Truncated() : forChild, ctx, childAt);
        }

        var laid = new LayoutNode?[children.Count];
        var mains = new float[children.Count];
        var flexWeights = new float[children.Count];
        // A floating Pinned is out of the flow (#2161): measured, so it is laid out against the window, but given no
        // room and no gap, as the web's `position: fixed` is no flex item.
        var inFlow = 0;
        for (var i = 0; i < children.Count; i++)
            if (!children.IsOutOfFlow(i)) inFlow++;
        var gapTotal = flex.Gap * MathF.Max(0, inFlow - 1);

        // The SLOT a Flexible occupies: its child laid out in a main extent this row granted — a
        // weight's share of the leftover, a zero weight's basis, or what an overflowing line left
        // it — and the wrapper pinned to it.
        LayoutNode Slot(Flexible flexible, int i, float main, bool truncating = false)
        {
            // A Flexible is layout-transparent: whatever the container would stretch, it
            // stretches THROUGH it. Without this the wrapper grew to the cell and the content
            // inside it stayed at its own width, which is exactly what the tab labels did.
            var (fsW, fsH) = CrossStretch(flexible);
            var slotAt = children.At(i)?.ChildAt(0);
            // The extent IS the slot's main size (the item is pinned to it below), so the child is
            // stretched on the main axis too, on top of whatever the cross axis granted: an
            // auto-sized cell takes the extent and lays out inside it — a flex item's autos fill
            // the cell, per CSS.
            LayoutNode Laid(bool ceiling) => MeasureChild(flexible.Child, horizontal ? main : crossAvail,
                horizontal ? crossAvail : main, slotAt, mainGranted: true,
                stretchW: horizontal ? StretchKind.Flex : fsW,
                stretchH: horizontal ? fsH : StretchKind.Flex, truncating: truncating, ceiling: ceiling);
            var child = Laid(ceiling: false);
            // A scroller's width is a ceiling in its item (the web's `max-width: 100%`): one that came
            // out wider than the extent is measured again under it, so it draws and scrolls at the
            // capped width. Asked of what was measured, which for an AdaptiveNode is its arm.
            if (MainSizeIsACeiling(SizedBy(child).Source, horizontal)
                && (horizontal ? child.Bounds.Width : child.Bounds.Height) > main + 0.01f)
                child = Laid(ceiling: true);
            return FlexItem(flexible, child, main, horizontal, ctx);
        }

        // An item measured again inside the extent an overflowing line leaves it. A Flexible goes
        // into a slot of that extent, whatever its weight: measured through its wrapper it would hug
        // its content, so a child wider than the extent would hold the item at the child's width,
        // where the web shrinks the item (`min-width: 0`) and lets the child overflow it.
        float ContentMain(Flexible flexible, int i)
        {
            var (w, h) = CrossStretch(flexible);
            var content = MeasureChild(flexible, horizontal ? mainAvail : crossAvail, horizontal ? crossAvail : mainAvail,
                children.At(i), stretchW: w, stretchH: h, contentMain: true);
            return horizontal ? content.Bounds.Width : content.Bounds.Height;
        }

        LayoutNode Remeasure(int i, float main, bool truncating = false)
        {
            if (children[i] is Flexible flexible)
                return Slot(flexible, i, main, truncating);
            var (sW, sH) = CrossStretch(children[i]);
            return MeasureChild(children[i], horizontal ? main : crossAvail,
                horizontal ? crossAvail : main, children.At(i),
                stretchW: sW, stretchH: sH, truncating: truncating);
        }

        // Pass 1 — what each item STARTS from, CSS's flex base size: a rigid child's own size (text
        // measured at full availability first), a zero weight's basis or content, and a weighted
        // item's basis. A weighted item is deferred to pass 2, which adds its share of the leftover
        // to that start; laid out from nothing, `Flexible(a, flex: 1, basis: 540)` beside
        // `Flexible(b, flex: 1)` in 1440 was 720 | 720, where a browser gives 990 | 450 (#693).
        // `rigidSum` is what the line takes before anything is shared: every start, summed. An item
        // is DEFERRED when it declares a weight, asked of the item itself rather than kept beside it,
        // because every line is laid out every frame.
        var rigidSum = 0f;
        bool Deferred(int i) => children[i] is Flexible { Flex: > 0 } or Spacer { Flex: > 0 };
        // What a Flexible that keeps its content is never narrower than (Flexible.KeepsContent): the floor its start and
        // its share are held at, or null where no child keeps one.
        float[]? kept = null;
        for (var i = 0; i < children.Count; i++)
        {
            switch (children[i])
            {
                case Flexible f:
                    // Spec B14: an AnimateChanges weight LAYS OUT at the animator's interpolated
                    // value — forward changes glide over Motion.Base, everything else snaps. The
                    // start follows the DECLARED weight and the share the resolved one, as the web
                    // writes the declared basis at once and transitions only `flex-grow`: a weight
                    // gliding to zero at a basis of 540 lands on 540 continuously, where it used to
                    // glide toward nothing and snap to 540 on its last frame.
                    flexWeights[i] = ctx.Transitions?.Resolve(children.At(i), GlideChannel.Flex,
                        f.Flex, ctx.TimeMs, f.AnimateChanges, ctx.ReducedMotion) ?? f.Flex;
                    if (f.Flex > 0)
                    {
                        // Only where there is leftover to share: on an unbounded or indeterminate
                        // axis pass 2 gives the item its content's size instead.
                        if (mainBounded)
                        {
                            mains[i] = f.Basis;
                            rigidSum += mains[i];
                            if (f.KeepsContent)
                            {
                                (kept ??= new float[children.Count])[i] = ContentMain(f, i);
                                // The line is broken into what is taken and what is shared by the size it is held at.
                                rigidSum += MathF.Max(0, kept[i] - f.Basis);
                            }
                        }
                        continue;
                    }
                    // A ZERO weight takes no share (#680) — Flutter's inflexible child, CSS's
                    // `flex-grow: 0` — so it is a rigid item, laid out here. Deferred with the
                    // weighted ones, it vanished: pass 2 skips a weight of zero, and nothing else
                    // laid it out. With a basis it sits in a slot of exactly that size; without one
                    // it starts from its CONTENT (`flex-basis: auto`), so the main axis is decided
                    // by what goes in it and a Fill inside has nothing to fill — as in a browser,
                    // and as Flutter, which lays an inflexible child out unbounded, refuses it.
                    LayoutNode inflexible;
                    if (f.Basis > 0)
                    {
                        inflexible = Slot(f, i, f.Basis);
                    }
                    else
                    {
                        var (zsW, zsH) = CrossStretch(f);
                        inflexible = MeasureChild(f, horizontal ? mainAvail : crossAvail,
                            horizontal ? crossAvail : mainAvail, children.At(i),
                            stretchW: zsW, stretchH: zsH, contentMain: true);
                    }
                    laid[i] = inflexible;
                    mains[i] = horizontal ? inflexible.Bounds.Width : inflexible.Bounds.Height;
                    rigidSum += mains[i];
                    continue;
                case Spacer { Flex: > 0 } s:
                    flexWeights[i] = ctx.Transitions?.Resolve(children.At(i), GlideChannel.Flex,
                        s.Flex, ctx.TimeMs, s.AnimateChanges, ctx.ReducedMotion) ?? s.Flex;
                    continue;
                case Spacer fixedSpacer:
                    mains[i] = fixedSpacer.FixedLength;
                    rigidSum += mains[i];
                    continue;
            }

            var childMaxW = horizontal ? mainAvail : crossAvail;
            var childMaxH = horizontal ? crossAvail : mainAvail;
            var (csW, csH) = CrossStretch(children[i]);
            // A scroller's declared width is a ceiling on a line too: the web's `max-width: 100%` is
            // of the line, on either axis, wherever the scroller stands in it.
            var child = MeasureChild(children[i], childMaxW, childMaxH, children.At(i),
                stretchW: csW, stretchH: csH, ceiling: true);
            laid[i] = child;
            mains[i] = horizontal ? child.Bounds.Width : child.Bounds.Height;
            rigidSum += mains[i];
        }

        // Truncation contract (spec A2): on overflow, TEXT children shrink to ellipsis before any
        // sibling is pushed out; fixed children never shrink. Applies whenever the available extent is
        // finite — a Hug row inside a bounded parent must not overflow it either. A COLUMN takes its
        // overflow back too (#747), by the flex-shrink pass alone: a zero weight at a basis of 540
        // after a fixed 100, in a column 400 tall, ran 240 past the column's end, where a browser
        // shrinks it to 300 (`min-height: 0`). The text cut stays a row's: a browser does not cut a
        // paragraph in a column.
        if (!float.IsPositiveInfinity(mainAvail) && rigidSum + gapTotal > mainAvail)
        {
            // A TEXT CHILD, seen through layout-transparent wrappers. Asking `is Text` here is what
            // made `Pressable(Text(…))` run past the end of a fixed row: not a text, so not cut, so
            // its floor was its longest word and nothing could shrink it. A Flexible is not cut
            // here, whatever it holds: the web writes it `flex: <weight> <shrink> <basis>;
            // min-width: 0`, an item that gives space back by its shrink TOGETHER with the other
            // items that shrink, so it gives it in the flex-shrink pass below, and never first, as
            // text.
            bool Cuttable(int i) =>
                horizontal && TextWithin(children[i]) is not null && children[i] is not Flexible;

            var deficit = rigidSum + gapTotal - mainAvail;
            var textTotal = 0f;
            for (var i = 0; i < children.Count; i++)
                if (Cuttable(i)) textTotal += mains[i];

            if (textTotal > 0)
            {
                for (var i = 0; i < children.Count; i++)
                {
                    if (!Cuttable(i)) continue;
                    var reduced = MathF.Max(0, mains[i] - deficit * (mains[i] / textTotal));
                    // The cut is a RE-MEASURE of the item, through the same pass everything else
                    // takes, carrying the line cap on the constraints. It used to be built here by
                    // hand from `ctx.Measurer` — which could only ever cut a bare Text, dropped a
                    // rich text's runs on the floor by rebuilding the node from PlainContent, and
                    // had already once measured against a different face than the one drawn.
                    var recut = Remeasure(i, reduced, truncating: true);
                    laid[i] = recut;
                    rigidSum -= mains[i] - (horizontal ? recut.Bounds.Width : recut.Bounds.Height);
                    mains[i] = horizontal ? recut.Bounds.Width : recut.Bounds.Height;
                }
            }

            // FLEX-SHRINK (the CSS twin, and the rest of the same contract): text is asked first
            // because ellipsis is the cheapest loss, but if the line STILL does not fit, every
            // item that is not pinned gives up a proportional share and re-measures inside it.
            // Without this a row of auto-sized cells simply ran off the right edge and the clip
            // ate it — silently, because a clipped press region cannot be pressed either.
            deficit = rigidSum + gapTotal - mainAvail;
            if (deficit > 0.5f)
            {
                // What each item may give, and how hard it is asked. An item that is not a Flexible
                // stops at its min-content floor (`min-width: auto` on the web) and is asked in
                // proportion to the ROOM it has above it: a floor one item refuses to cross is width
                // the others have to give, which is what makes a hugging button keep its word while
                // the stretchy one beside it absorbs the overflow. In a column that floor is the
                // height the item measured, which is its min-content height (`min-height: auto`),
                // so there it gives nothing, unless the web writes its minimum itself (see
                // ColumnFloor). A Flexible is written `flex: <weight> <shrink> <basis>;
                // min-width: 0` (`min-height: 0` in a column), so its floor is zero, a child wider
                // than the item no longer holds it up (the web lets the child overflow it), and it
                // is asked by its shrink times its start, as CSS scales a shrink factor: `shrink: 3`
                // gives three times what `shrink: 1` of the same size gives, and a weighted item
                // with no basis starts from nothing, so it has nothing to give.
                var floors = new float[children.Count];
                var weights = new float[children.Count];
                var yielding = 0f;
                for (var i = 0; i < children.Count; i++)
                {
                    if (!Shrinkable(children[i], horizontal)) continue;
                    if (children[i] is Flexible flexible)
                    {
                        weights[i] = flexible.Shrink * mains[i];
                        if (kept is not null && flexible.KeepsContent) floors[i] = MathF.Min(mains[i], kept[i]);
                    }
                    else if (horizontal)
                    {
                        floors[i] = MathF.Min(mains[i], MinContentWidth(children[i], children.At(i), ctx));
                        weights[i] = mains[i] - floors[i];
                    }
                    else if (ColumnFloor(laid[i]!) is { } column)
                    {
                        // Asked by its inner size, as CSS scales it, and stopped at its floor by the
                        // loop below: 400 at a floor of 300 gives 100 beside a 540 that gives the rest.
                        floors[i] = MathF.Min(mains[i], column.Floor);
                        weights[i] = MathF.Max(0, mains[i] - column.Insets);
                    }
                    else
                    {
                        continue;
                    }
                    yielding += mains[i] - floors[i];
                }

                var taking = MathF.Min(deficit, yielding);
                if (taking > 0)
                {
                    // CSS's loop (Flexbox §9.7): what is taken is shared by weight; an item whose
                    // share would carry it past its floor stops AT the floor, and what it could not
                    // give is shared again among the rest. A share weighted by room never passes a
                    // floor, so a line without a zero weight settles in the first round, on the
                    // numbers it always had; only a zero weight's share is ever cut short.
                    var given = new float[children.Count];
                    var settled = new bool[children.Count];
                    var remaining = taking;
                    while (remaining > 0.01f)
                    {
                        var weightSum = 0f;
                        for (var i = 0; i < children.Count; i++)
                            if (!settled[i] && weights[i] > 0) weightSum += weights[i];
                        if (weightSum <= 0) break;

                        // Counted by the items, not by what they gave: one already at its floor gives
                        // nothing and still leaves the weights, or the rest was shared by a sum that
                        // counted it.
                        var stopped = false;
                        for (var i = 0; i < children.Count; i++)
                        {
                            if (settled[i] || weights[i] <= 0) continue;
                            if (remaining * (weights[i] / weightSum) <= mains[i] - floors[i]) continue;
                            given[i] = mains[i] - floors[i];
                            remaining -= given[i];
                            settled[i] = true;
                            stopped = true;
                        }
                        if (stopped) continue;

                        for (var i = 0; i < children.Count; i++)
                            if (!settled[i] && weights[i] > 0) given[i] = remaining * (weights[i] / weightSum);
                        break;
                    }

                    for (var i = 0; i < children.Count; i++)
                    {
                        if (given[i] <= 0) continue;
                        var bound = MathF.Max(floors[i], mains[i] - given[i]);
                        var reflowed = Remeasure(i, bound);
                        laid[i] = reflowed;
                        var shrunk = horizontal ? reflowed.Bounds.Width : reflowed.Bounds.Height;
                        rigidSum -= mains[i] - shrunk;
                        mains[i] = shrunk;
                    }
                }
            }
        }

        // Pass 2 — distribute leftover to flexible children by weight, each on top of its start.
        var flexTotal = 0f;
        foreach (var w in flexWeights) flexTotal += w;
        var leftover = mainBounded ? MathF.Max(0, mainAvail - rigidSum - gapTotal) : 0f;
        // Weights that sum to less than one share only that fraction of the leftover, and the rest
        // stays free (Flexbox §9.7). A declared weight is a whole number, so only one an animation
        // is gliding gets here, and this is what makes it glide: a lone weight going to zero kept
        // the whole leftover until its last frame, and dropped it there at once.
        var shared = flexTotal is > 0 and < 1 ? leftover * flexTotal : leftover;

        // A line where a Flexible keeps its content shares what is left as the web's `min-width: max-content` does: each
        // weighted item from its start, and one whose share would not hold its content held at it (Flexbox §9.7).
        float[]? keptSizes = null;
        if (kept is not null && mainBounded)
        {
            keptSizes = (float[])mains.Clone();
            var toShare = shared;
            for (var i = 0; i < children.Count; i++)
                if (kept[i] > 0 && flexWeights[i] > 0) toShare += MathF.Max(0, kept[i] - keptSizes[i]);
            GrowKeepingContent(keptSizes, flexWeights, kept, toShare);
        }

        // What the line has left for its flexibles once its rigid items and gaps are laid, on an axis
        // with no leftover to share: the room a max-content probe is offered. Offered the line's whole
        // room, a flexible whose content takes what it is offered (a text entry) took it all and pushed
        // the items beside it out of the line: the Studio's search field, a Flexible entry between an icon
        // and its clear button in a hugging column, ran 88dp into the next grid column, where the web,
        // whose Flexible is `min-width: 0`, shrinks it into the line (#1256).
        var room = float.IsPositiveInfinity(mainAvail) ? float.PositiveInfinity : MathF.Max(0, mainAvail - rigidSum - gapTotal);
        List<int>? probed = null;

        for (var i = 0; i < children.Count; i++)
        {
            if (!Deferred(i) && flexWeights[i] == 0) continue;

            // Max-content sizing (the CSS twin): when there is no leftover to distribute — the
            // main axis is indeterminate or unbounded — a Flexible with CONTENT contributes its
            // own intrinsic size, exactly what a flex-grow item contributes to a max-content
            // container. A share of 0 here erased real content: a drawer's list rows measured
            // 0x0 because their row was hugging. (A flexible SPACER stays 0 — pure space.)
            if (!mainBounded && Deferred(i) && children[i] is Flexible unbounded)
            {
                var (usW, usH) = CrossStretch(unbounded);
                var intrinsic = MeasureChild(unbounded.Child, horizontal ? room : crossAvail,
                    horizontal ? crossAvail : room, children.At(i)?.ChildAt(0),
                    stretchW: usW, stretchH: usH);
                mains[i] = horizontal ? intrinsic.Bounds.Width : intrinsic.Bounds.Height;
                rigidSum += mains[i];
                var grown = ctx.Node(unbounded, intrinsic.Bounds);
                grown.Adopt(intrinsic);
                laid[i] = grown;
                (probed ??= []).Add(i);
                continue;
            }

            var share = keptSizes is not null ? keptSizes[i] - mains[i] : flexTotal > 0 ? shared * flexWeights[i] / flexTotal : 0f;

            if (children[i] is Flexible flexible)
            {
                // An item already laid out, a zero weight at its start or one an overflow shrank, is
                // laid again only while it has a share to add: measured twice for nothing, a nest
                // of overflowing lines would cost twice as much at every level.
                if (laid[i] is not null && share <= 0) continue;
                // The flexible slot IS its start plus its share on the main axis (the child fills it).
                mains[i] += share;
                laid[i] = Slot(flexible, i, mains[i]);
            }
            else
            {
                mains[i] = share;
                laid[i] = ctx.Node(children[i]); // flexible Spacer: pure space
            }
        }

        // Flexibles that overrun the room together give back what they overrun, each by its shrink
        // weight times its size, as a browser shrinks flex items from their content size (Flexbox §9.7).
        // An item gives no more than it has: one that reaches nothing is frozen there and the rest of the overrun is
        // shared again among the others, so a heavier weight never takes an item below nothing (found by the review).
        // One alone gives back too: its content may be wider than the room it was offered, a fixed child or a nested row
        // of rigid items, and a browser shrinks a lone flex item to its line as it shrinks two (found by the review).
        if (probed is { Count: > 0 } && !float.IsPositiveInfinity(room))
        {
            var taken = 0f;
            foreach (var i in probed) taken += mains[i];
            var overrun = taken - room;
            var given = new float[probed.Count];
            while (overrun > 0.01f)
            {
                var weightSum = 0f;
                for (var k = 0; k < probed.Count; k++)
                    if (mains[probed[k]] - given[k] > 0.01f)
                        weightSum += ((Flexible)children[probed[k]]).Shrink * mains[probed[k]];
                if (weightSum <= 0) break;
                var gave = 0f;
                for (var k = 0; k < probed.Count; k++)
                {
                    var i = probed[k];
                    var left = mains[i] - given[k];
                    if (left <= 0.01f) continue;
                    var share = MathF.Min(left, overrun * (((Flexible)children[i]).Shrink * mains[i] / weightSum));
                    given[k] += share;
                    gave += share;
                }
                if (gave <= 0.001f) break;
                overrun -= gave;
            }
            for (var k = 0; k < probed.Count; k++)
            {
                if (given[k] <= 0) continue;
                var i = probed[k];
                rigidSum -= given[k];
                mains[i] -= given[k];
                laid[i] = Slot((Flexible)children[i], i, mains[i]);
            }
        }

        // Container size. Fill on an axis the PARENT is sizing from its content has nothing to fill
        // — see AxisConstraint.Indeterminate. Without this a `Centered()` wrapper (Fill on both
        // axes, which is what makes centring possible at all) dragged its hugging parent to the
        // full width of the window: a 16dp badge came out 600dp wide, shoving its neighbours off.
        var mainIndeterminate = horizontal ? constraints.Width.Indeterminate : constraints.Height.Indeterminate;
        var crossIndeterminate = horizontal ? constraints.Height.Indeterminate : constraints.Width.Indeterminate;

        var mainStretched = horizontal ? stretchW : stretchH;
        var crossStretched = horizontal ? stretchH : stretchW;

        var contentMain = rigidSum + (flexTotal > 0 ? shared : 0) + gapTotal;
        var main = mainSize.Kind switch
        {
            SizeKind.Fixed => mainSize.Value,
            SizeKind.Fill when !mainIndeterminate && !float.IsPositiveInfinity(mainMax) => mainMax,
            // Stretched by the parent: the auto size IS the size it was given, and only then does
            // MainAlign have room to place anything — this is what makes a centred label centre.
            SizeKind.Hug when mainStretched != StretchKind.None && !mainIndeterminate && !float.IsPositiveInfinity(mainMax) => mainMax,
            _ => contentMain + padMain,
        };

        var crossContent = 0f;
        // Indexed to children.Count: the rented array is LONGER than the child list, and the slots
        // past it belong to whoever borrowed it last.
        for (var ci = 0; ci < children.Count; ci++)
            if (laid[ci] is { } laidChild)
                crossContent = MathF.Max(crossContent, horizontal ? laidChild.Bounds.Height : laidChild.Bounds.Width);
        var cross = crossSize.Kind switch
        {
            SizeKind.Fixed => crossSize.Value,
            SizeKind.Fill when !crossIndeterminate && !float.IsPositiveInfinity(crossMax) => crossMax,
            SizeKind.Hug when crossStretched != StretchKind.None && !crossIndeterminate && !float.IsPositiveInfinity(crossMax) => crossMax,
            _ => crossContent + padCross,
        };

        // Pass 3 — arrange along main (alignment applies when no flexible consumed the leftover).
        var free = MathF.Max(0, (main - padMain) - contentMain);
        var cursor = (horizontal ? flex.Padding.Start : flex.Padding.Top) + flex.Main switch
        {
            MainAlign.Center => free / 2,
            MainAlign.End => free,
            _ => 0,
        };
        var betweenExtra = flex.Main == MainAlign.SpaceBetween && inFlow > 1 ? free / (inFlow - 1) : 0;

        var crossExtent = cross - padCross;
        for (var i = 0; i < children.Count; i++)
        {
            var child = laid[i];
            if (children.IsOutOfFlow(i))
            {
                // Empty in the flow; the layout engine places it against the window once every ancestor is placed.
                if (child is not null) result.Adopt(child);
                continue;
            }
            if (child is null)
            {
                // Pure space (Spacer): no layout node, but its extent still advances the cursor.
                cursor += mains[i] + flex.Gap + betweenExtra;
                continue;
            }

            var childCross = horizontal ? child.Bounds.Height : child.Bounds.Width;
            // Spec S1 align-self: a child may override the container's Cross for itself (CSS twin).
            var alignment = children[i].AlignSelf ?? flex.Cross;
            var crossPos = (horizontal ? flex.Padding.Top : flex.Padding.Start) + alignment switch
            {
                CrossAlign.Center => (crossExtent - childCross) / 2,
                CrossAlign.End => crossExtent - childCross,
                _ => 0,
            };
            if (alignment == CrossAlign.Stretch
                && DeclaredSizeKind(SizedBy(child).Source, !horizontal) is not (SizeKind.Fixed or SizeKind.WindowMinus))
            {
                // CSS parity: stretch fills AUTO cross sizes only — an explicit cross size is kept.
                // Asked of what the child measured to, by the classifier the main axis asks: a
                // hand-kept list of its own missed a fixed Stack, Canvas, CameraPreview, ScrollView
                // and WebFrame, and stretched a 20-tall one to the row's 100 (#744).
                childCross = crossExtent;
                child.Bounds = horizontal
                    ? child.Bounds with { Height = crossExtent }
                    : child.Bounds with { Width = crossExtent };
            }

            child.Bounds = horizontal
                ? child.Bounds with { X = cursor, Y = crossPos }
                : child.Bounds with { X = crossPos, Y = cursor };
            result.Adopt(child);
            cursor += mains[i] + flex.Gap + betweenExtra;
        }

        result.Bounds = horizontal ? new Rect(0, 0, main, cross) : new Rect(0, 0, cross, main);
        return result;
    }

    /// <summary>
    /// Where a wrapped line measures an item's content: the content's own element, which for a
    /// <see cref="Flexible"/> is its child's, the node that is measured and the one whose state it
    /// reads.
    /// </summary>
    /// <summary>
    /// Flexbox §9.7 for the growers of a line where one keeps its content (<see cref="Flexible.KeepsContent"/>): each
    /// grows from the size in <paramref name="sizes"/> by its weight's part of <paramref name="free"/>, and one that
    /// would be narrower than its floor is held there, the rest shared again among the others.
    /// </summary>
    private static void GrowKeepingContent(float[] sizes, float[] weights, float[] floors, float free)
    {
        var held = new bool[sizes.Length];
        while (true)
        {
            var total = 0f;
            for (var i = 0; i < sizes.Length; i++)
                if (!held[i] && weights[i] > 0) total += weights[i];
            if (total <= 0) return;

            var stopped = false;
            for (var i = 0; i < sizes.Length; i++)
            {
                if (held[i] || weights[i] <= 0 || sizes[i] + free * (weights[i] / total) >= floors[i]) continue;
                free -= floors[i] - sizes[i];
                sizes[i] = floors[i];
                held[i] = stopped = true;
            }
            if (stopped) continue;

            for (var i = 0; i < sizes.Length; i++)
                if (!held[i] && weights[i] > 0) sizes[i] += MathF.Max(0, free) * (weights[i] / total);
            return;
        }
    }

    private static Element? ItemChild(Element? item, VisualNode source) =>
        source is Flexible ? item?.ChildAt(0) : item;

    /// <summary>
    /// Spec S3 — the wrapping flex pass (the CSS flex-wrap twin). A child breaks onto a new line when
    /// the size it asks for would overflow the main extent, CSS's hypothetical size: a Flexible's
    /// basis when it declares one, nothing for a WEIGHTED Flexible without one (CSS writes it
    /// <c>flex: n 1 0%</c>), and the size the child measures otherwise. Each line is then resolved
    /// on its own (below) and arranged with the container's <see cref="FlexNode.Main"/>; within its
    /// line a child follows <see cref="FlexNode.Cross"/> (or its own AlignSelf); lines stack with
    /// RunGap.
    /// </summary>
    private LayoutNode MeasureFlexWrapped(FlexNode flex, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var result = ctx.Node(flex);
        var horizontal = flex is Row;

        var (mainMax, crossMax) = horizontal ? (constraints.MaxWidth, constraints.MaxHeight) : (constraints.MaxHeight, constraints.MaxWidth);
        var mainSize = horizontal ? flex.Width : flex.Height;
        var crossSize = horizontal ? flex.Height : flex.Width;
        var padMain = horizontal ? flex.Padding.Horizontal : flex.Padding.Vertical;
        var padCross = horizontal ? flex.Padding.Vertical : flex.Padding.Horizontal;
        var runGap = flex.RunGap ?? flex.Gap;

        var mainAvail = mainSize.Kind == SizeKind.Fixed ? mainSize.Value - padMain
            : !float.IsPositiveInfinity(mainMax) ? mainMax - padMain
            : float.PositiveInfinity;

        // Measure every child, and note the size the line breaker works from, CSS's hypothetical
        // size: a pane with a basis of 440 asks for 440 whatever its content happens to measure, so
        // two of them share a line while there is room for both and take a line each when there is
        // not. A WEIGHTED Flexible without a basis asks for nothing, as CSS starts it from zero
        // (`flex: n 1 0%`): broken at its child's natural size, two of them around 600 boxes took a
        // line of 1000 each, where a browser puts both on one line at 500 (#728). That needs a line
        // to grow it, so on an UNBOUNDED main axis, where no line resolves, it asks for its child's
        // size instead, the content it contributes to a max-content container, as the single-line
        // pass gives it. Any other child asks for the size it measures.
        // What the lines lay out: an AdaptiveNode's place is its arm's (see LaidOutChildren).
        var children = new LaidOutChildren(flex.Children, ctx, at);
        var measured = new List<LayoutNode>(children.Count);
        var sources = new List<VisualNode>(children.Count);
        var hypothetical = new List<float>(children.Count);
        // Whether an item starts from nothing while it was measured against the whole line: it is
        // measured again where its line leaves it, wherever that is.
        var fromNothing = new List<bool>(children.Count);
        var grow = new List<int>(children.Count);
        var shrink = new List<int>(children.Count);
        // What each item is never narrower than: its content where it keeps it (Flexible.KeepsContent), else nothing.
        var floor = new List<float>(children.Count);
        // Where each item stands, kept beside it for every later measure of it. Neither the count
        // nor the node can say it again: the count skips a Spacer, and the node an AdaptiveNode
        // measures to is its ARM's, whose element sits one level under the node's own.
        var positions = new List<Element?>(children.Count);
        // A floating Pinned is out of the flow (#2161): laid out against the window, in no line, and adopted in its
        // place among the items, before the item it precedes, so the document keeps its order.
        List<(int Before, LayoutNode Node)>? aside = null;
        for (var i = 0; i < children.Count; i++)
        {
            var source = children[i];
            if (children.IsOutOfFlow(i))
            {
                (aside ??= []).Add((measured.Count, Measure(source, constraints, ctx, children.At(i))));
                continue;
            }
            var flexible = source as Flexible;
            var child = flexible?.Child ?? source;
            if (child is Spacer) continue;

            // A declared basis also BOUNDS the measure, so text inside wraps at the width the item
            // is going to get rather than at the whole line's.
            var basis = flexible is { Basis: > 0 } ? flexible.Basis : 0f;
            var constraint = basis > 0 ? MathF.Min(basis, mainAvail) : mainAvail;
            var forChild = constraints.ForChild(constraint, crossMax - padCross);
            // A zero weight without a basis starts from its CONTENT (#680), as the single-line pass
            // measures it: the main axis is decided by what goes in it, so a Fill has nothing to fill.
            var keeps = flexible is { KeepsContent: true };
            if (flexible is { Flex: 0, Basis: 0 } || keeps)
                forChild = horizontal
                    ? forChild with { Width = forChild.Width.DecidedByContent(true) }
                    : forChild with { Height = forChild.Height.DecidedByContent(true) };
            var itemAt = children.At(i);
            var node = Measure(child, forChild, ctx, ItemChild(itemAt, source));

            measured.Add(node);
            positions.Add(itemAt);
            sources.Add(source);
            // One that keeps its content is broken by it, its start held there, where any other weighted item without a
            // basis asks for nothing.
            var content = keeps ? horizontal ? node.Bounds.Width : node.Bounds.Height : 0f;
            var startsFromNothing = !keeps && basis <= 0 && flexible is { Flex: > 0 } && float.IsFinite(mainAvail);
            fromNothing.Add(startsFromNothing);
            hypothetical.Add(keeps ? MathF.Max(basis, content)
                : basis > 0 ? basis
                : startsFromNothing ? 0
                : horizontal ? node.Bounds.Width : node.Bounds.Height);
            floor.Add(content);
            grow.Add(flexible?.Flex ?? 0);
            shrink.Add(flexible?.Shrink ?? 0);
        }

        // The size each item OCCUPIES: its hypothetical one until its line resolves it. A Flexible's
        // item keeps it even when the line neither grows nor shrinks, so a zero weight at a basis of
        // 540 around a 400 box occupies 540, as in a browser, and not the box's 400.
        var resolved = new List<float>(hypothetical);

        // Break into lines, measuring against the hypothetical sizes. A line is "started" by the
        // items it holds, not by the size they ask for: an item that asks for nothing still has a
        // gap before the next one.
        var lines = new List<(int Start, int Count, float Main, float Cross)>();
        var lineStart = 0;
        var lineMain = 0f;
        var lineCross = 0f;
        for (var i = 0; i < measured.Count; i++)
        {
            var childMain = hypothetical[i];
            var childCross = horizontal ? measured[i].Bounds.Height : measured[i].Bounds.Width;
            var withGap = i > lineStart ? lineMain + flex.Gap + childMain : childMain;
            if (i > lineStart && withGap > mainAvail)
            {
                lines.Add((lineStart, i - lineStart, lineMain, lineCross));
                lineStart = i;
                lineMain = childMain;
                lineCross = childCross;
            }
            else
            {
                lineMain = withGap;
                lineCross = MathF.Max(lineCross, childCross);
            }
        }
        if (measured.Count > lineStart)
            lines.Add((lineStart, measured.Count - lineStart, lineMain, lineCross));

        // Resolve each LINE on its own — the second pass CSS makes, and the piece that was missing.
        // Leftover goes to the growers by weight; an overflowing line is taken back from the
        // shrinkers weighted by basis (as CSS scales it), never past the min-content floor the
        // engine already computes. That floor is this pass's and not the web's: the web writes every
        // Flexible `min-width: 0`, so a browser takes a shrinking one past its child's min-content,
        // and a Flexible around a 400-wide box in a wrapping row of 300 is 300 there and 400 here.
        // A child whose main size actually moved is measured again, so its text re-wraps and its
        // cross size is the one it will really occupy.
        if (!float.IsPositiveInfinity(mainAvail))
        {
            for (var l = 0; l < lines.Count; l++)
            {
                var line = lines[l];
                var slack = mainAvail - line.Main;
                var totalGrow = 0;
                var scaledShrink = 0f;
                var measuredElsewhere = false;
                for (var i = line.Start; i < line.Start + line.Count; i++)
                {
                    totalGrow += grow[i];
                    scaledShrink += shrink[i] * hypothetical[i];
                    measuredElsewhere |= fromNothing[i];
                }

                var keeping = false;
                for (var i = line.Start; i < line.Start + line.Count; i++) keeping |= floor[i] > 0 && grow[i] > 0;
                var growing = totalGrow > 0 && (slack > 0.01f || keeping);
                var shrinking = !growing && slack < -0.01f && scaledShrink > 0;
                if (!growing && !shrinking && !measuredElsewhere) continue;

                // A line that keeps content grows each item from its basis, holding one at its content.
                float[]? held = null;
                if (growing && keeping)
                {
                    held = new float[line.Count];
                    var weights = new float[line.Count];
                    var floors = new float[line.Count];
                    var free = slack;
                    for (var k = 0; k < line.Count; k++)
                    {
                        var i = line.Start + k;
                        var basis = sources[i] is Flexible { KeepsContent: true } f ? f.Basis : hypothetical[i];
                        held[k] = basis;
                        weights[k] = grow[i];
                        floors[k] = floor[i];
                        free += hypothetical[i] - basis;
                    }
                    GrowKeepingContent(held, weights, floors, free);
                }

                var resolvedMain = 0f;
                var resolvedCross = 0f;
                for (var i = line.Start; i < line.Start + line.Count; i++)
                {
                    var size = hypothetical[i];
                    if (held is not null)
                        size = held[i - line.Start];
                    else if (growing && grow[i] > 0)
                        size += slack * grow[i] / totalGrow;
                    else if (shrinking && shrink[i] > 0)
                    {
                        size += slack * (shrink[i] * hypothetical[i]) / scaledShrink;
                        size = MathF.Max(size, MathF.Max(floor[i], horizontal ? MinContentWidth(sources[i], positions[i], ctx) : 0));
                    }

                    // What it was measured against: an item that starts from nothing was measured
                    // against the whole line. Only a size that differs from that is measured again:
                    // a lone weighted item takes the whole line, and measuring it twice at every
                    // level of a nest of wrapping rows cost a leaf 1,024 measures at ten levels.
                    if (MathF.Abs(size - (fromNothing[i] ? mainAvail : hypothetical[i])) > 0.01f)
                    {
                        // Measured again inside the size it resolved to, so text re-wraps there. The
                        // item built below OCCUPIES that size, even when its content is shorter:
                        // otherwise the ones after it slide left and the line no longer fills what
                        // it was given.
                        var child = sources[i] is Flexible f ? f.Child : sources[i];
                        // Measured again with the element it was measured with first, where what it
                        // keeps between frames lives.
                        measured[i] = Measure(child, constraints.ForChild(horizontal ? size : crossMax - padCross,
                            horizontal ? crossMax - padCross : size) with { WidthIsACeiling = MainSizeIsACeiling(SizedBy(measured[i]).Source, horizontal) },
                            ctx, ItemChild(positions[i], sources[i]));
                    }
                    resolved[i] = size;

                    resolvedMain += size + (i > line.Start ? flex.Gap : 0);
                    resolvedCross = MathF.Max(resolvedCross,
                        horizontal ? measured[i].Bounds.Height : measured[i].Bounds.Width);
                }

                lines[l] = (line.Start, line.Count, resolvedMain, resolvedCross);
            }
        }

        // Each Flexible becomes an ITEM at the size it occupies, around its child, the shape the
        // single-line slot builds: a child with a size of its own keeps it, any other is pinned to
        // the item. Before this the child WAS the item, so on a line that neither grew nor shrank
        // a zero weight at a basis of 540 occupied its 400 box's width (or a 600 one's), where a
        // browser gives the item 540 and lets the box sit or overflow inside it. A scroller wider
        // than its item is measured again under the ceiling the web's `max-width: 100%` puts on it.
        for (var i = 0; i < measured.Count; i++)
        {
            if (sources[i] is not Flexible flexible) continue;
            var child = measured[i];
            if (MainSizeIsACeiling(SizedBy(child).Source, horizontal)
                && (horizontal ? child.Bounds.Width : child.Bounds.Height) > resolved[i] + 0.01f)
                child = Measure(flexible.Child, constraints.ForChild(horizontal ? resolved[i] : crossMax - padCross,
                    horizontal ? crossMax - padCross : resolved[i]) with { WidthIsACeiling = true },
                    ctx, ItemChild(positions[i], sources[i]));
            measured[i] = FlexItem(flexible, child, resolved[i], horizontal, ctx);
        }

        // Container extents.
        var contentMain = 0f;
        foreach (var line in lines) contentMain = MathF.Max(contentMain, line.Main);
        var main = mainSize.Kind switch
        {
            SizeKind.Fixed => mainSize.Value,
            SizeKind.Fill when !float.IsPositiveInfinity(mainMax) => mainMax,
            _ => contentMain + padMain,
        };
        var contentCross = 0f;
        foreach (var line in lines) contentCross += line.Cross;
        if (lines.Count > 1) contentCross += runGap * (lines.Count - 1);
        var cross = crossSize.Kind switch
        {
            SizeKind.Fixed => crossSize.Value,
            SizeKind.Fill when !float.IsPositiveInfinity(crossMax) => crossMax,
            _ => contentCross + padCross,
        };

        // Arrange line by line.
        var nextAside = 0;
        var crossCursor = horizontal ? flex.Padding.Top : flex.Padding.Start;
        foreach (var line in lines)
        {
            var free = MathF.Max(0, (main - padMain) - line.Main);
            var mainCursor = (horizontal ? flex.Padding.Start : flex.Padding.Top) + flex.Main switch
            {
                MainAlign.Center => free / 2,
                MainAlign.End => free,
                _ => 0,
            };
            var betweenExtra = flex.Main == MainAlign.SpaceBetween && line.Count > 1 ? free / (line.Count - 1) : 0;

            for (var i = line.Start; i < line.Start + line.Count; i++)
            {
                AdoptAside(i);
                var child = measured[i];
                var childMain = horizontal ? child.Bounds.Width : child.Bounds.Height;
                var childCross = horizontal ? child.Bounds.Height : child.Bounds.Width;
                var alignment = sources[i].AlignSelf ?? flex.Cross;
                var within = alignment switch
                {
                    CrossAlign.Center => (line.Cross - childCross) / 2,
                    CrossAlign.End => line.Cross - childCross,
                    _ => 0,
                };
                if (alignment == CrossAlign.Stretch)
                {
                    child.Bounds = horizontal
                        ? child.Bounds with { Height = line.Cross }
                        : child.Bounds with { Width = line.Cross };
                    // A Flexible's item stretches THROUGH to its child, which is what this pass
                    // stretched before the child had an item around it.
                    if (sources[i] is Flexible && child.Children.Count > 0)
                    {
                        var inner = child.Children[0];
                        inner.Bounds = horizontal
                            ? inner.Bounds with { Height = line.Cross }
                            : inner.Bounds with { Width = line.Cross };
                    }
                    within = 0;
                }

                child.Bounds = horizontal
                    ? child.Bounds with { X = mainCursor, Y = crossCursor + within }
                    : child.Bounds with { X = crossCursor + within, Y = mainCursor };
                result.Adopt(child);
                mainCursor += childMain + flex.Gap + betweenExtra;
            }

            crossCursor += line.Cross + runGap;
        }
        AdoptAside(measured.Count);

        result.Bounds = horizontal ? new Rect(0, 0, main, cross) : new Rect(0, 0, cross, main);
        return result;

        void AdoptAside(int before)
        {
            while (aside is not null && nextAside < aside.Count && aside[nextAside].Before <= before)
                result.Adopt(aside[nextAside++].Node);
        }
    }
}
