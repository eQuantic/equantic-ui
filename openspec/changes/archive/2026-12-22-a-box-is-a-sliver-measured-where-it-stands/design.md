## Prior art

Read in source for this design, never copied: Flutter at the tag 3.50.3 (commit 493b58a7f), .NET MAUI at 11.0.20, and
Blazor at v10.0.16 and at `main` (commit 8d45e89b9), because its scroll compensation is on `main` only. What was not
opened is named at the end of the section.

### Flutter

The question is about the third of its three trees, the render tree.

- **The adapter lays its child out, always** (`packages/flutter/lib/src/rendering/sliver.dart`,
  `RenderSliverToBoxAdapter.performLayout`). The child gets the view's width as a tight constraint and an unbounded
  height, and its height is the sliver's scroll extent in the same pass. The class comment says an invisible child is
  not laid out. The code has no such branch: it lays the child out whatever the offset.
- **The next sliver is placed from that height at once** (`rendering/viewport.dart`,
  `RenderViewportBase.layoutChildSequence`): each sliver's constraints come after the geometry before it is known, so
  nothing is ever assumed.
- **`scrollOffsetCorrection` belongs to slivers that place children they have not laid out.** A sliver that answers one
  stops the sequence; `RenderViewport.performLayout` calls `offset.correctBy` and lays out again, for a bounded number of
  cycles, then throws. `rendering/sliver_list.dart` answers one when its dead reckoning proves wrong.
  **`RenderSliverToBoxAdapter` never answers one**: a banner that grows above the viewport pushes what is being read.
- **Its size notifier reports no size** (`widgets/size_changed_layout_notifier.dart`): `SizeChangedLayoutNotifier`
  dispatches a notification with no data, stays silent for the first layout, and its documentation warns that building
  again from it creates a backwards dependency in the frame.

Why it got there: it lays slivers out in layout, so a box's size is there when it is needed. What it costs its users:
every adapter is built and laid out however far away, which its own documentation answers with "consider `SliverList`"
(`widgets/basic.dart`, `SliverToBoxAdapter`); a resize above the viewport jumps; and an app that wants a size writes a
render object of its own.

### Blazor

- **`Virtualize` has no boxes among its items.** A header is markup beside it, and what is above it in the scroller is
  no concern of the component's: its `IntersectionObserver` watches two spacers and hears how far each is showing
  (`src/Components/Web.JS/src/Virtualize.ts`). It never needs to know what stands before it.
- **It measures items as an average.** The script reads the distance between the spacers after rendering, and
  `src/Components/Web/src/Virtualization/Virtualize.cs` divides it by the items rendered to correct `ItemSize`, a guess
  the app gives (50 pixels by default).
- **It learned to compensate.** At v10.0.16 it turns the browser's scroll anchoring off, because anchoring against
  spacers that resize looped. On `main` it uses the browser's anchoring where it can and, elsewhere, a `ResizeObserver`
  that adds to `scrollTop` the growth of every item whose top is above the container's.

What it costs: a scrollbar that shifts as the average moves, and at v10.0.16 a jump whenever something above resizes.

### .NET MAUI

- **`CollectionView` has one header and one footer**, a `View` or a template
  (`src/Controls/src/Core/Items/StructuredItemsView.cs`), and no box between two lists.
- **Each platform measures them its own way.** The older iOS handler
  (`Handlers/Items/iOS/StructuredItemsViewController.cs`) adds the header as a subview, measures it again on layout and
  makes its height the scroller's top inset; its own comment says iOS would then scroll a growing header off the screen,
  so it rewrites the content offset, only while the offset is above the header's height. The newer one
  (`Items2/iOS/StructuredItemsViewController2.cs`) registers it as a supplementary view of the platform's layout. On
  Android (`Android/Adapters/StructuredItemsViewAdapter.cs`) it is one more adapter position the platform measures.
- **Any element reports its size**: `VisualElement.SizeChanged` (`VisualElement/VisualElement.cs`, read at
  `main`, commit 2e38b2360) is raised with no argument once the frame is set, and the handler reads `Width` and `Height`.

What it costs: two boxes at most, a behaviour that is the platform's, and an app that wants a banner between two lists
puts a `CollectionView` in a `ScrollView`.

### What this design does better or differently

