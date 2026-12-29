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

What the code says today, read on `main` at `5f78ab64f` (0.3.0-preview.2), which holds #1559 and #713:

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
- **A render of the browser is a PASS** (`enterPass` and `exitPass`, `shared/element-roots.ts`). Its end disposes the
  positions that left while the document is still the one before the write, and what has to read the written document
  queues itself with `afterWrite` (`shared/after-write.ts`), as the focus traps and the anchored panels do. The one
  write outside a pass is `AnimatedBuilderState.redraw`, which draws a builder's child on a frame of its own.
- **The frame's time is a `double`** from the shell to the last clock once #2674 lands, as the browser's is.
- **`Rect`** (`src/eQuantic.UI.Primitives/Geometry/Geometry.cs`) is a `float` record struct with a HAND-WRITTEN twin
  (`shared/value-types.ts`), and has no lerp.

## Goals / Non-Goals

**Goals:** a `Hero` node on both targets, with Flutter's knobs (the motion, the path, the shuttle builder, the
placeholder builder); the flight's motion as a role of the theme, published in the design handoff; the flight's rules
and its arithmetic written once; the destination followed while it moves; Reduce Motion; a list-to-detail that flies
in `DefaultUIDashboard` and in `PhotonDesktop`; the parity row SAME.

**Non-Goals:** a router for Photon; a route transition (the pages do not slide or fade, as they do not today); a flight
driven by a gesture (Flutter's `transitionOnUserGestures`, which needs an interactive back gesture neither target
has); moving the readers of the four existing motion roles onto the theme (see Follow-ups).

## Decisions

Edgar settled the contract on 2026-12-14: the flight gets its own motion role in the theme (decision 3), the path is a
parameter, straight by default with the arc as its second value (decision 5), and the shuttle and placeholder builders
land now (decision 7). They are public signatures, and they land before 1.0 so that 1.0 does not ship a `Hero` whose
widening would be a break. He confirmed the arrival-only fade under Reduce Motion (decision 9) and the development
notice for a duplicated tag (decision 2).

### 1. `Hero`, Flutter's name, and its signature

```csharp
public Hero(
    string tag,
    VisualNode child,
    MotionSpec? motion = null,                          // null: the theme's MotionRoles.Flight
    FlightPath? path = null,                            // null: FlightPath.Straight
    Func<HeroShuttle, VisualNode>? shuttle = null,      // null: the arriving Hero's picture (shuttle => shuttle.To)
    Func<HeroPlaceholder, VisualNode>? placeholder = null) // null: the child kept in place, drawn transparent
```

