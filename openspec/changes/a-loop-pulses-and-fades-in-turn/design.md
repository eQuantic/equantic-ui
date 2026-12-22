## Context

`LoopMotion` wraps one child and moves it for as long as it is on screen. It was built for the shimmer and the
indeterminate bar, so its one effect, `SlideX`, translates the child by fractions of its own width. Photon resolves the
offset from the frame clock in `EmitVisitor.ResolveLoopOffset` (linear, `TimeMs % DurationMs`). The web lowers it to a
`div` carrying the generated `eq-slide-x` keyframes, with the endpoints in custom properties, and a
`prefers-reduced-motion` rule in the generated stylesheet stops it. A live dot's pulse and a typing indicator need a
scale, an opacity, a curve, a back and forth, and siblings that run in turn.

## Prior art

**Flutter.** A loop is an `AnimationController` the widget creates in `initState`, starts with `repeat()` or
`repeat(reverse: true)` and disposes in `dispose`. `ScaleTransition` and `FadeTransition` read it, and a
`CurvedAnimation` bends it. Siblings run in turn on one controller through `Interval(begin, end)`, which squeezes each
child's motion into a window of the period (`animation_controller.dart`, `transitions.dart`, `curves.dart`). The cost is
the controller: a `TickerProviderStateMixin`, a dispose that leaks when forgotten, and a stateful widget for a dot that
pulses. The parity table already records why this SDK has no controller (`AnimationController` + `TickerProvider`,
DIFFERENT).

**.NET MAUI.** `VisualElement.ScaleTo` and `FadeTo` are imperative tasks on a view. A loop is an `Animation` with child
animations, each given a begin and a finish ratio of the parent's period, which is `Interval` again, committed with
`repeat: () => true` (`Animation.cs`). It runs on the UI thread's ticker, and an app that leaves the page has to call
`AbortAnimation` or the loop runs on.

**Blazor.** Nothing of its own. A component writes CSS keyframes in its scoped stylesheet, staggers siblings with
`animation-delay`, and leaves Reduce Motion to a media query the developer remembers to write.

**What this design takes and leaves.** It takes Flutter's two transitions as effects of the node that already loops,
and keeps the vocabulary's shape: a loop is a function of time, with no controller to create or dispose. For the
stagger it takes Blazor's phase over Flutter's and MAUI's interval. An interval squeezes each child into a window, so
a child is still for the rest of the period. A typing indicator's dots all move all the time, each a third of a period
behind the one before, which a phase says in one number, and which CSS says natively as a negative delay. A window, if a
later need asks for one, is a curve that holds still at its ends.

## Decisions

### 1. Two effects, combined by composition