- **What is being read stays put.** A box that resizes above the offset moves the offset with it. Flutter's adapter does
  not, and MAUI's older iOS handler only repositions near the header.
- **Nothing is asked for and nothing is averaged.** No item size and no estimate: a box is unknown for one build, then
  exact.
- **A size is a value an app can use**, in one node, where Flutter's notifier says only that something changed.
- **It costs a build where Flutter costs a layout.** The protocol runs in the build, so a size arrives after the frame
  that needed it. Decisions 3 and 6 say what that means on each target.

Not opened: Flutter's `RenderShrinkWrappingViewport` beyond its matching loop, MAUI's Windows handler and the platform
layouts under its iOS and Android ones, and the guides of the three projects apart from the documentation comments in
the files named. No claim here rests on them.

## Context

**The issue's claim, corrected.** "No node reports its size today" is true of an ordinary child and not of everything:

- `ScrollView.OnViewportChanged` and `TableViewport.OnViewportChanged` report the viewport, never the content
  (`ScrollView.cs:54`, `TableViewport.cs:58`; a search of `src` for `Action<Size>` finds these and their pass-throughs).
- `LayoutBuilder` tells its builder the room, not what the child took of it (`LayoutBuilder.cs:14-25`).
- A custom layout's delegate IS handed its child's size, on both targets: `GetPositionForChild(size, childSize)`
  (`SingleChildLayoutDelegate.cs:19`), from `custom-layouts.ts:81-91` and `MeasureVisitor.CustomLayout.cs:66-74`.

The issue also says the box reports "on Photon in layout". The extent is layout's, but it is reported from the realized
frame, as the viewport's is (`EmitVisitor.Containers.cs:26-29`): a node can be measured more than once in a frame
(`MeasureVisitor.Containers.cs:234`, `MeasureVisitor.Builder.cs:25-33`), and only the last measure is drawn.

**What a wrong extent breaks.** The slivers are stacked in a `Column` (`SliverSequence.cs:58-68`), so a box that is built
takes its real height in real layout, and everything after it is drawn where it belongs whether or not it was measured.
The measurement decides two things only: which rows the slivers after it BUILD, and the spacer that stands for a box in
a group that is not built. That is why the first frames need no correction, and why the served page is right without a
script.

## Goals / Non-Goals

**Goals:** a box between slivers, measured, on both targets from one C# source; the slivers after it windowed from the
measurement; no movement of what is read when a box above it resizes; the reporting node an app can use as the catalog does.

**Non-Goals**, each with its reason:

- **A list whose items measure themselves** (`SliverList`'s PARTIAL). It needs an extent per item, an estimate for the
  ones never seen and the correction of this change; it is its own slice.
- **`SliverPadding`, `SliverFillRemaining`, `SliverFillViewport`.** No measurement is involved in the first and the third,
  and the second needs the sum of what follows. None is in the issue.
- **A horizontal `CustomScrollView`.** The view is vertical today (`CustomScrollView.cs:89`). The adapter reads the
  height, and that line is what a horizontal view would change.
- **A key on `Sliver` itself**, so a whole group keeps its identity when another is inserted before it. Decided question 2.
- **Holding the offset when a list's `count` changes above it.** No sliver but a box reports a change of extent.
- **An estimate for a box never measured.** Decision 3.

## Decisions

### 1. The report is a public node, `Measured(child, onChanged)`

`public sealed class Measured : SingleChildNode`, `Action<Size> OnChanged`, shaped as `InView(child, onChanged)` and
`Hoverable(child, onChanged)` are. It reports the first size too, which Flutter's notifier does not: the first is the
one a window needs.

Alternatives, with what each costs:

- **The delegate of `CustomSingleChildLayout`** (exists). It is served hidden until a script lays it out
  (`WebLoweringVisitor.Containers.cs:909-920`), so a banner would be missing from the served page, and its delegate would
  have to call back from inside layout. Refused.
- **`Box.OnSizeChanged`**. A flag on one component where the rule is a node around any child (PRINCIPLES 15). Refused.
- **An internal channel for the adapter only.** `Components` and the realizers are separate assemblies, no realizer
  knows a component, and #1557 asks for blocks "public in the vocabulary so an app uses it exactly as the catalog does".
  Refused.
- **The name.** `SizeChangedLayoutNotifier` is Flutter's for a node that hands over no size and belongs to its
  notification bubbling, which this SDK does not have. `Measured` says what the child is, as `Pinned` and `Positioned` do.

Web: a `div` that passes its child's fill through, as `Hoverable`'s does (`interaction.ts:885-893`,
`WebLoweringVisitor.Interaction.cs:828-850`), without its pointer target. `InView`'s wrapper with no box and a marker on
the child (`interaction.ts:845-864`) is refused here: the child may itself draw no box, or be inline, and a
`ResizeObserver` reports no size for either. The size is a computed `width` and `height`: `offsetHeight` is
rounded, and `getBoundingClientRect` is scaled by a transform around it. A box that is not displayed computes to `auto`,
which is no number, so nothing is reported.

Whose computed size matters. The `div` is a block, so a column stretches it to its own width whatever the child states:
a box of 200 in a column of 590 was reported as 590 on the web and 200 on Photon (found by the review, and seen in both
browsers). So the size is the CHILD's box: the first element inside the `div` that is displayed and has one, read through
wrappers that draw none, with its padding, its border and its scrollbar where its width leaves them out. The `div` is read
where the child has no box, a run of words, which a column stretches on both targets. It is also asked first, because a
length a style states computes to itself in a part of the page that is not displayed. Both are observed: the child's
element, whose width the `div` says nothing of, and the `div`, which hears a child replaced by another. The adapter reads
a height alone, and a `div` is as tall as its child, so the slivers never met the difference.

Photon: measured by `MeasureWrapper`, reported in the emit walk against the last size its position kept, and only in a
tree that is drawn again (`PressScope.ReportsInView`, `EmitVisitor.Interaction.cs:95`).

### 2. The view keeps the measurement, by the box's place

`CustomScrollView` holds an internal `SliverExtents`: the last extent by place. It is the retained instance
(`CustomScrollView.cs:66-76` replaces the slivers and keeps the state), where the slivers are made again by every build.

A place is the path of the groups around the box, then in its own parent the `Key` of the adapter's child, or the index
when it has none. That is how the engine matches a column's children (`NodeElement.cs:204-243`), and the adapter writes the
same key on the node it builds, so the measurement, the position and what the box holds move together. With no key of the
child's, the node is keyed by the place itself: `Measured` tells a size once, so where a sliver of the app's own shows
another of the slivers it holds, at a place of its own, a box of the same height as the one that stood there would never
be told of, and would count 0. Cases:

- **Two boxes, one inserted before another.** Keyed, the old one keeps its number and its state. Not keyed, both follow
  the index: the first build uses the old numbers one place off, the positions report what changed, and it settles in
  one more build.
- **A box in a `SliverMainAxisGroup`.** Its place starts with the group's, so two groups' first boxes never meet.
- **A repeated key** in one parent: the second takes its index, so they never share a number.
- **A sliver that goes** takes its number with it, at the end of the build. A group out of reach still lays its slivers
  out (`SliverMainAxisGroup.cs:31-42`), so its boxes keep theirs.

How a sliver reaches it: through `SliverContext`, whose documentation now says it is the same for every sliver but for
the place. Three public members: `MeasuredExtent(constraints)`, `Measure(child)` and `At(index, sliver)`. `At` takes the
sliver and not a key, so that nobody can forget the key: it reads it from the sliver itself, through an internal member
of `Sliver` that answers none and that the adapter answers with its child's. A group that wrote `At(i)` would have
dropped the key in silence, its number following the index while its node followed the key. A key of the sliver's own,
later, arrives through the same call. `MeasuredExtent` also RECORDS where the box stood, the constraints decision 5
reads, and its documentation says so: a sliver that kept the answer instead of asking on every `Layout` would have the
offset corrected from a place it is no longer in.
`SliverSequence` calls `At` for each sliver. A group an app wrote calls it too, and one that hands on its own context to two
boxes is refused by `Measure`, which knows it was asked twice for one place in one build.

Refused: the number on the adapter (lost at the next build), and by reference to the adapter or its child (new at every
build). #2598, open, gives every factory a `key`, so `SliverToBoxAdapter(Card(…, key: "offer"))` will need no
initializer. Slivers have no factory, so they get none from it, and this change does not depend on it.

### 3. A box never measured counts as 0

At the top of the view this is always safe: the rows reached after a box start no earlier than the ones reached if it
were not there, so the first window holds at least every row in view. For the scenario of the spec, computed: assumed 0
the second list builds the items 0 to 7, and measured it builds none. A positive guess that is too large leaves rows
missing instead, in the served page above all, where nothing corrects them until a script runs.

What the first build and the served page hold: the box itself, whole, and the slivers after it windowed as if it were
not there. The content's extent is right at once, since the box is laid out for real.

Away from the top, a box met for the first time (inserted, or in a group reached by a jump) can leave rows missing for
one build. In the browser that build is not painted (decision 6); on Photon it is one frame.

Refused: an `estimatedExtent` parameter. It is a number the measurement replaces, asked of someone who does not know it.

### 4. A box is built whenever its parent builds

In the view that is always, as Flutter lays its adapter out always: what the box holds (typed text, a playing video, an
image on its way) survives the scroll, and a measurement is always the truth. It is also the rule of a pinned header
(`SliverPersistentHeader.cs:73-76`). In a group it is while the group is in reach: a group "builds nothing while it lies
wholly before or past the view's cache" (`SliverMainAxisGroup.cs:7-12`), which is what makes a list of five hundred
sections cheap, and a box must not undo it. While it is out, its last measurement stands in the group's spacer. If the
width changed meanwhile, the number is old until the group comes back and is measured again.

This departs from Flutter for a box in a far group: what it held starts again. An app that needs it kept puts the box in
the view, or keeps the state above the view.

### 5. The offset moves with a box that resizes above it

When a report changes a box's extent by `d`, the view asks where the box stood when it was last laid out. If the box
started before the offset and ended at or before the visible start (`scrollOffset > 0` and `extent <= scrollOffset +
overlap`, both in the constraints it was handed), the view adds `d` to its offset. Otherwise the box is in view or below
and the offset stays: opening a disclosure must not move it from under the finger. The same rule covers a first
measurement, whose old extent is 0.

Do we need Flutter's correction? Flutter's adapter does not have it. We do, for two reasons: the browser's own anchoring
is off for every scroll view, on purpose (`containers.ts:155`, `WebLoweringVisitor.Containers.cs:773`), so nothing else
would hold the page still; and a box in a group never built is a child placed before it was laid out, which is the very
case Flutter's list corrects.

The channel is new, `ScrollView.OffsetCorrection`, a running total whose changes the view moves by. The existing
`ScrollView.Request` is refused for this: it is an absolute offset, so a scroll made between the report and the build
would be undone, and on Photon it ends a glide (`MeasureVisitor.Containers.cs:259-271`), so scrolling up into a section
would stop dead. A total rather than a step, because two builds may pass before one is drawn, and a step would be lost.
Each realizer keeps the last total on the view's position. When a build carries a `Request` too, the correction goes first
and the request wins.

**What an end refuses is let go.** Flutter corrects an offset, then clamps it, and owes nothing. The first version kept
the refused part and added it to the next change, and the review found what that does: a view at its end refuses 50, the
reader scrolls 500 up, a box above grows by 10, and the page jumps by 60. The content had moved long before, so the 50 was
nobody's to give back. One remainder is still owed, on the web alone: what a scroller of whole pixels rounds away, always
under one pixel (measured below), without which an animated box of short steps would never move the view.

A finger's scroll on Photon is counted from its press, so a correction moves that start too, by what it moved the VIEW and
not by what the total says: with the refused part in it, a finger at the end dragged through that many points before
anything moved. `ScrollClock.CorrectedOf` is that count, kept beside the offset it belongs to. What an end that came nearer
took is in it from the frame that took it, and the correction that follows adds only what it still moves. With the whole
correction added there, a finger that pressed between the two frames was moved by the shrink again, 230 points for a drag
of 30. A drag in that frame keeps what the end took, so the correction is not counted twice either, and once a view has left
its end that part makes up for the shrink above it and for nothing more.

**The total is a `float?`, and null is a view that takes none.** With a `float`, 0 said both "nothing has grown yet" and
"never asked". A plain view in the browser then declared nothing until its first correction, so nobody had heard where it
stood before the content's end pulled it back, and that first change was counted from the wrong place. A view that states
0 is heard from its first build.

**Near the content's end one shrink does two things.** It brings the end nearer, which pulls the view back at layout, and
it asks for its correction in the build that follows. Counted from where the end left the view, the shrink moved it twice:
at 2300 of 2400, a box that lost 200 left the view at 2000 instead of 2100 (a probe on Photon found it, and the browser
clamps the same way). Flutter corrects an offset before it clamps it, inside one layout. Here the two are a build apart, so
each realizer remembers what the end took and counts the correction from before it. Photon keeps the cut on the view's
position for one frame, a glide's destination with it. A browser raises the scroll event of a cut one frame later, so the
offset last heard is still the one before. On Photon the cut is also REPORTED after what the view holds, which is a
browser's order, and the view hears no offset while a correction of its own waits for its build: it has already placed
itself where that build leaves it. Without that the rows of the next frame were built for an offset short by the cut, and a
shrink larger than the overscan drew a frame with nothing in it.

### 6. Convergence

A report stores the exact extent, corrects the offset if decision 5 says so, lays the slivers out again and builds only
when a built range moved or half a point of correction has not been delivered: the test a scroll already takes
(`CustomScrollView.cs:99-116`) and the tolerance of the viewport's report (`:120-125`). Storing the exact number each time
is what keeps small changes from adding up unseen.

Why it does not loop: a box's height depends on its content and on the view's width, and neither depends on which rows
are built. So one measurement gives one answer, and the second report is equal and silent. The exception is an app whose
own callback resizes the box it measures. In the browser the ninth render of one task waits for a frame
(`render-scheduler.ts:42`, `:122`), so it costs a render a frame and never hangs the page; on Photon each turn is a
frame already.

The view's width is not free of what is built in one case: a scrollbar that takes space comes and goes with the
content's extent (found by the review of #2617). A box of wrapped text above a grid of the maximum-extent delegate has
both halves of it, since the bar changes the width, and the width changes the box's height and the grid's columns. What
stops it is #2617's rule: when the room goes back to what it was with the view's own box unchanged, the width REPORTED
settles on the narrower one. The grid is then laid out in one width whatever the bar does, and what is left to follow the
real width is the box, which the browser lays out itself, bar and content together, as it does any page: the box's
number reaches the windows, and never the content's extent (Context, "What a wrong extent breaks"). The exception is a
box in a group out of reach, whose last measurement IS in the content's extent, in the group's spacer (decision 4). That
does not loop either, for another reason: a box that is not built reports nothing, so its number stands still.
Until it settles the box may report each of its two heights twice, and the offset does not drift: each report corrects
by the difference from the last extent, so the total is the last height less the first, however many came between.
That is reasoning from the code and not a measurement, so task 6.3 counts what the page writes in that very case.

How long it takes, read in the code:

| | Web | Photon |
|---|---|---|
| First build | the pass is written, then one microtask reads the viewport and the box together (as `scroll-viewports.ts:164-178`), and the corrected build is written in the same task | frame 1 draws and reports, `HasDirty` asks for the next (`PhotonHost.cs:475-476`), frame 2 draws the corrected windows, as for a list alone |
| A box that resizes on its own | the `ResizeObserver` answers after layout and before paint, and the build it asks for is a microtask of that callback | the frame that shows the new size reports it, and the next one draws the correction |
| Painted before it is right | none, measured (task 0.1) | one frame |

On Photon that one frame is real for a box above the offset: the shell presents every frame it renders
(`PhotonWindow.cs:248`, `:257`), so what is read is drawn `d` lower, then back. Decided question 1.

A box that ANIMATES above the offset is a run of such frames. Each frame draws the step it has just taken and corrects the
one before, so what is read stands displaced by the current step for as long as the animation lasts, never by the sum of
them, and is right in the frame after the last step: a box that grows 200 points in 20 equal frames shows 10 points
of displacement on each. In the browser each step is corrected before it is painted, and what is left is under one pixel,
the part of the total a scroller of whole pixels cannot take yet.

### 7. The rest of the protocol

- **`Overlap`**: the adapter answers no obstruction, so it adds none, and the headers after it are handed what they were.
  Its measurement never moves an overlap.
- **`RemainingPaintExtent`** bounds what it answers as painted, as a list's does.
- **The cache**: the box ignores it, being built with its parent. The slivers after it have their cache counted from the
  measured extent, by `SliverSequence.LayOut` as it is.
- **What it builds**: `Measured` around a full-width `Column` of the child, so a child is stretched across the view as
  any child of a column is. Flutter's constraint is tight and forces even a child with a width of its own; here a stated
  width stands. The parity row says so.

### 8. A child that resizes later

An image that loads, a font that arrives, a disclosure that opens, a window made narrower: all are the box's size
changing with no build of the view. The browser's observer and Photon's next frame report each one, and decisions 5 and
6 apply. An animated disclosure reports every frame and builds only when a row enters or leaves a window.

## What was measured, read and not measured

**Computed** with the protocol's own arithmetic, in a script run beside this design (viewport 400, cache 250): every
window and extent in the spec's scenarios. The wrong answers the tests must catch: at 1000 points the second list builds
12 to 57 when the box still counts 0, and 0 to 32 when a box grown from 300 to 500 is not corrected.

**Measured** in chromium 145 and firefox 146, headless, on a plain page (tasks 0.1 and 0.2):

- **Nothing is painted between a resize and the corrected offset.** A box above the offset went from 300 to 500 and back
  every third frame, and its `ResizeObserver` queued a microtask that moved `scrollTop`. In 30 screenshots a browser, none
  showed the content displaced, and no task that looked between frames saw it so (53 resizes in chromium, 36 in
  firefox). The same page with the move left to the next frame showed it displaced in 13 and in 9 of 30, so the
  instrument sees what it looks for.
- **The computed `height` is the box's own**: 100.5 for a box 100.5 tall, also under a `scale(0.5)`, where
  `getBoundingClientRect` reads 50.25. `offsetHeight` reads 101. Inside a part not displayed it reads `auto`.
- **`scrollTop` holds whole pixels in both**, at a device pixel ratio of 1 and of 2: 1000.4 reads back 1000, 1000.6 reads
  1001, and ten moves of 0.4 leave it at 1000. So the web realizer reads back what the browser took, and what the rounding
  left, under one pixel, goes with the next change of the total. A realizer that recorded the total it asked for would
  lose every step of an animated box shorter than half a pixel.
- **A touch fling goes on after `scrollTop` is moved** (chromium): moved by 200 on its way, it ended 212 further than the
  one left alone.

**Read**: every `file:line` above, and the projects of the first section.

**UNMEASURED**, each with its task:

- That a wheel's smooth scroll goes on after `scrollTop` is moved: headless, both browsers jump to the end in one step,
  so there was no animation to move under (0.2). A touch fling in firefox, which Playwright cannot synthesize.
- That a box of wrapped text above a grid settles under a scrollbar that takes space, and that its offset does not drift
  where the bar stays: 6.3. The two cannot be one case: settled, the content fits and there is nothing to scroll.
- How the displaced frame on Photon looks to a person: 6.4. That it is one, and one step of an animation, is a test: 4.1.
- That a box above the offset is still walked by Photon's emit pass (a search found no culling there): 3.1.
- WebKit, which the e2e does not run.

## Risks / Trade-offs

- **An app with hundreds of boxes in one view builds them all**, as in Flutter. The wiki says to use a list or groups.
- **A new node reaches every realizer.** `IVisualNodeVisitor` makes the compiler name each one in C#; the TypeScript
  registry is typed by node kind.
- **The served page holds more rows than needed** after a box: 28 instead of 13 in the scenario of the spec.
- **PR #2617 merges first**, and #2598 may touch `UI.cs` on either side: `UI.Measured` then takes its `key`.

## Migration Plan

Nothing to migrate. Upgrading says what a group of an app's own does to hold boxes: `sliver.Layout(constraints,
context.At(i, sliver))`, and the same in `Build`.

## Decided Questions

Decided by the release's coordinator on 2026-12-21, and the maintainer may change any of them until the pull request merges.

1. **Photon may show one displaced frame when a box above the offset resizes.** The native track is experimental in 1.0,
   and the cure (a host that draws again before presenting) changes every shell. The limit is held by a test and not by
   a look: consecutive frames drawn after the resize, exactly one displaced and the next right, and the same read over
   an animated box, whose every frame is behind by its own step (decision 6).
2. **A key on `Sliver` is a follow-up**, #2622, and not in this slice. It has to be honoured by every sliver, and the
   child's key already covers the boxes this issue is about.
3. **`MeasuredExtent`, `Measure` and `At` are public.** `At` must be, for the groups apps write today, and the other two let
   an app write a measured sliver of its own, which is the rule of #1557. `At` takes the sliver (decision 2).