A `SingleChildNode` whose `NodeKind` is `"hero"` (a string, as `Presence`'s `"presence"` is), and a factory of the same
shape in `UI`, whose last parameter is `string? key = null`, as every factory's is. It is layout-transparent like
`Presence`: its child lays out and draws where it stands, and the server lowers it to its child alone, with no wrapper
and no attribute.

- **The name.** `Hero` would exist if the web did not: it is Flutter's, and the vocabulary's names come from Flutter
  when one is missing (`EdgeInsets`, `Positioned`). "Shared element" is Android's and Compose's name for the same idea
  and describes the mechanism rather than the node. No web word is involved; the web's equivalent,
  `view-transition-name`, never reaches C# (principle 5).
- **The tag is a `string`.** Flutter's is any `Object` compared with `==`. Here the tag is compared on two targets,
  one of them after hydration in a browser, and a `string` compares the same everywhere with nothing to transpile. An
  app tags by its own identity: `$"photo-{item.Id}"`.
- **Whose knobs a flight uses.** The ARRIVING Hero's `motion`, `path` and `placeholder`, as Flutter takes the arriving
  Hero's curve and tween for a push. The shuttle is the arriving Hero's builder, else the departed Hero's, else the
  default: Flutter's precedence (`toHero.widget.flightShuttleBuilder ?? fromHero.widget.flightShuttleBuilder ??
  _defaultHeroFlightShuttleBuilder`). The departed Hero's placeholder is never drawn, since its place is already gone.

### 2. A flight is a departure and an arrival of one tag in one commit

**The commit** is the unit both targets already have:
- on Photon, one frame's build;
- on the web, one pass and the write that follows it (a render the page asked for, or a navigation's swap in
  `navigateToPage`), and the redraw of an `AnimatedBuilder`'s child, which writes with no pass.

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
  nothing in production, and the page keeps working while the developer reads it (Edgar's choice). A Hero with no box (an empty rect, as the `AdaptiveNode` arm the browser hides with a media
  query has) is not counted, which is what keeps the template's two-armed shell
  from reporting every screen.
- **A matched Hero inside another matched Hero does not fly on its own**: it is part of its outer Hero's picture.
  Flutter flies both, and the inner one is drawn twice. When only the inner tag matches (a card that is not a Hero on
  the detail page, around a picture that is), the inner one flies.
- **A flight diverted.** When a commit takes away the arriving Hero of a flight in progress and another Hero of the
  same tag arrives, the next flight starts from the box the shuttle is at in that commit, as Flutter's `divert` does
  and as `AnimatedBuilder` starts a new target from where its value is (#1559, decision 4). When none arrives, the
  flight ends at once.
- **A Hero that stays in place while it is the destination of a flight** keeps flying; a later commit that does not
  move its position does not touch the flight.

A known limit, written in the node's documentation: when the list's Hero and the detail's Hero stand at the SAME
position (the same node types at the same indexes all the way up), the engine keeps the position and the Hero does
not fly. A key on either Hero, or on the screen around it, separates them. A list and its detail are rarely shaped
alike, and the alternative, flying a Hero whenever its box moves in a commit, would fly a picture every time a text
above it grows by a line.

### 3. The flight's motion is a role of the theme: `Flight`

**What the tree has.** The motion roles are four statics on `Motion` (`Press`, `State`, `Enter`, `Exit`, in
`src/eQuantic.UI.Primitives/Theme/Tokens.cs`), each a `MotionSpec` on the handoff's ladder of 100, 200 and 300 ms.
`IAppTheme` carries NO motion today: neither `PhotonTheme` nor `MaterialTheme` (the two themes that ship, with the
internal `OverriddenTheme` wrapper) says anything about motion, and the browser receives the roles as constants of the
generated design system (`design-system.generated.ts`, `Motion.press`…). `tokens.json` publishes the four roles under
`motion.roles`, and `HandoffTokenPinTests.Motion` compares each role's milliseconds and settles every leaf of the
section; `HandoffSdkCoverageTests` fails on a public member of `Motion` that `tokens.json` neither publishes nor
exempts.

So "a role in the theme" means two new things, and both are here:
- **The handoff's role**, `Motion.Flight`, a fifth static beside the four, published as `motion.roles.flight` in
  `tokens.json` and in the Foundations page's motion roles (section 06), and pinned by `HandoffTokenPinTests` as the
  other four are. Its doc says what it is for, as theirs do: "A shared element flying between two places (a `Hero`)."
- **The theme's roles**, `MotionRoles IAppTheme.MotionRoles => MotionRoles.Default`, a sealed record on the pattern of
  `SpaceScale` (#2448): never null, each member stating the handoff's value as its default, so a theme that says
  nothing moves as today and a reader needs no fallback. It carries `Flight` alone, because only a `Hero` reads a role
  from the theme in this change, and a member nothing reads would be a setting ignored without a word.
- **`AppThemeExtensions.With` takes `MotionRoles? motion = null`** beside `spacing`, and the record given replaces the
  theme's whole, as a scale does: a caller that changes one role writes `theme.MotionRoles with { Flight = … }`. It is
  here and not left to #2465, because after 1.0 a parameter added to a shipped signature takes that signature away.
- **#2465 brings the other four roles to the same record** (M5 of
  `docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`), with the token by which a
  transition, an animated value and a presence name a role, and a scope for a `Theme` whose roles differ. A member that
  joins the record is no break. `Hero.motion` stays a `MotionSpec?`, as `AnimatedBuilder.motion` is, and no later
  change moves either to another type.

**The name of the role.** The four roles name what is happening, in one word: a press, a state change, an entrance, an
exit. Flutter's code and docs call this one a FLIGHT (`_HeroFlight`, "in-flight", `flightShuttleBuilder`), Material 3
calls the pattern a container transform and Compose a shared element; the word that names what happens, in this
vocabulary's own register, is `Flight`. It would exist if the web did not.

**The name of the slot.** The family slots are named `XTheme` with a property `X` (`ButtonTheme Button`). A property
named `Motion` would hide the static class `Motion` inside every theme: measured with a .NET 10 file app, a theme
declaring `MotionTheme? Motion => …` and reading `Motion.SlowMs` in its body fails with CS1061 ("'MotionTheme' does not
contain a definition for 'SlowMs'"). The record and the property are therefore both `MotionRoles`, the handoff's own
word (`motion.roles`), and C#'s rule for a member named like its type keeps `Motion.SlowMs` and `MotionRoles.…`
resolving: measured with the same app, a theme declaring `MotionRoles MotionRoles => …` compiles, reads
`Motion.SlowMs`, and a theme that does not declare it answers the interface's default.

**The default spec, and where M3 and the handoff disagree.** Material 3's tokens (`md.sys.motion`, read in
`material-web`'s `tokens/versions/v0_192/_md-sys-motion.scss`) and its container transform
(`MaterialContainerTransform.java` in material-components-android, which enters over `motionDurationLong2` and returns
over `motionDurationMedium4`, eased by `motionEasingEmphasizedInterpolator`) give **500 ms** entering, 400 ms
returning, on the emphasized easing, whose CSS token is `cubic-bezier(0.2, 0, 0, 1)`. Compose's
[`MotionTokens.kt`](https://github.com/androidx/androidx/blob/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/MotionTokens.kt)
(token version 41.1.19, read on 2026-12-22) says the same two, `DurationLong2 = 500.0` and `DurationMedium4 = 400.0`.
That cubic is exactly `Curve.Standard`, so the curve agrees. The duration does not: the handoff's ladder stops at
300 ms ("nothing between the rungs"), and 500 ms is not on it.
- **`Motion.Flight` = `new MotionSpec(SlowMs, Curve.Standard)`, 300 ms on the standard curve**, the handoff's ladder.
  The handoff is the authority of the design system it describes (principle 7), its roles are rungs, and the slowest
  rung is the one for a surface travelling the screen. `PhotonTheme` takes it by the record's default.
- **`MaterialTheme.MotionRoles = new() { Flight = new MotionSpec(500, Curve.Standard) }`**, M3's `duration-long2` on
  the emphasized token's cubic, because `MaterialTheme` is Material 3 and answers M3's tokens wherever it answers at
  all. One spec, not two: neither target can tell a return from an arrival (decision 7), so M3's shorter return is not
  taken.

So the disagreement is resolved by the theme, which is what putting the role in the theme is for: the handoff's design
system flies in 300 ms and Material's in 500. Recorded as a handoff decision in `tokens.json`'s note on the role.

**Where it is resolved.** `Hero.motion` is a per-instance override. When it is null, the realizer reads
`MotionRoles.Flight` of the theme in force where the ARRIVING Hero stands. The browser receives
the record through the theme bridge (`ThemeBridge.SerializeJson` and `materializeTheme`), the default through
`interface-defaults.ts` (`VocabularyInterfaceDefaultsTests` holds every default to a twin), and `Motion.flight`
through the generated design system. `OverriddenTheme` forwards the record, or a `MaterialTheme` with a family override
would lose its 500 ms.

### 4. The box over time: `HeroFlight`, a `CurveSimulation` from 0 to 1, and the path

`HeroFlight` (written once, transpiled) holds the box the flight starts from, the path, a `CurveSimulation` from 0 to
1 over the motion, and its start time. Asked at a frame's time with the destination's box AT THAT FRAME, it answers
the in-flight box, `path.At(from, destination, x)`, where `x` is the simulation's value. It is done when the
simulation is, and the frame that draws it done draws the arriving Hero in place and no shuttle.

The destination is read on every frame, as Flutter re-reads `toHeroOrigin` and makes its tween again: the router's
`applyScroll` after a forward navigation, an image above the destination that decodes, or a window resized mid-flight
move the end, and the flight follows instead of landing where the destination was.

`Rect.Lerp(Rect a, Rect b, float t)` is new on `Rect`, the per-type lerp #1559's design left for this slice. Its twin
is hand-written (`value-types.ts`), so it must round EACH operation to a single as RyuJIT does, not compute in double
and round once. Measured with `dotnet fsi` on .NET 10.0.301: for `a = 656.125f`, `b = 1487.5f`, `t = 0.638233662f`,
`a + (b - a) * t` is `1186.7366f`, and the same in double rounded once to a single is `1186.73645f`. That pair is the
conformance scenario.

### 5. The path: `FlightPath`, straight by default, the arc as its second value

```csharp
public sealed class FlightPath
{
    public static readonly FlightPath Straight;   // Rect.Lerp
    public static readonly FlightPath Arc;        // Flutter's MaterialRectArcTween rule
    public FlightPath(Func<Rect, Rect, double, Rect> at);
    public Rect At(Rect begin, Rect end, double t);
}
```

`t` is a `double` at the seam, the number type of everything that hands it one: #1559's `Simulation` answers `X(double)`,
and `HeroShuttle.Progress` is a `double`. A `Rect` is four singles, so a path narrows `t` ONCE, inside, where it meets
the rect (`Rect.Lerp` takes the single), and no caller converts. One narrowing point is also one place for the
per-operation rounding measured above to hold, rather than one per call site.

A type, not a bool and not an enum: Flutter's answer is an object a function hands back (`createRectTween`), and a
third path, the SDK's or an app's, is one more value and not a break. It is client code, transpiled, so a path an app
writes flies in the browser too. `t` is the eased progress, so a path never sees the curve.

It holds a FUNCTION and is not a base to derive from, which is what this design said first. A path is one function of
its ends and a progress, so an app writes `new FlightPath((begin, end, t) => …)` where a subclass would take a class.
And a base whose statics are instances of its own subclasses is an import cycle in the browser: the base's module
imports the subclass's, whose `extends` runs before the base is defined. Measured with the embedded bun on the two
modules alone: `ReferenceError: Cannot access 'Base' before initialization` when the base is the one imported first,
and the bundler's ordering is what hides it. `Simulation` has no such static, so it stays a base.

The name: Flutter's word is a `Tween`, which names the mechanism (in-betweening) and nothing a reader of the node
recognises; the thing the parameter chooses is the PATH the box flies along, which is also Material's word ("arc
path", `PathMotion` in material-components-android). `FlightPath` pairs it with the role.

**`Straight`** is `Rect.Lerp(begin, end, t)`: Flutter's default `RectTween`.

**`Arc`** is Flutter's `MaterialRectArcTween` rule (`material/arc.dart`, read on master on 2026-12-14), written again:
- it picks the diagonal of the box, among top-left/bottom-right and top-right/bottom-left in both orders, whose
  direction has the largest projection on the vector between the two boxes' centres;
- each of that diagonal's two corners travels its own arc (`MaterialPointArcTween`): when the corner moves more than
  2 points on both axes, along the circle through its start and end whose centre lies on the end's row (when it moves
  more vertically) or on the start's column (when it moves more horizontally), at the angle lerped between the start's
  and the end's; otherwise straight;
- the box at `t` is the rectangle the two corners span; `t = 0` and `t = 1` answer the ends exactly.

The arithmetic is double, as Dart's is, and each of the four numbers of the answer is rounded to a single once.
Measured with a .NET 10 file app transcribing that rule: from `(16, 400, 48, 48)` to `(200, 40, 160, 120)` at
`t = 0.5`, `Arc` answers `(150.07317, 273.0322, 126.425446, 57.84789)`, and `Straight` answers `(108, 220, 104, 84)`.
That pair is the path's conformance scenario. Flutter's own `MaterialRectArcTween`, run under `flutter test` on Flutter
3.41.5, answers `(150.07316072298357, 273.03218661807216, 126.42544462332035, 57.847888288278455)`, the same four
singles, and `FlightPathTests` holds the C# to it over seven ways, up, down, along an axis and around a centre.

The choice of the diagonal is one question, not four supports compared: the two directions of a diagonal span the same
box, so what is left is whether it falls as the way between the centres falls. On an axis both are as long, and Flutter
takes the one it lists first, the one that falls.

### 6. The default shuttle: the arriving child's picture, covering the in-flight box

Flutter lays the destination's child out again in the overlay at every in-flight size. That needs the child node in
a second tree, and here a node belongs to one tree (a position, a key, a state; the template's `AppShell` says so where
it builds its screen twice). So the default shuttle is the arriving Hero's own PICTURE, taken once when the flight
starts, as the sortable copy is on both targets (#1537):
- **Photon** paints the arriving Hero's subtree once more into a builder of its own, at rest, outside every clip, with
  nothing that remembers (the copy rule of `RecordCopy`).
- **The web** clones the arriving Hero's element, as `dom/carry.ts`, `lift` clones the carried item. The clone loses
  what its place gave it, so the runtime copies onto the clone's wrapper the custom properties and the inherited text
  properties the Hero computes (read when the Hero mounts and when the theme changes), copies each `<canvas>`'s pixels
  into the clone's, and strips `id` attributes. A video or an embedded frame flies as an empty box (a written limit).

A picture is drawn scaled UNIFORMLY to cover its box, centred, and clipped to it. A picture scaled on each axis apart
would squeeze a wide header into a square thumbnail at the start of the flight; covering it shows what a `Cover` image
in the thumbnail shows, which is the case the node is for. A text Hero whose two boxes differ much in shape is cropped
during the flight; Flutter's re-layout would re-wrap it (a written difference, which a shuttle builder can answer).

**Where the shuttle draws.** Above everything the host draws, as Flutter's flights are at the top of the navigator's
overlay: on Photon, after the page and its overlay layers; on the web, in a layer at the end of the document shown
above every layer the page has, the browser's top layer included. The layer takes no pointer and is hidden from
assistive technology.

### 7. The builders: `HeroShuttle` and `HeroPlaceholder`

```csharp
public readonly record struct HeroShuttle(double Progress, Size Size, VisualNode From, VisualNode To);
public readonly record struct HeroPlaceholder(Size Size, VisualNode Child);
```

**The shuttle builder** (`Func<HeroShuttle, VisualNode>`, Flutter's `flightShuttleBuilder`) is called on every frame
of the flight and its answer is laid out at the in-flight box's size, at the in-flight box, as Flutter's
`Positioned.fromRect` lays its shuttle out. It is handed:
- `Progress`, the eased value the path is evaluated at (0 at the departed box, 1 at the destination), the moving value
  Flutter hands as its `Animation<double>`;
- `Size`, the in-flight box's size at that frame;
- `From` and `To`, the two Heroes' children, each as a node that draws its PICTURE covering the box it is laid out
  in. Pictures and not the children themselves, because a child node belongs to its own tree (decision 6), and
  because the departed child's tree is gone by the time the flight starts. `From` is the departed Hero's last drawing:
  Photon draws it once more from the tree of the frame before, alive until this one ends (decision 8), and the web
  clones the departed element right BEFORE the write that takes it away, and only when a builder of either Hero may ask
  for it: an element out of the document computes no style, so a clone taken after the write has lost the look its
  place gave it.

Each is a `HeroPicture`, a node of the vocabulary that only a flight makes: a leaf that fills the box it is laid out in
and draws the picture over it, scaled uniformly to cover it and clipped to it (decision 6). It holds what the realizer
knows the drawing by as an `object`, as `HeroSide.Position` holds a position, so the vocabulary names no target's
drawing. An app never makes one, so it has no factory, and the list of nodes reached only by `new` names it with that
reason. A `Hero` inside a builder's answer is its child and no more: it stands on no screen, so no flight starts from it
or to it.

The default is `shuttle => shuttle.To`, decision 6's behaviour. A crossfade is a `Stack` of two `Box`es filling it,
`From` under a `BoxStyle.Opacity` of `1 - Progress` and `To` under `Progress`, written by the app.

A builder that throws costs its own drawing and no more, as a component that throws costs its own subtree: the failure
is reported and the flight goes on with the default shuttle.

**No direction.** Flutter hands `HeroFlightDirection.push` or `.pop`. Neither target here can tell them apart in one
way: Photon has no history, a screen switch has no direction, and on the web only the router knows a traversal from a
link. `From`, `To` and `Progress` carry what Flutter's builders use the direction for (which child to show, which way to
fade). A direction can join the record later; the record is only ever made by the SDK, so a new member is not a break
for an app that reads it.

**Rebuilt per frame, as `AnimatedBuilder`'s builder is (#1559).** On Photon the host calls the builder at layout
with the frame's progress, memoized on the progress, and lays its answer out in the flight's own root above the
frame. On the web the flight layer holds the builder's subtree, lowered and reconciled under the layer on each frame
of the `WebFrameTicker`, by the path `animated-builders.ts` takes for its child; a `From` or `To` lowers to a holder the
runtime fills with the clone, covering it. The flight's root is its own tree on both targets: nothing the builder
answers is a node of the page.

**The placeholder builder** (`Func<HeroPlaceholder, VisualNode>`, Flutter's `placeholderBuilder`) is called once, when
the flight starts, with the Hero's size and the PICTURE of its child, and its answer is DRAWN at the arriving Hero's
place until the flight lands. The child stays mounted under it, transparent, with a builder as without one: it keeps its
state, its semantics and its input (opacity 0 on the web, which keeps the accessibility tree and the hit test where
`visibility: hidden` would drop both; on Photon, its paint goes to the picture's builder and not the frame's). With no
builder nothing is drawn there, which reads as an empty box of the Hero's size, Flutter's default `SizedBox`. The
departed Hero's place is already gone, so its placeholder is never drawn.

This design first put the answer in the child's stead, as Flutter does, and handed the builder the child itself. That
unmounts the child for the 300 ms of a flight and mounts another in its place: its components lose their state, its
image loads again, and a control in it loses the focus the navigation has just given it. Flutter avoids that only for
a builder that wraps the child, through a `GlobalKey` that moves its state, and loses it for any other. Here the answer
is a drawing over the place, so no builder can cost the page anything, and a builder that wants the child in it has its
picture.

The answer is a tree of its own, laid out at the Hero's box, taking no pointer and hidden from assistive technology. What
it takes from the page is the look in effect where the Hero STANDS (its ink, its type, its custom properties), as the
Hero's child takes it, and never what the child sets on itself, which only the child's picture wears. Nothing in it
answers a key either: a `Shortcut` an answer holds binds no chord, for the frames of a flight or after them. It
is drawn where the Hero is in the page's own paint order, and not in the flight's layer: a back button the page draws
over a header's picture stays over the placeholder too.
- **On the web** it is an element right after the Hero's own. The reconciler finds the children of an element by their
  index among its nodes, so an element it did not write may not stand among them while it writes: the placeholder steps
  out of the document right before each write (`before-write.ts`) and is back in the microtask after it
  (`after-write.ts`), before the browser paints. A value that moves inside the placeholder writes the placeholder alone,
  and no such step is taken. It is placed absolutely, and such an element is cut by none of the boxes between it and the
  one it is placed against, so a scroller or a box that clips, which the SDK writes with no position, would let it out
  over the page. The nearest one around the Hero is that box for as long as the placeholder stands in it, and is as the
  page wrote it before every write and once the flight lands: the browser then cuts the placeholder as it cuts the Hero,
  round corners included, and it adds nothing to what the page scrolls.
- **On the web** again, what a page's nodes are owed after a write an answer's are owed too, a shuttle's as much as a
  placeholder's: a canvas is painted, a `LayoutBuilder` told its room and a layout of the app's own placed, by the same
  door a render and an animated builder's frame go through (`settle-after-write.ts`, #2751). What a builder answers for
  the room it was told is drawn in the same frame, once: an answer that asks again waits for the next one, so it can
  hold no frame for ever. The pictures are fitted to their rooms after both. A dialog in an answer traps no focus, since
  it stands in an `inert` part of the page.
- **On Photon** its commands stand where the Hero's own stood in the frame (decision 8).

### 8. Each target's half

**Photon.** A `HeroState` on the Hero's position (`eQuantic.UI.Native.Components`, beside a sortable item's lift, since it
keeps what the paint walk had in hand). A `HeroClock` of the host's holds the flights, as its other clocks hold theirs.
- The paint walk draws EVERY Hero where it stands, into the frame's own commands, and records where they begin and end
  and the Hero's window box. The decision cannot be earlier: a Hero in a layer the frame did not show leaves only when
  the frame's tree ends (`BuildOwner.EndFrame`), after everything is drawn.
- The commit is then whole, and `HeroFlights` decides. The place of each Hero a flight goes to is drawn OVER AGAIN in the
  same place of the paint order (`DisplayListBuilder.DrawAgain`): nothing, its placeholder, or its child under a group
  opacity while Reduce Motion fades it in. What the page draws over a Hero is therefore drawn over its placeholder too,
  and a scroller that cuts the Hero cuts it. The walk already recorded the Hero's input regions and semantics, which
  stay.
- What flies is drawn after the page, its layers and the exits in progress. A layer that leaves plays its exit from the
  commands of its last frame, and the Hero that flies out of it is among them, so the exits that start with a flight
  leave out the commands that Hero drew (`PresenceClock.LeaveOut`). The browser holds it transparent in the layer it
  moves to the body for the exit. Either way the picture is on the screen once, in flight.
- `PhotonHost.Unmount` ends the flights with the tree they fly over, since the same host may be drawn again.
- The two pictures are taken when a flight STARTS, with nothing that remembers and outside every clip, by the walk a
  carried item's copy is recorded by. The Hero that left is drawn from the state the last frame drew it with, whose
  layout tree is alive until this frame ends, and only where a builder may show it. A page that holds Heroes and flies
  none records two numbers for each and draws nothing twice.
- A builder's answer is a tree of its own, with a `BuildOwner` of the window's boundary: laid out to fill the box, drawn
  in the theme and the content style in effect where the arriving Hero stands. A component in it keeps its state from one
  frame to the next. A value in it that a transition would glide is at its value at once, since the answer has no clock
  of its own: what moves in a flight is read from its progress.
- A picture drawn at another size is cut at its own clips, scaled with it. `DisplayListBuilder.Replay` moved a baked clip
  by the offset's translation alone, which a flight's scale shows at once and which the leaning copy of a carried item
  had been drawing wrong since #1537.

A live flight keeps the frames coming, as a transition does. Proven through a `PhotonHost` stepped in time
(`RenderFrame(builder, timeMs)`).

**The web.** A `heroes` module in the runtime, the twin of Photon's half:
- the lowering strategy keeps a `HeroState` on the position, holding the element its child lowered to;
- at the end of a pass, before the write, it reads the box of every earlier Hero whose tag ARRIVED in the pass
  (`getBoundingClientRect`, one read pass while the document is still the old one). A pass in which no Hero arrived
  reads nothing, so a page that holds Heroes and is not swapping them pays nothing for them;
- it queues itself with `afterWrite`, where an earlier Hero has departed when its position was disposed or its element
  left the document. Both are known by then, the outgoing page of a navigation with no kept layout included:
  `navigateToPage` disposes that page after its write, in the same task;
- `AnimatedBuilderState.redraw`, which runs no pass, makes the same two calls around its own write, so a Hero a
  builder swaps flies in the browser as it does on Photon, where that swap is part of the frame;
- after the write it reads the arrivals' boxes, asks `HeroFlights`, and flies each flight on the `WebFrameTicker`:
  one read of the destination's box and one write of the flight root's box per frame, and, when the flight's shuttle
  is a developer's builder, the builder's subtree lowered and reconciled under that root (decision 7);
- hydration adopts the server's subtree and starts nothing, since nothing departed;
- a commit is everything written before the browser paints, as Photon's is everything a frame builds. Two trees may write
  in one task, and the first of the writes is the one that finds the page the person sees, so each Hero is read once for a
  commit. A `LayoutBuilder` answers in a write of its own, after the one that gave it a room, so a write that brings one
  with no room yet decides nothing: what left is kept, and read, for the write of its answer. The next frame decides it
  as it stands when no such write comes;
- a layer with a motion stays on the page while it is closed, so the lowering tells what is under one that it is offstage,
  and a `HeroState` there counts as one that left. Photon has nothing of a closed layer, and needs no such mark;
- `getBoundingClientRect` answers a box with every transform already in it, and a copy of an element carries its own. The
  copy is therefore laid out at the size the element was laid out at and given the element's whole transform once, about
  the middle of the box, and the placeholder is placed in the space the Hero is laid out in. The whole transform is
  `translate`, `rotate` and `scale` with `transform`, since the runtime moves a dragged surface by the first of them;
- the copy keeps being the one its positioned children are placed against, when the element was;
- a curve that starts back or overshoots can empty the box on the way: nothing is drawn in it, and no builder is asked;
- what an app writes for a flight (the path, the placeholder, the shuttle) is contained by itself and costs that alone,
  since the frames are what lands a flight and shows its Hero again.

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
  time is not the C# one Photon draws. The flight's endpoint also moves (decision 4), which a view transition fixes
  at capture.

A flight lasts one motion role (300 ms by default) and starts after the commit's heavy work. Its per-frame cost on the
web is one rect read and one transform write per flying Hero, which the proof measures. The compositor path, a Web
Animation on the clone's transform with keyframes sampled from `HeroFlight`, stays possible later without changing
the vocabulary, if the measurement asks for it.

### 9. Reduce Motion: an arrival-only fade

"Reduce Motion replaces movement with crossfade" (`Presence`'s documentation, from the handoff, spec section 06).
Edgar chose the arrival-only half: a matched tag does not move, no shuttle and no placeholder are built, the arriving
Hero fades in at its own box over `Motion.ReducedCrossfadeMs` (120 ms), and nothing is drawn at the departed box.
The setting is read on every frame where each target keeps it: `MotionScope.Reduced` on Photon, from the person's
`SystemSettings` (#499), and `reducedMotion()` in the browser, the one reader of the media query.

Turned on mid-flight, the shuttle is gone from the next frame, the placeholder gives way to the child, and the
arriving Hero finishes the fade.

### 10. The parity row and its pin

`Hero` / shared element: **SAME**. The text: "`Hero(tag, child, motion, path, shuttle, placeholder)`: Flutter's node
and its knobs: the curve as the theme's `Flight` motion role, `createRectTween` as a `FlightPath` (`Straight`, or `Arc`
on `MaterialRectArcTween`'s rule), `flightShuttleBuilder` and `placeholderBuilder`. The arriving child flies from the
departed box to its own, above the page, following the destination as it moves; a duplicated tag is said and does not
fly; a tag on one side is drawn in place. Wider in one place: a Hero flies at any commit that swaps it, a page
navigation or a build that switches screens, because Photon has no navigator. Narrower in two: the children reach the
shuttle as pictures, and the shuttle is handed no direction." The row's probe in `FlutterParityPinTests` moves from the
absence of `Hero` to its presence in the public surface.

## Risks / Trade-offs

- **A write outside a pass is a flight that never starts.** One exists today, `AnimatedBuilderState.redraw`, and a
  runtime spec reads the sources for a call of the reconciler outside `renderer.ts` and `animated-builders.ts`, so a
  new writer fails it by name.
- **The read before the write** costs one `getBoundingClientRect` for each earlier Hero of a tag that arrived, which is
  one or two for a list that opens its detail. Measured in the proof on the gallery sample.
- **The clone is not the element.** Styles inherited from a subtree theme, a canvas, a video: the copied properties
  and pixels cover the first two, and the third is a written limit.
- **Two pictures on Photon** for the length of a flight: the arriving Hero's child, and the departed Hero's where a
  shuttle builder may show it. A Hero that does not fly keeps none.
- **A developer's shuttle builder rebuilds a subtree every frame** on the web, as `AnimatedBuilder` does; the node's
  documentation says to keep it to the drawing that reads the progress, and the proof measures the gallery's.
- **The arc's trigonometry** is .NET's `Math` on one side and the browser's on the other, which may differ in a
  double's last place. Each answer is rounded to a single, which absorbs such a difference in every case the
  conformance suite tries; a case it does not absorb is a finding, never a tolerance.
- **`MaterialTheme`'s 500 ms is off the handoff's ladder** on purpose (decision 3), and `HandoffSdkCoverageTests`
  does not read themes, so no exemption is needed; `tokens.json`'s note on the role says so.
- **The same position on both sides** keeps a Hero from flying (decision 2's limit). A key fixes it, and the node's
  documentation says so.

## Answered

Edgar's answers of 2026-12-14, recorded where they decide:
1. The flight's motion: its own role in the theme. Decision 3 (`Motion.Flight`, `MotionRoles.Flight`).
2. The path: a parameter, straight by default, the arc second. Decision 5 (`FlightPath`).
3. The shuttle and placeholder builders: both now. Decision 7.
4. Reduce Motion: an arrival-only fade. Decision 9.
5. A duplicated tag: a development notice, and no flight for that tag. Decision 2.

No question is open for Edgar.

## Follow-ups

- **The four existing roles on the theme are #2465**, a sub-issue of #1040, which adds each to `MotionRoles` as its
  readers move (decision 3). It moves the timing of every component under a theme that states them, which needs its
  own proof and its own captures.
- **The transcription of the arc** is checked against Flutter's own numbers before its pin is written (decision 5).
