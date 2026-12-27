## Prior art

Read in each project's documentation and source, as `docs/PRIOR-ART.md` lists them for scrolling ("Scrolling, slivers
and virtualization"). Only the ideas are taken, never their code.

### Flutter

The question is about two of Flutter's three trees, and keeping them apart decides the design.

- **The render tree** (`RenderSliverPersistentHeader` and its subclasses `…Scrolling…`, `…Pinned…`, `…Floating…`,
  `…FloatingPinned…`) owns the GEOMETRY per frame. `performLayout` takes the constraints' `scrollOffset` and answers
  `scrollExtent = maxExtent`, a `paintExtent` of `max(minExtent, maxExtent - scrollOffset)` when pinned and
  `maxExtent - scrollOffset` when not, `maxScrollObstructionExtent = minExtent` when pinned, and lays its child out at
  the shrunk extent. A floating one keeps `_effectiveScrollOffset` and `_lastActualScrollOffset` ON THE RENDER OBJECT:
  that is where the direction state lives.
- **The widget tree** owns the LOOK: `SliverPersistentHeaderDelegate.build(context, shrinkOffset, overlapsContent)` is
  called again on every frame the extent changes, and `FlexibleSpaceBar` reads `FlexibleSpaceBarSettings` (an
  inherited widget the `SliverAppBar` places) to scale its title from `expandedTitleScale` to 1 and fade and move its
  background by `CollapseMode` (`parallax`, `pin`, `none`). The look is a rebuild per frame.
- **Sections**: `SliverMainAxisGroup` lays its slivers out as one, and a pinned header inside it is pushed off by the
  group's end. A pinned header after another stacks under it through the constraints' `overlap`.
- **The toolbar**: `SliverAppBar` keeps `NavigationToolbar` (leading, title, actions) at the top of the shrinking bar
  and the flexible space behind it; `toolbarHeight` is the bar's `collapsedHeight` by default.

Parity rows today: `RenderSliver`/`SliverConstraints`/`SliverGeometry` SAME (run in the build), `CustomScrollView`
SAME, `SliverList` PARTIAL. There is no row for `SliverPersistentHeader`, `SliverAppBar`, `FlexibleSpaceBar` or
`SliverMainAxisGroup` yet; this change adds them.

Why it got there, and what it costs: the delegate's `build(shrinkOffset)` lets an app draw anything at any shrink, a
different child included, and it is the reason a collapse rebuilds the header's subtree on every frame. On a target
that scrolls on the compositor, as the web does, a rebuild per frame lags the geometry by at least one frame and diffs
what did not change.

### Blazor

Blazor has no sliver, no pinned header and no collapsing bar. `Virtualize` (`Virtualize.cs`, `Virtualize.ts`) windows
one list between two spacer elements (`SpacerElement`, a `div` or a `tr`) that an `IntersectionObserver` watches, and
`QuickGrid`'s own stylesheet positions its column options but pins nothing. A header that stays at the top is the
app's own CSS (`position: sticky`), a header that collapses is the app's own script, and both are written per page,
outside the component model, with no answer for a second header that must stack under the first.

### .NET MAUI

MAUI has no pinned or collapsing header either. `CollectionView` groups items (`IsGrouped`, `GroupHeaderTemplate`) and
draws each group's header in flow, where it scrolls away with its items; nothing in its grouping documentation pins it.
The one collapse it offers is an iOS platform-specific: `NavigationPage.PrefersLargeTitles` and `Page.LargeTitleDisplay`
ask UIKit for a large title that turns into a standard one as the content scrolls. It is the platform's own bar,
on one platform only, with no flexible space, no look of the app's and nothing on Android, Windows or the Mac. The
`ScrollView` design note describes one scrolling container and no header at all.

### What this design does better or differently

- **One vocabulary, every target.** A pinned header, a section header pushed off at its section's end, and an app
  bar that collapses into its toolbar are written once in C# and drawn by the web's sticky and Photon's layout alike,
  where Blazor leaves them to per-page CSS and script and MAUI to one platform's navigation bar.
- **The geometry is the render tree's, as Flutter's is**, and the protocol carries Flutter's `overlap` and
  `maxScrollObstructionExtent`, so a section header stacks under the bar with no arithmetic of the app's.