`LoopEffect` gains `Scale` and `Fade`. A pulse is a ring that grows and fades at once: a `Scale` loop inside a `Fade`
loop with the same period and curve. A combined member (`Pulse`) would be the first of a product of every effect with
every other. Two wrappers are how the vocabulary composes every other capability, and each target already composes a
transform with a group opacity (Photon's `Presence` does both).

The enum is a vocabulary enum, so C# bakes its values into the consuming assembly: `SlideX` keeps 0, and the two are
appended (`EnumValueAbiTests`).

### 2. The loop's knobs: unit, curve, direction, phase

- `from` and `to` carry the effect's own unit: a fraction of the node's width for `SlideX` (CSS `translateX(%)` has the
  same base), a factor for `Scale`, an opacity for `Fade`. `FromX`/`ToX` named one effect's unit, and go.
- `curve:` is a `Curve`, linear when null, which is what every loop moves on today. A pulse eases out.
- `repeat:` is #1559's `AnimationRepeat`. `Restart` starts each period again, `Reverse` goes back and forth, and `None`
  is refused when the node is made.
- `phase:` is a fraction of the period, at least 0 and below 1, that the loop is ahead by. A phase outside that range is
  refused.
- `hideAtRest:` joins the constructor, so the factory mirrors the constructor parameter for parameter.

### 3. Photon runs the loop on #1559's simulation

A loop is a `CurveSimulation(from, to, DurationMs, curve, repeat)` read at the frame's time plus `phase × DurationMs`,
which is exactly the value an `AnimatedBuilder` would hand its builder for the same motion. `ResolveLoopOffset`'s own
arithmetic goes, so there is one formula for a value that moves, and the conformance suite already holds it equal in
.NET and in the browser. The effect then applies the value:

- `SlideX` translates by `value × width`, as today;
- `Scale` scales by `value` about the node's centre;
- `Fade` paints the subtree inside a group-opacity layer of `value`, as `Presence` does.

A frame with a loop on screen keeps `MotionScope.Active`, as `SlideX` does now.

The display list moves a box's edges to whole device pixels (#1344), and it did so under the loop's scale too, so a
pulsing dot grew in jumps of a pixel, was oval by one and left its centre by up to half of one, where a browser scales it
smoothly. Measured on Chrome 159 at one device pixel a CSS pixel: a 20 px circle at 50.5 px is painted from 51 to 71, and
under `scale(1.125)`, animated or not, it is 22.5 px wide about 61. The box lands on its pixels first and the transform
moves what landed. `DisplayListBuilder.PushPaintTransform` says that: the edges under it land where they would without
it, and a transform pushed inside it still places what it moves. A loop's scale uses it. A slide stays a place, as it was.
The scale is about the centre of the box where it landed, not where it was laid out: Chrome keeps a circle laid out at
160.5 px centred on 171.00 at a scale of 2.6, and about 170.5 the ring left the dot inside it by 0.8 px.

Painting every round box where it is, and never on whole pixels, was tried and undone: it kept a pulsing dot round, and it
softened every still circle on Photon, a switch's thumb and a badge's dot among them, where the browser keeps them on
their pixels. Eleven golden images moved, which is how it showed.

### 4. The web keeps the browser's clock

A loop on the web is a CSS animation, which the compositor runs off the main thread and which needs no frame of the
runtime's. Running it through the frame ticker, as `AnimatedBuilder` does, would put a page's every pulse on the main
thread for no gain: no builder reads the value. The generated stylesheet carries one keyframe per effect
(`eq-slide-x`, `eq-scale`, `eq-fade`), each between the custom properties `--eq-loop-from` and `--eq-loop-to`. The
wrapper's `animation` carries the duration, the curve as `cubic-bezier(x1, y1, x2, y2)` (`linear` when null), a delay
of `-(phase × duration)` and `alternate` for `Reverse`. CSS plays an alternate iteration backwards, timing function
included, which is the value `CurveSimulation` gives for `Reverse`, so the two targets agree at every time.

A `Scale` wrapper scales about its own centre (`transform-origin` is centred by default). A `Fade` wrapper animates its
own `opacity`, which composites its subtree as one group, as Photon's layer does.

The wrapper takes its child's bounds, whatever the child is: `100%` with the cap where it fills, `fit-content` where it
has a width of its own, stated or by what it is, and no width at all where it takes the one it is given, as a text or a
row that hugs does. `SlideX` got away without it, because the shimmer and the bar both fill, and a block that spans its
column is then the same box. A dot is not: in a column 600 wide the wrapper was 600 wide, so its scale grew from the
column's centre and the dot flew across the page. `fit-content` on every child that does not fill is the opposite defect:
a centred text wrapped in a fade moved to the column's start, where Photon, and the browser before, kept it centred. The
size is read off what the child lowered to, on both axes, as `SafeArea` reads it, because a component says it only once
it has built: asked of the node, a component that fills its parent's height was 0 px tall in a loop.
`OpacityMask` stands in for its child the same way, so both use one helper. On Photon neither changes: a loop and a mask
draw, and pass the constraints through.

### 5. Every curve a loop takes is a cubic Bézier, by its type

`cubic-bezier()` is exact only for a curve that is a cubic Bézier. One that is not, an elastic, a bounce, steps or a
curve defined as a function, would run on the web as something else than Photon's `CurveSimulation`, and nothing would
say so. Two answers were open: sample such a curve into keyframes (CSS `linear()` stops), or refuse it on a loop at
build time. This design takes the refusal, and the type gives it: a loop's `curve:` is a `Curve`, and a `Curve` is a
`readonly record struct` of four control points, so every value of it is a cubic Bézier and the web's timing is the
same curve, not an approximation. A non-Bézier easing cannot reach a loop without a type of its own, which the
parameter does not take, so the day one is added the compiler refuses it on a loop until a change decides how the web
draws it (the sampled keyframes being the way open then). #1560's spring, friction and gravity are `Simulation`s, not
`Curve`s, and do not reach a loop either.

Two instruments hold it:

- **A pin on the curve's shape.** A test reads `Curve` by reflection and fails if it is anything but a struct of exactly
  four `float` control points, naming this decision, so a change that widens it meets the question here first.
- **The web and Photon agree on every curve, enumerated.** A test finds every `Curve` the vocabulary exposes by
  reflection (the `Curve` presets, and the curve of every `MotionSpec` preset), lowers a loop on it, parses the
  `cubic-bezier()` the lowering wrote, evaluates it with the CSS timing-function definition (an independent reference
  written in the test, solving x(s) = t in double precision), and compares it with `CurveSimulation`'s value at sampled
  times within a tolerance. The curves that may differ are a baseline that may only shrink, and it starts empty. A real
  browser measures the same samples once for the proof, through the Web Animations API (`currentTime` set, the
  computed `transform` and `opacity` read).

### 6. Reduce Motion, on every frame

The web's generated rule stills a loop (`.eq-loop { animation: none !important; }`, and `visibility: hidden` for
`eq-loop-rest-hidden`), and the browser applies a media query the moment it changes. The rule had lost its cascade when
every declaration became an atomic class: the loop's `animation` is a class of the same weight, in the page's sheet,
which comes after the shell's, so an indeterminate bar kept sweeping for a person who had asked for less motion, and
three typing dots would have kept fading. Only a browser said so, since the tests compared the rule's text. So the rule
is `!important`, as the spinner's is for the same reason, and `tests/e2e/tests/loop-motion.spec.ts` reads the computed
style with the setting on and off. Photon reads `MotionScope.Reduced` in every emit. A still loop draws its child as it is: no translate, a scale of 1 and an opacity of
1, or nothing where `hideAtRest:` asks. A pulse ring is `hideAtRest: true`, so Reduce Motion shows the dot alone.

## Rejected

- **Sampled keyframes for every curve.** Exact sampling needs as many stops as the curve has bends, and every curve a
  loop takes is a Bézier that `cubic-bezier()` draws exactly. It stays the way open for a non-Bézier easing.

- **A `Pulse` effect.** A product of effects, where composition already gives every pair.
- **An `Interval`.** A window squeezes a child's motion and stills it for the rest of the period, which no case asks
  for, and the phase is the one number a stagger needs.
- **The frame ticker on the web.** It would move a compositor animation onto the main thread for a value nothing
  reads.

## Risks / Trade-offs

- **The break.** `fromX`/`toX` and the `HideAtRest` initializer go. Two call sites of the SDK move, and an app's
  `LoopMotion` meets a compile error with a one-line migration.
- **A slide of a child with a width of its own moves less on the web.** It moved by the column's width and moves by the
  child's now, as Photon always drew it. Nothing reports it, so Upgrading says it.
- **The web's clock starts when the wrapper is inserted.** Siblings inserted in one pass start together, so their
  phases hold. A sibling inserted later starts its own clock, as a CSS animation always has, and Photon's frame clock
  is global. The two agree on each loop's shape, and may differ by where in the period a late sibling begins.
