## Prior art

`docs/FLUTTER-PARITY.md`, section 4 (Animation), row `Hero` / shared element: **GAP**. `docs/PRIOR-ART.md`,
"Animation and the frame", lists the sources below.

### Flutter

Read in [`heroes.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/heroes.dart)
(master, read on 2026-12-14) and the guide [Hero animations](https://docs.flutter.dev/ui/animations/hero-animations).
The question touches all three of Flutter's trees, and the answer is different in each:

- **Widget tree.** `Hero(tag:, child:, createRectTween:, flightShuttleBuilder:, placeholderBuilder:,
  transitionOnUserGestures:, curve: Curves.fastOutSlowIn, reverseCurve:)` is a widget that only carries its tag and
  child. `HeroMode(enabled: false)` turns the Heroes of a subtree off.
- **Element tree.** The matching. `HeroController` is a `NavigatorObserver`: on `didPush`/`didPop`/`didReplace` it waits
  for the frame after the new route is laid out (`addPostFrameCallback`), then walks the ELEMENTS of the leaving route
  and of the arriving route (`Hero._allHeroesFor`) and pairs them by tag. Two Heroes with one tag in one route throw
  "There are multiple heroes that share the same tag within a subtree", an `assert`, so in debug only. The walk does
  not stop at a Hero, so a Hero inside a Hero is collected too, and a nested `Navigator`'s Heroes count only when they
  are in its current `PageRoute`. A tag on one side only does not fly (`toHero.endFlight()`: shown in place).
- **Render tree.** The boxes. `_boundingBoxFor` maps each Hero's `RenderBox` into its route's coordinate space. While
  flying, the shuttle is `Positioned.fromRect(rect: heroRectTween.evaluate(animation), child: IgnorePointer(...))` in
  an `OverlayEntry` of the navigator's `Overlay`: it is laid out at the in-flight size on every frame and takes no
  input. On every tick the flight reads the destination's origin again and moves the tween's end there, which is how
  a scroll or a layout change during the flight is followed (`_HeroFlight._handleAnimationUpdate`, `toHeroOrigin`).

And the behaviour around them:
- **The shuttle** is, by default, the DESTINATION Hero's child (`_defaultHeroFlightShuttleBuilder` returns
  `toHero.child`), for a push and for a pop alike. Both Heroes are hidden while it flies: the source becomes a
  `SizedBox` of its size, the destination stays laid out but `Offstage`.
- **The motion** is the route's own animation (`toRoute.animation` for a push, `fromRoute.animation` for a pop),
  curved by the Hero's `curve`. A `MaterialApp` gives its controller `MaterialRectArcTween`, so a Material Hero moves
  on an arc; without it the tween is a straight `RectTween`.
- **A navigation during a flight** diverts it (`_HeroFlight.divert`): the next flight starts from where the shuttle is.
- **What it costs its users.** Heroes fly only at a `Navigator` route change between `PageRoute`s: a screen that
  switches its content by `setState` gets no flight, and people reach for third-party packages or write the overlay
  themselves. The docs warn that a Hero subtree reading an `InheritedWidget` (`Theme`, `MediaQuery`) may jump at the
  start or end of the flight, because the shuttle is built in the overlay's context, not the destination's.

### .NET MAUI

MAUI has no shared element transition. Its animation API is the view extensions (`TranslateTo`, `ScaleTo`,
`LayoutTo`, `FadeTo`; [Basic animation](https://learn.microsoft.com/dotnet/maui/user-interface/animation/basic)),
which animate one view in place. What people do:
- Hand-write the flight: overlay a copy of the picture on the new page, `LayoutTo` it from the old bounds to the new
  ones, then hide it. Measuring both bounds and keeping both pages alive is the developer's problem.
- In the Xamarin.Forms years, the community plugin
  [Xamarin.Plugin.SharedTransitions](https://github.com/GiampaoloGabba/Xamarin.Plugin.SharedTransitions) mapped a name
  set on each element (an attached property) to each platform's own shared element transition: Android's
  `transitionName`, and a custom `UIViewControllerAnimatedTransitioning` on iOS. It needed its own `NavigationPage`
  subclass, two platform implementations, and it worked only at a page push. No maintained MAUI port of it is known
  to this design (not verified beyond its README).

### Blazor and the browser

Blazor has nothing of its own: a render replaces the DOM, and an app that wants a shared element reaches for the
browser's [View Transitions API](https://developer.mozilla.org/docs/Web/API/View_Transition_API) through JS interop:
`document.startViewTransition(update)` captures the old state, runs `update`, captures the new one, and morphs every
element whose CSS `view-transition-name` is shared between the two, on the compositor, over pseudo-elements
(`::view-transition-group(name)` moves and sizes, `::view-transition-old/new` crossfade the two pictures).

Measured, not remembered:
- **Support for same-document transitions**, read from MDN's browser-compat-data (`api/Document.json`,
  `startViewTransition`, main branch, 2026-12-14): Chrome 111, Edge 111 (mirrors Chrome), Firefox 144, Safari 18,
  iOS Safari 18 (mirrors Safari). Where it is missing, the fallback is to run `update` with no transition, which is
  what a Blazor app does.
- **The rules that bite**, read in the [CSS View Transitions Level 1](https://drafts.csswg.org/css-view-transitions-1/)
  draft:
  - the old state is captured BEFORE `update` runs, so the caller must know that a transition is wanted before the
    DOM changes;
  - a `view-transition-name` repeated in one state skips the whole transition ("duplicate `view-transition-name`
    values");
  - while the transition runs, "all pointer hit testing must target its document element", so the page takes no
    pointer for the length of the flight.

### What this design does differently

- **It flies at any commit that swaps a Hero, not only at a route change.** Flutter's trigger is its `Navigator`.
  Photon has no navigator: `PhotonHost.NavigationRequested` hands a link's destination to the shell, "the native
  router's future home", and every Photon sample and the `equantic-native` template switch screens by state
  (`AppShell.Go`, `StudioShell.Navigate`). On the web a page swap is itself a reconcile of the root. So the one
  definition both targets share is the commit, and it also gives the web's in-page screen switches the flight Flutter
  denies a `setState`. This is the rule SwiftUI's `matchedGeometryEffect` and Compose's shared elements chose.
- **The matching is Flutter's**, in the element tree: positions, which both targets now have
  (`docs/ELEMENT-TREE-PLAN.md`; the runtime's `node-states.ts` is the twin of Photon's `NodeStates`).
- **The rules and the box over time are written once in C#** and transpiled, where Flutter, Blazor and MAUI each
  have one platform. The browser and Photon fly the same rect at the same time, and the conformance suite holds it.
- **A duplicate tag is said in development, through `DevelopmentNotices`**, and costs only that tag's flight. A View
  Transition loses every flight on the page for it.

## Context

What the code says today, measured in this tree (`47ebd34c4`) and in #1559's (`equantic-ui-animated-value`):

- **The web's navigation** (`navigateToPage`, `src/eQuantic.UI.Sdk/Resources/boot.ts`) loads the next page's bundle
  and its server state while the outgoing page stays on screen. Then it swaps in one synchronous step: either
  `LayoutHost.show(instance)`, where the layout keeps its instance and only the slot changes (#1129), or
  `next.mountReconcile(root, previousTree)` followed by `previous.disposeQuietly()`. The two pages are never shown
  together, and nothing holds the old one after the swap. There is no transition hook.
- **The router scrolls AFTER the swap** (`Router.activate`: `onNavigate`, then `applyScroll`). A box measured right
  after the swap is not where the reader will see it.
- **Photon has no router.** A screen switch is a build that replaces a subtree.
- **Both targets keep state on POSITIONS** and release it when the position leaves the tree: Photon's `NodeStates`
  and the runtime's `nodeStateFor`/`findNodeState`, whose `dispose` the engine calls on unmount.
- **Photon already replays a departed subtree.** `PresenceClock` snapshots each live `Presence`'s draw commands every
  frame and replays the last one as its exit after the position leaves. A sortable item's copy (#1537,
  `EmitVisitor.Sorting.cs`) is the item painted once more into a builder of its own and drawn over the frame, outside
  every clip, taking no input. On the web the same copy is a clone (`dom/carry.ts`, `lift`).
- **The web mounts every arm of an `AdaptiveNode`** and lets a media query hide the arms that do not fit. The
  `equantic-native` template builds its screen inside both arms. A Hero in such a screen is in the document twice, and
  the hidden one has no box.
- **#1559 gives the clock**: `CurveSimulation`, a `MotionSpec`'s duration on a `Curve`, evaluated by the transpiled
  `CurveEvaluator` on both targets; the web's `WebFrameTicker`, which `animated-builders.ts` subscribes to; and Photon's
  `PhotonFrameTicker`. #1559's design said this slice "runs a `CurveSimulation` from 0 to 1 over a route change and
  lerps a Hero's rect from it". That holds with two corrections: it is a COMMIT, not a route change (above), and the
  lerp's END is not fixed at the start: it is the destination's box read on every frame, as Flutter's is.
- **`Rect`** (`src/eQuantic.UI.Primitives/Geometry/Geometry.cs`) is a `float` record struct with a HAND-WRITTEN twin
  (`shared/value-types.ts`), and has no lerp.

## Goals / Non-Goals

**Goals:** a `Hero` node on both targets; the flight's rules written once; the destination followed while it moves;
Reduce Motion; a list-to-detail that flies in `DefaultUIDashboard` and in `PhotonDesktop`; the parity row SAME.

**Non-Goals:** a router for Photon; a route transition (the pages do not slide or fade, as they do not today); a
flight builder or a placeholder builder (open question 3); an arc (open question 2); a flight driven by a gesture
(Flutter's `transitionOnUserGestures`, which needs an interactive back gesture neither target has).

## Decisions

### 1. `Hero(string tag, VisualNode child, MotionSpec? motion = null)`, Flutter's name

A `SingleChildNode`, `NodeKind` `"hero"`, and a factory of the same shape in `UI`. It is layout-transparent like
`Presence`: its child lays out and draws where it stands, and the server lowers it to its child alone, with no wrapper
and no attribute.

- **The name.** `Hero` would exist if the web did not: it is Flutter's, and the vocabulary's names come from Flutter
  when one is missing (`EdgeInsets`, `Positioned`). "Shared element" is Android's and Compose's name for the same idea
  and describes the mechanism rather than the node. No web word is involved; the web's equivalent,
  `view-transition-name`, never reaches C# (principle 5).
- **The tag is a `string`.** Flutter's is any `Object` compared with `==`. Here the tag is compared on two targets,
  one of them after hydration in a browser, and a `string` compares the same everywhere with nothing to transpile. An
  app tags by its own identity: `$"photo-{item.Id}"`.
- **`motion` is the arriving Hero's**, as Flutter takes the arriving route's animation and the Hero's curve for a
  push. `null` means `Motion.Enter` (300 ms, decelerate): the design handoff names motion by ROLE and never by
  milliseconds (`docs/design/tokens.json`, `motion.api`), its roles are press, state, enter and exit, and a flight is a
  thing arriving at its place. Flutter's `fastOutSlowIn` is an in-out curve; whether the handoff wants a role of its
  own for a flight is open question 1.

### 2. A flight is a departure and an arrival of one tag in one commit

**The commit** is the unit both targets already have:
- on Photon, one frame's build;
- on the web, one reconcile the runtime runs: the render flush (`scheduleRenderFlush`), a navigation's swap in
  `navigateToPage`, and the per-node commits that lower a subtree again (`animated-builders`, `layout-builders`).

**The identity** is the POSITION: a Hero whose position stays is the same Hero, wherever its box goes, and does not
fly. A Hero whose position leaves the tree DEPARTS; one whose position is new ARRIVES. Within one commit, a tag with
one departure and one arrival flies from the departed box to the arriving Hero.

The rules, written once in `HeroFlights` (`eQuantic.UI.Primitives/Motion`, client code, `[TwinIsTranspiled]`), which
each target hands the commit's departures (tag, box, whether it was inside another Hero) and arrivals (tag, box, the
Hero it is inside, if any) and asks which flights start:
- **A tag on one side only does not fly.** An arrival with no departure is drawn in place at once; a departure with
  no arrival is gone, as it is today. This is Flutter's `endFlight` for the arrival.
- **A tag with two Heroes that have a box on one side does not fly**, and in development `DevelopmentNotices` says so,
  naming the tag and which side held it twice. Flutter asserts in debug; this reports in development and costs
  nothing in production. A Hero with no box (an empty rect, as the `AdaptiveNode` arm the browser hides with a media
  query has) is not counted, which is what keeps the template's two-armed shell
  from reporting every screen.
- **A matched Hero inside another matched Hero does not fly on its own**: it is part of its outer Hero's picture.
  Flutter flies both, and the inner one is drawn twice. When only the inner tag matches (a card that is not a Hero on
  the detail page, around a picture that is), the inner one flies.
- **A flight diverted.** When a commit takes away the arriving Hero of a flight in progress and another Hero of the
  same tag arrives, the next flight starts from the box the picture is at in that commit, as Flutter's `divert` does
  and as `AnimatedBuilder` starts a new target from where its value is (#1559, decision 4). When none arrives, the
  flight ends at once.
- **A Hero that stays in place while it is the destination of a flight** keeps flying; a later commit that does not
  move its position does not touch the flight.

A known limit, written in the node's documentation: when the list's Hero and the detail's Hero stand at the SAME
position (the same node types at the same indexes all the way up), the engine keeps the position and the Hero does
not fly. A key on either Hero, or on the screen around it, separates them. A list and its detail are rarely shaped
alike, and the alternative, flying a Hero whenever its box moves in a commit, would fly a picture every time a text
above it grows by a line.

### 3. The box over time: `HeroFlight`, a `CurveSimulation` from 0 to 1 and `Rect.Lerp`

`HeroFlight` (written once, transpiled) holds the box the flight starts from, a `CurveSimulation` from 0 to 1 over
the motion, and its start time. Asked at a frame's time with the destination's box AT THAT FRAME, it answers the
in-flight box: `Rect.Lerp(from, destination, x)`, where `x` is the simulation's value. It is done when the
simulation is, and the frame that draws it done draws the arriving Hero in place and no picture.

The destination is read on every frame, as Flutter re-reads `toHeroOrigin`: the router's `applyScroll` after a forward
navigation, an image above the destination that decodes, or a window resized mid-flight move the end, and the flight
follows instead of landing where the destination was.

`Rect.Lerp(Rect a, Rect b, float t)` is new on `Rect`, the per-type lerp #1559's design left for this slice. Its twin
is hand-written (`value-types.ts`), so it must round EACH operation to a single as RyuJIT does, not compute in double
and round once. Measured with `dotnet fsi` on .NET 10.0.301: for `a = 656.125f`, `b = 1487.5f`, `t = 0.638233662f`,
`a + (b - a) * t` is `1186.7366f`, and the same in double rounded once to a single is `1186.73645f`. That pair is the
conformance scenario.

Straight, not on an arc. Flutter's straight `RectTween` is its default, and the arc is Material's
(`MaterialRectArcTween`, given by `MaterialApp`). Whether this design system wants an arc is open question 2.

### 4. What flies: the arriving child's picture, covering the in-flight box

Flutter lays the destination's child out again in the overlay at every in-flight size. That needs the child node in
a second tree, and here a node belongs to one tree (a position, a key, a state; the template's `AppShell` says so where
it builds its screen twice). So the picture is the arriving Hero's own drawing, taken once when the flight starts, as
the sortable copy is on both targets (#1537):
- **Photon** paints the arriving Hero's subtree once more into a builder of its own, at rest, outside every clip, with
  nothing that remembers (the copy rule of `RecordCopy`), and draws that picture over the frame.
- **The web** clones the arriving Hero's element into a layer of its own, as `dom/carry.ts`, `lift` clones the carried item.
  The clone loses what its place gave it, so the runtime copies onto the clone's wrapper the custom properties and the
  inherited text properties the destination computes, copies each `<canvas>`'s pixels into the clone's, and strips
  `id` attributes. A video or an embedded frame flies as an empty box (a written limit).

The picture is drawn scaled UNIFORMLY to cover the in-flight box, centred, and clipped to it. A picture scaled on
each axis apart would squeeze a wide header into a square thumbnail at the start of the flight; covering it shows
what a `Cover` image in the thumbnail shows, which is the case the node is for. A text Hero whose two boxes differ
much in shape is cropped during the flight; Flutter's re-layout would re-wrap it (a written difference).

**Where it draws.** Above everything the host draws, as Flutter's flights are at the top of the navigator's overlay:
on Photon, after the page and its overlay layers; on the web, in a layer at the end of the document shown above
every layer the page has, the browser's top layer included. The layer takes no pointer and is hidden from assistive
technology.

**The arriving Hero during the flight** keeps its box, its semantics and its input, and draws nothing at its place
(opacity 0 on the web, which keeps the accessibility tree and the hit test, where `visibility: hidden` would drop
both; on Photon, its paint goes to the picture's builder and not the frame's). The departed Hero is already gone.

### 5. Each target's half

**Photon.** A `HeroState` on the Hero's position. The paint walk records each live Hero's window box every frame, so a
departure carries the box its Hero was last drawn at, and `HeroFlights` runs after the frame's build with the
departures the engine's disposals reported and the arrivals the walk measured. A live flight keeps the frames
coming, as a transition does. Proven through a `PhotonHost` stepped in time (`RenderFrame(builder, timeMs)`).

**The web.** A `heroes` module in the runtime, the twin of Photon's half:
- the lowering strategy keeps a `HeroState` on the position, holding the element its child lowered to;
- before a commit, when any Hero is mounted, it reads every mounted Hero's box (`getBoundingClientRect`, one read
  pass before any write, so no layout is forced between writes);
- the state's `dispose` reports a departure with the box read before the commit;
- after the commit it reads the arrivals' boxes, asks `HeroFlights`, and flies each flight on the `WebFrameTicker`:
  one read of the destination's box and one write of the clone's transform and clip per frame;
- hydration adopts the server's subtree and starts nothing, since nothing departed.

#### Why the runtime's frame ticker, and not View Transitions

#713 keeps a loop on CSS keyframes, on the compositor, because "no builder reads the value". A Hero's value is read
by no builder either, so the question was weighed again, and View Transitions lose on four counts:
- **Order.** A view transition captures the old state BEFORE the DOM changes, so the runtime would have to call
  `startViewTransition` before a commit it cannot yet know will swap a Hero. Wrapping every commit while a Hero is
  mounted would hold every render for a frame, which undoes "a render runs in the task that asked" (#2284,
  `render-scheduler.ts`).
- **Input.** During a view transition the page takes no pointer (the draft's hit-testing rule, quoted above). The
  runtime's layer takes none, and the page under it keeps its input.
- **One flight per tag.** A duplicated name skips every flight of the transition; here it costs one tag.
- **One box on both targets.** The pseudo-elements interpolate in the browser's own terms, and the box at a given
  time is not the C# one Photon draws. The flight's endpoint also moves (decision 3), which a view transition fixes
  at capture.

A flight lasts one motion role (300 ms by default) and starts after the commit's heavy work. Its per-frame cost on the
web is one rect read and one transform write per flying Hero, which the proof measures. The compositor path, a Web
Animation on the clone's transform with keyframes sampled from `HeroFlight`, stays possible later without changing
the vocabulary, if the measurement asks for it.

### 6. Reduce Motion: the handoff's crossfade, without movement

"Reduce Motion replaces movement with crossfade" (`Presence`'s documentation, from the handoff, spec section 06). A
matched tag does not move: the arriving Hero fades in at its own box over `Motion.ReducedCrossfadeMs` (120 ms), and
nothing is drawn at the departed box. Turned on mid-flight, the picture is gone from the next frame and the arriving
Hero finishes the fade. The departing half of a crossfade is not drawn, because the web does not keep the departed
element's picture (open question 4).

### 7. The parity row and its pin

`Hero` / shared element: **SAME**. The text: "`Hero(tag, child, motion)`: Flutter's node, its tag, and its flight of
the arriving child from the departed box to its own, above the page, following the destination as it moves, with a
duplicated tag refused and a tag on one side drawn in place. Wider in one place: a Hero flies at any commit that swaps
it, a page navigation or a build that switches screens, because Photon has no navigator. Narrower in two: the flying
child is its picture covering the box rather than a layout at every size, and the path is straight." The row's probe
in `FlutterParityPinTests` moves from the absence of `Hero` to its presence in the public surface.

## Risks / Trade-offs

- **A commit seam missed on the web** is a flight that never starts. Every reconcile entry the runtime has is listed
  in decision 2, and a runtime spec enumerates them; a new one added later without the seam is the risk, and the
  spec's enumeration is what catches it.
- **The pre-commit read** costs one `getBoundingClientRect` per mounted Hero per commit. A long, virtualized list
  mounts tens, not thousands. Measured in the proof on the gallery sample.
- **The clone is not the element.** Styles inherited from a subtree theme, a canvas, a video: the copied properties
  and pixels cover the first two, and the third is a written limit.
- **Two pictures on Photon** for the length of a flight: the copy's builder, as a sortable item's.
- **The same position on both sides** keeps a Hero from flying (decision 2's limit). A key fixes it, and the node's
  documentation says so.

## Open Questions

For Edgar. Two of them decide the CONTRACT and three decide behaviour, and the difference sets when each can be
answered. From 1.0 a member leaves only in a major (CLAUDE.md, "At 1.0 the rule inverts"), and a constructor parameter
added later is a `*REMOVED*` line for the signature it replaces, which waits for 2.0, the argument #2122 made for the
factories' knobs. So whatever `Hero` may take later is a parameter of 1.0's `Hero`, defaulted, even where its first
implementation is the minimal one. Questions 2 and 3 are of that kind and are answered before the code. Questions 1, 4
and 5 change what the node does, not its signature, and a minor can change them.
1. **The flight's motion role** (behaviour: `motion:` is already a parameter). `null` means `Motion.Enter` (300 ms, decelerate). Flutter's default curve is in-out
   (`fastOutSlowIn`), and Material 3 uses an emphasized curve for shared elements. Does the handoff want a role of its
   own for a flight (`docs/design/tokens.json`, `motion.roles`)? A new role is a handoff change (principle 7), so this
   change does not add one.
2. **Straight or on an arc** (contract). Flutter's default path is straight and Material's is an arc (`MaterialRectArcTween`).
   An arc can be added later as a property of the node without a break.
3. **A flight builder and a placeholder** (contract). Flutter's `flightShuttleBuilder` and `placeholderBuilder` are not taken.
   A builder handed the flight's progress would rebuild a subtree every frame, which `AnimatedBuilder` already does on
   both targets, so it can be added as an optional parameter later. Principle 15 asks this of a ready-made component;
   `Hero` is a vocabulary block. Is that line where Edgar wants it?
4. **The departing half of the crossfade under Reduce Motion** (behaviour). Photon could replay the departed Hero's last paint as
   `PresenceClock` does; the web would have to clone the departed element after its removal (it is still in memory).
   Worth it, or is the arriving fade enough?
5. **The duplicate tag in development** (behaviour): a `DevelopmentNotices` notice (this design), or an exception, as Flutter's
   debug `assert` is? The notice keeps the page working while the developer reads it.