- **The look is declared, not rebuilt** (`BoxStyle.Collapsed`, decision 2). Flutter's builder of the shrink offset is
  not offered: a collapse writes one number per frame and rebuilds nothing, on the web through `--eq-collapse` and on
  Photon through the fraction `PinSticky` publishes. What a builder could do that a diff cannot (a different child at a
  shrink, a curve) is stated in the parity row, with the `Stack` of both children as the way to write the first.

## Context

The general capability: **a header whose geometry and look follow the scroll of the view it is in**: it can stay at the
viewport's start, give up part of its extent first, stay above its own section only, and change its look continuously
as it collapses. An app bar over a cover and a contacts list's letters are two cases of it, not its shape.

What the tree has (verified on this branch, stacked on #2154):

- **The sliver protocol (#2065).** `CustomScrollView` runs it in its BUILD pass from the `ScrollView`'s `OnScrolled` and
  `OnViewportChanged` out-channels, stacks several slivers in one `Column`, and builds again only when a sliver's built
  range moves. A rebuild rebuilds the WHOLE view: every sliver's `Build` runs again, the rows in the window included.
- **`Pinned`** (`Primitives/Nodes/Pinned.cs`): `Offset`, `Float`, `ScrolledStyle`, `Transition`.
  - Web (`LowerPinned`, twin `lowerPinned` in `lowering.ts`): `position: sticky` (`fixed` when `Float`), `top: Offset`,
    z-index band 100 (110 floating), `data-eq-pinned`.
  - Photon (`PinSticky`, `MeasureVisitor.Containers.cs`): after the scroll view's measure, a `Pinned` whose viewport Y
    is above its `Offset` is moved down to it. Found while reading it, each a defect a test must show first:
    1. **No release.** It never lets go at the end of its parent; the web's sticky does.
    2. **No nesting.** It moves a header and does not descend (`continue`), so a header inside a header is never pinned.
    3. **Not at rest.** It runs only when `offset > 0`; the web's sticky moves a header whose `Offset` is below its
       place in flow from the first frame.
    4. **Paint order.** Photon paints in child order, so the rows that scroll under a pinned header are drawn AFTER it,
       over it, and take the presses aimed at it. The web's comment beside `PinnedLayer` says "Photon needs none of
       this: paint order IS child order there": that is exactly the bug, for chrome. No sample uses `Pinned` on Photon,
       which is why it never showed. Filed as #2160, a Bug of shipped behaviour that the realizers session owned: this
       change does not fix it. #2171 fixed it, and this branch carries the fix.
  - Stale words: `Pinned`'s doc ("renders in flow until engine scrolling lands"), `MeasureVisitor.Visit(Pinned)`'s
    comment (the same), and `PinSticky`'s "no end-of-container release, that fence joins the compositor polish".
    Engine scrolling landed; the fences describe what is now a defect.
  - **`Pinned.Float` on Photon** is not realized: `Visit(Pinned)` measures it in flow like any `Pinned`, and `PinSticky`
    pins it like a sticky one, so it takes layout space and scrolls until it pins, where the web fixes it to the viewport
    and gives it no space. Its doc fence ("pins floating chrome with the overlay pass when the shell lands") is stale.
    It is also not Flutter's `floating` (a header that comes back on a scroll toward the start). The first is #2161, a
    Bug; the second is #2158, the floating slice (below), which renames the member after #2161 realizes it.
- **The scrolled state (#506, #1770).** The runtime's one capture-phase scroll listener per page, coalesced to one pass
  per frame (`scrolled-pinned.ts`), sets `data-eq-scrolled` on each header; boxes follow through `BoxStyle.Scrolled`.
  Photon sets `PressScope.SurfaceScrolled` from the nearest vertical scroll view and `InScrolledHeader` from the
  nearest header. A threshold crossed, never an offset followed.
- **`AppBar.Scrolled`**, "owner-driven until scroll linking". Scroll linking is #1770, which landed.
- **`InheritedComponent`** exists (Flutter's `InheritedWidget`), but on the web and the server a context answers null
  until #1395 gives them an element per position.

## Decisions

### 1. The geometry is the render tree's, run by the realizers; the protocol only states extents

A header's per-frame position belongs to the realizer, as Flutter's belongs to its render object, and our realizers
already pin: the web through `position: sticky`, which the compositor scrolls in step with the content, and Photon
through `PinSticky`, in the measure of every frame. A collapsing header is a sticky header that scrolls by its
collapse range first: **`Pinned.CollapseExtent`**, and the header pins at `Offset - CollapseExtent`.

- Web: `top: <Offset - CollapseExtent>px`, a negative `top` once anything collapses. The header is `maxExtent` tall in
  flow; as the view scrolls by `c` it moves up with the content and then sticks with only its last `minExtent`
  showing. MEASURED (task 4.3): a negative sticky inset pins as the arithmetic says in chromium and firefox; the
  computed `top` is `-144px` and the field guide's bar sticks at -144, and the toolbar, sticky inside it, stays at 0.
- Photon: the same line in `PinSticky`, with the release (decision 3).

The protocol states the extents and nothing per frame: the header sliver is always built while its parent builds, so a
scroll that collapses it moves no built range and builds nothing.

**The look follows a fraction, published by the header.** Both realizers compute, from where the header is DRAWN, the
same number:

```
fraction = clamp((Offset - drawnTop) / CollapseExtent, 0, 1)        (a header with CollapseExtent > 0)
```

`drawnTop` is the header's top relative to the viewport's start of the surface it pins to (the nearest scroll view, or
the page). At rest the header is at or below `Offset` and the fraction is 0; pinned it is at `Offset - CollapseExtent`
and the fraction is 1; released past its parent's end it is higher still and the fraction stays 1. The web reads
`drawnTop` from the header's rectangle against its surface's, and `Offset - CollapseExtent` from its computed `top`;
Photon reads both from the layout `PinSticky` just wrote.

**A header that is not pinned is a pinned header in a box of exactly its extent.** The sticky containing block (web) and
the parent (Photon, decision 3) then leave it no room to move, so it scrolls with the content, while the fraction is
still published from where it is drawn. One node, one arithmetic, and the scrolling `SliverPersistentHeader` and
`SliverAppBar` get Flutter's look with nothing new in the vocabulary. The site that builds it says so in a comment,
because the trick is not obvious to a reader.

### 2. The look: a diff the realizer interpolates, never a rebuild

Weighed for the web (the target that does not build per frame):

| | what runs per scroll frame | what it costs or breaks |
|---|---|---|
| **A. Flutter's rebuild through a builder of the shrink offset** | `SetState` on the `CustomScrollView`, whose build runs every sliver's `Build` again (the protocol runs in the VIEW's build, so the granularity is the view, not the header), the reconciler diffs the window's rows, DOM writes | a screenful of rows rebuilt and diffed per frame for a header that changed one number; the look lags the compositor-scrolled geometry by at least a frame; the first frame on the server cannot know the offset anyway. Not measured: the decision does not hinge on the number, because the rebuild is the whole view's by construction |
| **B. A paused keyframe animation scrubbed by a negative `animation-delay`** driven by a custom property | one property write on the header | an animation's value sits in the ANIMATION origin, above every author declaration, so a control's hover, focus and press on the same member LOSE to it, contradicting the order #1770 established (resting, scrolled, then the control's states); one `@keyframes` per distinct diff |
| **C. Each declaration interpolates on one inherited custom property** (chosen) | one property write on the header, `--eq-collapse`, only when it changed | none of B's: the declarations are ordinary author rules at a chosen weight; `calc()` for numbers and lengths, `color-mix(in srgb, …)` for colours, a shadow list padded to equal length as CSS pads one. MEASURED (task 5.6): `calc(var() * 100%)` as a `color-mix` percentage holds in chromium and firefox, a shadow's alpha reading full × fraction at 0.5 |
| D. CSS scroll-driven animations (`animation-timeline`) | nothing in script | B's cascade problem, and not enabled by default in every browser the suite runs (firefox, UNMEASURED here); Photon still needs the fraction. A later replacement for the listener, not for the shape |

So: **`BoxStyle.Collapsed`**, a `StyleDiff` beside `Scrolled`, `Hover`, `Focus` and `Pressed`. A box blends from its
RESTING value of each member the diff names toward the diff's value by the nearest collapsing header's fraction.

- Order on both targets: resting, `Scrolled`, `Collapsed`, then hover, focus and press. On the web the family is
  `collapsed|<declaration>` at weight (0,1,2) (`html body .eq-x`): above the scrolled family's (0,1,1), below a hover's
  (0,2,0). Photon lays it in `EffectiveStyle` in the same place.
- It blends from the resting value, not the scrolled one, because the web writes the interpolation at lowering time
  and cannot know whether the scrolled rule applies; Photon does the same so the two agree. A member both name: the
  collapsed blend wins, as it is laid later.
- **What it accepts**: colours (`Background`, `Foreground`, `BorderColor`), `Opacity`, `Transform` (each component:
  translations, the fractional ones included, rotation, scale), `Elevation` and `Shadows` (as their shadow lists),
  `BackdropBlur`. **Refused where it is written**, by `BoxStyle.Collapsed`'s `init`, as `AppBar.Actions` refuses a
  fourth action: `Gradient` (a gradient does not interpolate in CSS) and `BorderWidth` (it moves layout under
  `border-box`). An instrument that fails, not a member silently ignored.
- **The collapse follows the scroll exactly**: a member `Collapsed` names is left out of the box's transition on both
  targets, or each frame's value would glide behind the finger. The trade-off: a hover on that same member snaps.
- **The nearest COLLAPSING header decides.** On the web this is CSS inheritance: only a collapsing header writes
  `--eq-collapse`, so a box inherits the nearest one's, and a header nested in it that collapses nothing passes it
  through. Photon's `Visit(Pinned)` sets the fraction for its subtree only when it collapses. This matters: the toolbar
  is a pinned header nested in the bar's (decision 5), and its boxes must still follow the bar. It is a different rule
  from #1770's "the nearest header decides" for the threshold, and the doc of each says which.
- **Interpolation agrees across targets**: colours premultiplied in sRGB (what `color-mix(in srgb)` does), transforms
  component by component with one function list in one order on both, as the web already lowers `Transform2D`.
- A re-render must keep the fraction: the runtime writes `--eq-collapse` as an inline property the lowering never
  writes, so the reconciler, which diffs the tree it lowered, does not take it away (task 5.1 proves it, the way back
  of PROVING 13). The lowering writes nothing for it, so the server renders the resting look and the first client pass
  (`scheduleScrolledSync`) corrects a restored scroll before the first paint.

The difference from Flutter, stated in the parity row: the developer declares the collapsed look instead of building it
from `shrinkOffset`, and nothing is rebuilt. What a builder could do that a diff cannot (choose a different CHILD at a
shrink, a non-linear curve) is not offered; a curve is a possible widening of `StyleDiff`'s blend later, and a
different child is a `Stack` of both with opposite opacities, as #1770's example already writes.

### 3. Photon's pin, written as the web's sticky

`PinSticky` becomes, for every `Pinned` in a scroll view's content (not crossing a nested scroll view), at EVERY offset:

```
flow    = the header's viewport Y in flow (parent's viewport Y + its Y in the parent)
line    = Offset - CollapseExtent
end     = parent's viewport Y + parent's height - parent's bottom inset (padding + border)
shown   = max(flow, min(line, end - header extent))
```

The outer `max` is the web's: a sticky box is shifted toward its line only as far as its containing block lets it,
and never against it, so a header whose parent ends before the header does (the parent overflows) stays where it
stands in flow. A floating `Pinned` is not in this pass at all: it is fixed to the window (#2161).

It then descends into the header with `shown` as its origin, so a header nested in it pins inside it. `end` is the
parent's CONTENT box because the web's sticky stays inside its containing block's content box. The parent is the
`LayoutNode` that holds the header: for a header of a `SliverMainAxisGroup`, the group's `Column`, which spans the
group's whole extent because unbuilt children are spacers of their extent.

The release only ever lets go: `shown` never goes BELOW `flow`. `flow ≤ end - extent` holds in flow for a header its
parent contains, and for one its parent does not (a box shorter than the header, which overflows it) the outer `max`
keeps the header in flow, where the web keeps it. A header in a box of exactly its extent has `end - extent = flow`, so
`shown = flow`: the scrolling header of decision 1.

**Paint order** (#2160, fixed by #2171 and not by this change; recorded here as the shape the design assumes): the emit walk paints a node's `Pinned` children after its other children, in their order, so they
draw over and take input above the siblings scrolled under them, as the web's chrome band (z-index 100) does. The
semantics walk is untouched: a reader still hears a header before its section. The rule is per parent, as the slivers
build their headers directly into the view's or the group's `Column`; a `Pinned` an app nests deeper inside a wrapper
whose later siblings scroll under it is the limit the doc states (the web lifts it to the scroll view's stacking
context). Moving the order in LAYOUT, as `Stack` does for `Positioned.Layer`, was the other shape and is refused: the
semantics walk reads layout order, so the header would be heard after its rows.

### 4. The vocabulary

| new or changed | where | why this name, and this shape |
|---|---|---|
| `Pinned.CollapseExtent` | Primitives | the realizer twin of Flutter's `maxExtent - minExtent`; `Pinned` stays the one node every header lowers to, so the web's sticky and Photon's pin are written once each |
| `BoxStyle.Collapsed` | Primitives | beside `Scrolled`: one more diff a box lays over its base; the word is Flutter's (`collapsedHeight`, `CollapseMode`) |
| `CollapseMode { Parallax, Pin, None }` | Primitives | Flutter's enum, in its order; append-only from birth (`EnumValueAbiTests`) |
| `SliverContext(IAppTheme Theme)` | Components | handed beside the constraints to `Layout` and `Build` (decision 7 of the open questions): what a Flutter sliver reads from its `BuildContext` |
| `SliverConstraints.Overlap` | Components | Flutter's `overlap`: here the extent the pinned headers BEFORE the sliver keep over the viewport's start, which is constant per configuration, so it changes no built range. A section header pins at it, under the app bar |
| `SliverGeometry.MaxScrollObstructionExtent` | Components | Flutter's: what a pinned header keeps over the start (`minExtent`); the view adds it to the overlap of the slivers after it. A group reports 0 outward, since its header lets go at its end |
| `SliverGeometry.Inner` | Components | the geometries of the slivers a group lays out. The view's "did a built range move" compares it recursively, because record equality compares a list by reference (measured) |
| `SliverPersistentHeader(VisualNode child, float maxExtent, float? minExtent = null, bool pinned = false)` | Components | Flutter's widget, without its delegate: the delegate exists in Flutter for `build(shrinkOffset)`, which decision 2 replaces with a declared look, and for `minExtent`/`maxExtent`, which become parameters. `minExtent` null = `maxExtent` (a section header that does not collapse) |
| `SliverMainAxisGroup(IReadOnlyList<Sliver> slivers)` | Components | Flutter's, same shape |
| `SliverAppBar(VisualNode? title = null, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null, FlexibleSpaceBar? flexibleSpace = null, float expandedHeight = 0, bool pinned = false, NavigationTheme? style = null)` | Components | Flutter's names and defaults (`pinned: false`); content as nodes from birth and the family's slot as `style` (principle 15) |
| `FlexibleSpaceBar(VisualNode? background = null, CollapseMode collapseMode = CollapseMode.Parallax, float expandedTitleScale = 1.5f)` | Components | Flutter's name and defaults. A sealed class `SliverAppBar` consumes, NOT a node: Flutter's reads `FlexibleSpaceBarSettings` from an inherited widget, and an `InheritedComponent` answers null on the web until #1395. And it takes no `title`: the bar's ONE title is `SliverAppBar.title`, which moves into the toolbar as the bar collapses (decision 6) |
| `NavigationToolbar` (internal) | Components | Flutter's `NavigationToolbar`, the row `AppBar` and `SliverAppBar` share: extracted from `AppBar.Build`, one type per file |
| `AppBar.Scrolled` | Components | **goes**. The bar's box declares `Scrolled = { Background, Elevation }` from its slot, so a bar inside any header follows that header's scroll (#1770). Migration: delete `Scrolled = …`; put the bar in a `Pinned`, or write a `SliverAppBar` |

The slivers and `FlexibleSpaceBar` take no factory, as #2065's take none: they are not nodes, and `UI`'s factories
are the nodes' and components' surface. `new SliverAppBar(…)` in a `CustomScrollView(slivers: […])` reads as #2065's
`new SliverList(…)` does.

**What each sliver's `Layout` answers** (`so` = the constraints' `ScrollOffset`, `rp` = `RemainingPaintExtent`, `rc` =
`RemainingCacheExtent`, `ce` = `CacheExtent`):

| | `ScrollExtent` | `PaintExtent` | built | `MaxScrollObstructionExtent` |
|---|---|---|---|---|
| `SliverPersistentHeader`, pinned | `max` | `min(max(max - so, min), rp)` | always (`[0,0]`) while its parent builds | `min` |
| `SliverPersistentHeader`, not pinned | `max` | `clamp(max - so, 0, rp)` | `[0,0]` when `so - ce < max` and `rc > 0`, else none | 0 |
| `SliverMainAxisGroup` | sum of its slivers' | `clamp(extent - so, 0, rp)` | none when `so - ce ≥ extent` or `rc ≤ 0`; else `[0,0]` with `Inner` | 0 |
| `SliverAppBar` | its header's | its header's | its header's | its header's |

"Always built while its parent builds" is what keeps a far section's header out of the build: the group around it
builds nothing past the cache, and the header in a group in view is built for as long as the group can show it.

### 5. SliverAppBar's tree

With `H = max(expandedHeight, toolbar)`, `toolbar = slot.AppBarHeight ?? 56`, `C = H - toolbar`:

```
Pinned(offset: Overlap) { CollapseExtent = C, ScrolledStyle = none }       ← in a Box(H) when not pinned (decision 1)
└ Box(height H, Background = slot.Background ?? Surface, Collapsed = { Elevation = slot.ScrolledElevation ?? 2 })
  └ Stack
    ├ background, filling            Collapsed = by CollapseMode: Pin → nothing; Parallax → Translate(0, 0.75·C); None → Translate(0, C)
    │                                and Opacity → 0 (the surface shows through once collapsed)
    └ Column(height H)
      ├ Pinned(NavigationToolbar(leading, null title, actions), offset: Overlap)   ← nested: sticks inside the bar
      └ the title, bottom-start, padded as Flutter pads it (start 72 with a leading, else 16; bottom 16),
        Transform = Scale(scale) with FractionalTranslate((scale - 1)/2, -(scale - 1)/2)   ← anchored bottom-start
        Collapsed = { Transform = identity }
```

- **The toolbar stays at the top by GEOMETRY, not by a look**: it is a pinned header nested in the bar, released at the
  bar's end, so as the bar's top goes up by `c` the toolbar is drawn at the viewport's start, and once the bar has
  collapsed it sits in the bar's last `toolbar` points. A translate in the look would have done the same on screen and
  left the toolbar's accessibility frame (and its hit regions on Photon, which come from layout) where it was. Pinned
  in the bar, it is also what makes the scrolling bar right: the toolbar stays while the bar collapses and leaves with
  the bar's bottom, as Flutter's does.
- **One title.** Without a flexible space, the title is the toolbar's, as `AppBar`'s is. With one, it is the flexible
  title, whose bottom-start lands in the toolbar's band when the bar has collapsed (the bar's bottom is then at
  `Overlap + toolbar`), scaled from `expandedTitleScale` to 1. The scale and its compensating fractional translate are
  both linear in the fraction, so the bottom-start corner stays put exactly at every fraction, not only at the ends.
  A bar with nothing to collapse (`C = 0`: no `expandedHeight`, or one at or below the toolbar's) is drawn FULLY
  COLLAPSED, as Flutter draws it (its `FlexibleSpaceBar` takes `clampDouble(1 - (current - min) / delta, 0, 1)`, and
  `clampDouble` answers the maximum for the NaN a zero delta makes): the title is the toolbar's, at scale 1 and as the one
  heading, there is no flexible title region, and the background is left out, since its collapsed opacity is 0 in every mode.
- The background follows Flutter's `_getCollapsePadding`, which positions it at a top of `-(maxExtent - currentExtent)`
  for `pin`, `0` for `none` and minus a quarter of the shrink for `parallax`, while Flutter's bar keeps its top at the
  viewport's start. Here the bar's top moves up by the shrink, so each translation adds the shrink back: `pin` moves
  with the bar and needs none, `none` stays at the viewport's start and is moved down by the whole shrink, and
  `parallax` is moved down by three quarters of it. (Flutter's doc comment on `pin` says it "pins in place"; its code
  scrolls it with the bar, and the code is what is matched.)
- The background's fade is linear over the whole collapse; Flutter fades over the last toolbar's height. Stated as a
  difference in the row; a curve on the blend is the widening that would close it.

### 6. Semantics and accessibility, on both targets

- **The title is one level-1 heading at every fraction**, the screen's name, as `AppBar`'s is (a `MergeSemantics` with `headingLevel: 1` around the title).
  The plausible wrong tree (a toolbar title and a flexible title, each a heading) is what task 7.1 fails on.
- **Reading order is document order**: the bar, then each section's header before its rows. Inside the bar, the
  toolbar (leading, then actions) is read before the flexible space's title when there is one, as Flutter sorts it
  (its `AppBar` gives the toolbar `OrdinalSortKey(0)` and the `flexibleSpace` `OrdinalSortKey(1)`); without a flexible
  space the title is the toolbar's, read between leading and actions, as `AppBar`'s is.
  Photon's paint deferral (decision 3) does not touch the semantics walk; the web's sticky never moved the DOM.
- **A header that leaves the view stays in the tree**, on the web (the DOM keeps it) and on Photon (its node keeps the
  bounds it is drawn at, which `PinSticky` wrote: a reader's rectangle follows the pin and the release because they are
  layout, which is why the toolbar's pin is geometry).
- **A collapsed look is not hidden**: a box faded to 0 by `Collapsed` is still read, as #1770's layers are; the
  wiki says to put the two layers inside one labelled node when both say the same thing. The title is never faded.
- Known and not changed here: Photon's semantics frames ignore a box's `Transform`, so the scaled title reports its
  unscaled rectangle. Pre-existing for every transformed box (#1770's badge too).

### 7. The sample, on both targets

No screen runs on both targets today except through a file compiled twice (`Azulejo.cs`: the dashboard transpiles it
for `/azulejo`, `samples/PhotonDesktop` compiles it with `<Compile Include … Link>`). The new screen follows it:
`samples/DefaultUIDashboard/Screens/FieldGuide.cs`, one component, a `SliverAppBar` over a cover that collapses into a
pinned toolbar (a back button, a search action) and families as `SliverMainAxisGroup`s, each a pinned
`SliverPersistentHeader` and a `SliverList`. The dashboard serves it at `/field-guide` (the e2e page), and the Studio
gallery opens it. A screen of its own rather than a change to `HeaderScreen`, which the header-scrolled e2e reads and
which pins on the page rather than in a `CustomScrollView`.

### 8. The proof

`tasks.md` holds it. The defects of Photon's pin are written as failing tests BEFORE the fix; each A/B names the
plausible wrong fix (the parent's outer box for the release; the keyframe scrub and the scrolled base for the look; two
titles for the heading). Both targets are driven as they are driven: the runtime's vitest with real scroll events and
rectangles, the browser e2e for what only a browser decides (every UNMEASURED CSS claim above), Photon tests that cross
a frame and count the view's builds.

## Slicing

Sized against what was delivered before it (#2065, the sliver protocol, and #1770, the box that follows its header):

| slice | what | points |
|---|---|---|
| **this change** | Photon's pin fixed and released; `CollapseExtent` and `Collapsed` on both targets; the three slivers, `FlexibleSpaceBar` and `SliverAppBar`; `AppBar.Scrolled` gone; the sample on both targets; docs | 13 |
| **floating**, #2158 under #191 | Flutter's `floating`, `Pinned.Float`'s rename and its Photon realization | 5 |
| **snap**, #2159 under #191 | Flutter's `snap`: a floating header completes its reveal or its hiding when the scroll ends | 3 |

The issue's estimate on the board is 8. This change is the issue's "done when" and cannot ship less without leaving one
target or one half of it out: splitting the section header (5) from the collapse (8) is possible, in that order, and
costs a second change and a second review of the same files. Decided: one pull request at 13 (the board says so now), with floating and snap filed as #2158 and #2159, the
floating design below in #2158's body.

### The floating slice, decided here so it starts from a design

- **Flutter's rule**, run by both realizers: with `last` the previous offset and `e` the effective offset,
  `e = clamp(e + (offset - last), 0, offset)` (a scroll toward the start reveals by its distance, a scroll away hides by
  it, and at the top the header is in flow), with the header drawn at `line - min(e, hideable)`, `hideable` being its
  whole extent, or its collapse extent when it is also pinned. The fraction then reads `e` instead of the drawn top.
- **Where the state lives**: on the web in the runtime's listener, per header element (a `WeakMap` beside the pass that
  already runs per frame), written as one property the header's translation reads; on Photon in the header's
  `NodeStates`, advanced ONCE per frame at the offset `ScrollClock.Settle` settles, so a provisional measure that runs
  twice in a frame does not advance it twice. Both are the render tree's state, as Flutter's is.
- **`Pinned.Float`** (fixed chrome that takes no space) is renamed in that slice, since `Floating` beside `Float` would
  be two words for two behaviours; and its Photon realization (today none) lands there.
- **Snap** needs the end of a scroll: `scrollend` on the web (UNMEASURED across the suite's browsers) and the settle of
  Photon's scroll clock.

## Risks / Trade-offs

- **The look can lag the geometry by a frame on the web** under a fast scroll: sticky is moved by the compositor, the
  fraction by the main thread's frame. Flutter has no such gap because it does both on its one thread. The geometry,
  which a reader's eye tracks, is never late; a title scale one frame behind is the cost.
- **A hover on a member `Collapsed` names snaps** (decision 2).
- **The not-pinned header is a pinned one in a box of its exact extent**: correct on both targets by the same rule, and
  surprising to read. Commented where it is built, and tested at offsets past the box.
- **Paint order is per parent on Photon** (decision 3), the web's per stacking context.
- **The background's fade is linear**, Flutter's ends over the last toolbar's height.

## What was measured

- `dotnet run` of a C# record `G(float, float, int, int, IReadOnlyList<G>? Inner = null)`: two records with equal
  values and two inner lists of equal content compare **not equal** (`False`), two without an inner list compare equal
  (`True`). So the view's "did a built range move" cannot be record equality once `Inner` exists; it compares
  recursively (task 3.2).
- A pinned header that is the scroll view's WHOLE content, in chromium and firefox, with a column around it or without
  one: the sticky box is its own containing block, so it has no room to move and goes with the content (a 1000 tall one
  in a view of 400 reads -300 at a scroll of 300; a 200 tall bar in a view of 100 reads -100). The web never pinned it.
  Photon agrees on the position, and the one thing that differed was the fraction: the pin walks what the content
  holds, never the content, so a lone bar published none. A `CustomScrollView` whose one sliver builds a header
  therefore builds it into the sequence's column, as a group holds its own, and a lone header is held by a node on both
  targets. A lone sliver that builds anything else is the view's content as it stands, so a list keeps its one node.
- Nothing else here is a claim about .NET. Every claim about a browser this change relies on was marked UNMEASURED
  where it was made and is now MEASURED by tasks 4.3 and 5.6 in chromium and firefox; the two still marked UNMEASURED
  (scroll-driven animations, `scrollend`) belong to designs this change does not build.

## Decisions taken on the open questions

1. **The estimate.** #1558 is 13; floating is #2158 (5) and snap #2159 (3), User Stories under #191 in 1.0.
2. **`Pinned.Float` on Photon** is a Bug of shipped behaviour, #2161, and so is the paint order, #2160; both are the
   realizers session's, and #2171 fixed the paint order. #2158 renames the member after #2161 realizes it.
3. **Slivers take `new`**: a `Sliver` is a protocol object, not a component, like `NavItem` and `MenuItem`.
4. **`FlexibleSpaceBar` stays a parameter object** until #1395; in preview it widens then.
5. **The collapsed members stay out of the box's transition**, so the look follows the finger.
6. **`AppBar.Scrolled` goes**, under the preview rule, with one Upgrading line under "To 0.3.0-preview.2" (.80 and 0.3.0-preview.1 shipped while this change was open) pointing to
   `BoxStyle.Scrolled`.
7. **A sliver is handed the view's context beside its constraints**: `Layout(SliverConstraints, SliverContext)` and
   `Build(SliverConstraints, SliverContext)`, `SliverContext` a sealed record carrying `IAppTheme Theme` (and the place
   for text direction and text scale later). `SliverAppBar`'s geometry needs the slot's toolbar height
   (`MaterialTheme` sets 64), and a `Sliver` has no `ComponentContext`. The theme is NOT a member of
   `SliverConstraints`: those are per sliver and geometric, computed from each sliver's position, while the theme is
   ambient and the same for all; Flutter keeps the two apart too (its `SliverAppBar` reads `Theme.of(context)` at build
   and bakes the extents into its delegate), and in the record the theme's identity would join its equality.
   `CustomScrollView` keeps the context of its last `Build` for `OnScrolled`. An app's own sliver meets the break; one
   Upgrading line says so.
8. **The title's heading**: since #2157 the heading is a semantics node around ANY title, as `AppBar`'s is: the toolbar sets
   the title as `new MergeSemantics(title, headingLevel: 1)` inside a box that states the title's look (role, type, one
   line), for a `Text`, a row of a glyph and a word or a logo alike, and no `Text` carries the level itself. `SliverAppBar`
   draws that same heading, in the toolbar or in the flexible space's expanded title, never both.
