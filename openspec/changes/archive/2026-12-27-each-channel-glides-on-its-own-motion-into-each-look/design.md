# Design: each channel of a box glides on its own motion, into each look on that look's

Issues #2728 (a motion per channel) and #3012 (the motion into a state apart from the motion out), one shape and one
change. Every value quoted from a design system or a framework was read in its source on 2026-12-26 at the address
under "Sources"; what could not be read is marked unverified. Nothing here is code.

## Prior art

### Flutter (read first: `implicit_animations.dart`, `button_style.dart`, `ink_well.dart`, `ink_highlight.dart`, `ink_ripple.dart`, `animation_style.dart`, `input_decorator.dart`)

- `ImplicitlyAnimatedWidget` takes ONE `duration` and ONE `curve` for every property of the widget
  (`AnimatedContainer` glides its colour, its padding, its decoration, its margin and its transform together), and
  owns one `AnimationController`. For anything more its own documentation sends the author away from it: "For more
  complex animations, you'll likely want to use a subclass of [AnimatedWidget] such as the [DecoratedBoxTransition]
  or use your own [AnimationController]". So a second motion is a second implicit widget nested in the first, or a
  controller the author holds and disposes. Why: an implicit widget is one controller. What it costs: a second
  element in the tree for a second duration, so the tree's shape says how things move, or the imperative API. (That
  apps nest implicit widgets for it is the practice as known, not a page read: unverified.)
- `ButtonStyle.animationDuration` "defines the duration of animated changes for [shape] and [elevation]", 200 ms
  (`kThemeChangeDuration`): one number for both, no curve, and the overlay colour is not on it.
- The overlay is `InkResponse`'s: `getFadeDurationForType` answers 200 ms for a press and `hoverDuration ?? 50 ms` for
  a hover and a focus, each used both ways by one controller. So Flutter states the time per STATE, the same in and
  out, and a state that ends fades on ITS OWN time, whatever is left.
- `AnimationStyle(duration, curve, reverseDuration, reverseCurve)` is the newer, general answer for direction: the way
  back has a time and a curve of its own. Its own list of users is a sheet, a menu, a snack bar and an expansion
  tile; `button_style.dart` does not name it.
- `InputDecorator` floats its label on one controller, 167 ms on `fastOutSlowIn`, the same curve flipped on the way
  back.

Two rows of `docs/FLUTTER-PARITY.md` stand: `WidgetStateProperty` against `StyleDiff` (DIFFERENT, a diff per state)
and `AnimatedContainer` against `TransitionSpec` (SAME idea, smaller surface). This change keeps both verdicts and
widens the second: one value on the thing that changes, now with an entry per channel, where Flutter nests widgets.

### Jetpack Compose's Material 3 (the author's reference for Material; `androidx-main`, tokens `VERSION: 41.1.19`)

- **By what glides.** `MotionScheme` gives six specs, three speeds of two kinds: spatial, "designed to be applied to
  animations that may change the shape or bounds of the component", and effects, for "animations that do not change the
  shape or bounds of the component. For example, color animation". Every one of them is a spring
  (`StandardMotionTokens`: default effects 1.0 and 1600, fast effects 1.0 and 3800, slow effects 1.0 and 800, default
  spatial 0.9 and 700, fast spatial 0.9 and 1400, slow spatial 0.9 and 300; `ExpressiveMotionTokens` moves the spatial
  three to 0.8 and 380, 0.6 and 800, 0.8 and 200).
- **One box, two motions.** A text field's container glides its border COLOUR on `fastEffectsSpec()` and its border
  WIDTH on `fastSpatialSpec()` (`TextFieldImpl.kt`, `TextFieldContainerNode`); its label travels and changes type on
  `FastSpatial` and changes colour on `FastEffects`. A button morphs its shape on `DefaultEffects`, under the comment
  "MotionSchemeKeyTokens.DefaultEffects is intentional here to prevent any bounce in this component", while the scheme
  itself calls a change of shape spatial: the corners need a motion of their own apart from the rest of the geometry.
  A switch's handle moves and resizes on `FastSpatial` and its colours do not glide at all.
- **By the look arrived at.** A placeholder's opacity takes `SlowEffects` from unfocused and empty into focused, and
  `FastEffects` back (`placeholderOpacity`). A tab's colour takes `DefaultEffects` when it becomes selected and
  `FastEffects` when it stops; a checkbox's box takes `DefaultEffects` when checked and `FastEffects` to off. Each
  picks its spec from the TARGET value.
- **The states' rule, written down** (`Ripple.kt`, above `StateLayer`): "No state -> a state = incoming transition for
  the new state", "A state -> a different state = incoming transition for the new state", "A state -> no state =
  outgoing transition for the old state". Its values: in 15 ms linear for a hover, 45 ms linear for a focus and a drag;
  out 15 ms linear, and 150 ms from a drag. `Elevation.kt` has the same rule (`animateElevation(target, from, to)`):
  in 120 ms on `FastOutSlowInEasing` (0.4, 0, 0.2, 1) for every state; out 120 ms from a hover and 150 ms from a press,
  a focus and a drag, both on (0.4, 0, 0.6, 1); into disabled, and back from it, at once.
- A button's elevation tokens change only under a hover: filled 0, hovered 1; elevated 1, hovered 2; pressed and
  focused are the resting level (`FilledButtonTokens`, `ElevatedButtonTokens`). So with the author's own tokens the way
  out of a press and of a focus moves nothing, and the only way out that draws is the hover's.
- The press is a ripple, not a layer: its alpha in 75 ms linear, its radius 225 ms on `FastOutSlowInEasing`, out in
  150 ms linear (`RippleAnimation.kt`).

Why it got there: every value is one `animate*AsState` or one `Animatable`, so a spec per value costs nothing to
write. What it costs: the motion is code in each component, and a theme reaches the six scheme specs and nothing
else (the 15, 45, 120 and 150 ms are private constants no app can restate).

### SwiftUI (Apple's documentation)

`animation(_:value:)` "applies the given animation to this view when the specified value changes": one animation for
everything the change moves. Since iOS 17 and macOS 14, `animation(_:body:)` "applies the given animation to all
animatable values within the `body` closure", "and the animation will only be used on the modifiers defined in the
body": Apple's answer to a motion per property is to scope the animation to the modifiers written inside a closure.
The animation belongs to the transaction that makes the change, so the direction is the code's (`isOn ? a : b`).
`withAnimation` and `Transaction` were not read for this change.

### The design systems written in CSS

- **The CSS Transitions specification** is what all of them rest on. A transition takes its duration, delay and
  timing function from the AFTER-change style, the last entry of `transition-property` that names a property wins,
  and an interrupted transition that returns where it came from is shortened by the part it had travelled
  ("Faster reversing of interrupted transitions").
- **Fluent 2** (`@fluentui/tokens`, `react-components`): eight durations, 50 to 500 ms, and nine curves. `Button`:
  100 ms on `curveEasyEase` over `background, border, color`. `Switch`: 200 ms on `curveEasyEase` over the track's
  colours and over the thumb's `transform`. `Tab`'s indicator: `transform` in 300 ms on `curveDecelerateMax`.
  `Input`'s focus line: at rest `transitionDuration: durationUltraFast` (50 ms), under `:focus-within`
  `durationNormal` (200 ms): the way in on the state's rule, the way back on the rest's, which is exactly what the
  after-change rule reads. (Both rules write their curve token into `transitionDelay`, lines 90 and 102 of
  `useInputStyles.styles.ts`, which is not a time: what Fluent means there is unverified, what a browser draws is the
  two durations on CSS's default curve.) Less motion is `transitionDuration: '0.01ms'` in each component.
- **Carbon** (`@carbon/motion`, the motion page): six durations (70, 110, 150, 240, 400, 700 ms) and three easings in
  two modes, productive and expressive: standard (0.2, 0, 0.38, 0.9), entrance (0, 0, 0.38, 0.9) and exit
  (0.2, 0, 1, 0.9) for productive. A button: `background`, `box-shadow`, `border-color` and `outline`, each written out
  with 70 ms on the productive entrance curve; a toggle: `background-color` and `transform` at 70 ms on the productive
  exit curve. One list, an entry per property.
- **Polaris** (`polaris-tokens`): durations 0 to 500 ms in steps of 50 and 5000, five eases and keyframes. It states
  tokens and no rule for which property takes which.

### .NET MAUI, WinUI and Blazor

- **.NET MAUI**: a `VisualState` is a list of `Setter`s; "the properties set by the previous state are unset". The page
  states no duration, no easing and no transition between states: a state's look is applied at once.
- **WinUI**, whose manager has the same name, has the general form: `VisualTransition` with `From`, `To`,
  `GeneratedDuration` and `GeneratedEasingFunction`, and a stated precedence: the transition that names both states,
  else the one that names the new state as `To`, else the one that names the old state as `From`. The arrived-at look
  outranks the one left, as in Compose.
- **Blazor**: CSS isolation scopes a component's stylesheet and says nothing of motion; a Blazor app writes CSS
  transitions by hand, which is the specification above.

### What this design takes, and does better

- From CSS and Carbon, ONE value that lists a motion per group of properties, the later entry winning; from Compose's
  scheme, groups named for WHAT glides (colour, opacity, geometry), never for a target's property.
- From Compose, WinUI and CSS alike, the rule that a change glides on the motion of the look it arrives at. One rule
  covers a state, several states at once and a rebuild, where Compose writes it per component.
- Better than Flutter: no second node for a second motion. Better than Compose: the motion is data in the theme, so a
  design language states it for a subtree and a census can read it. Better than CSS for its author: no property names,
  no list repeated in each state's rule, and the same glide half way on the GPU.

## The start, as measured

| What | Where | Finding |
|---|---|---|
| A box states one motion | `BoxStyle.Transition`, a `TransitionSpec?`: channels, a duration, a delay, a curve (`TransitionSpec.cs`) | as #2728 says |
| A state states no motion | `StyleDiff.cs` has no such member; #3012 writes `StyleDiff.Transition` as if it were there | the member is this change's |
| The channels | `StyleChannels`, a `[Flags] byte`: `Colors`, `Opacity`, `Transform`, `Shadow`, `Filters`, `Size`, and `All` = 63. `Size` covers the sizes, the corners (#2569) and a state's type (#3010) | the corners cannot be named alone, and `EnumValueAbiTests` pins `All` at 63, so a member appended beside the six would be outside `All` |
| Photon already keeps a motion per track | `TransitionState.Track` holds its own `DurationMs`, `DelayMs` and `Easing`, written when the track retargets "under the spec in force NOW" | #2728's "Photon's clock runs each channel's track on its own motion" needs no new state: what is one is the spec the callers hand: `TransitionClock.Only(style.Transition, channel)` in `EmitVisitor.Chrome.cs` and `MeasureVisitor.Containers.cs`, and `glide.Channels & …` in `EmitVisitor.cs` |
| The web writes one timing for every property | `TokenCss.Transition`, `TransitionExcept`, `OutlineColorTransition`, `SizeTransition`, `TypeTransition`, and their twins in `lowering/styles.ts` | one `Timing(spec)` shared by the list |
| A look replaces the transition beneath it whole | `PartStyle.Merge` and `PartStyle.ApplyTo`: `over.Transition ?? under.Transition` | a theme that states the colour's motion drops the shape's |
| Material's buttons | `MaterialButtons.Morph`: `TransitionSpec.Of(StyleChannels.Colors \| StyleChannels.Size, Motion.Press)`, 100 ms on the standard curve for the state layer and the shape | neither is Compose's value |
| A glide turned round | `TransitionState.Resolve` restarts with the spec's whole duration from the value drawn | a browser shortens it (measured below): the two targets differ today |
| A border's width | `TokenCss.TransitionProperties` lists no width; Photon's `Glided` tracks the four colours only (`GlideChannel.Border`) | it glides on neither target. A state's inset side is a layer of `box-shadow` on the web (`--eq-border-inset`), so there it glides with the SHADOW channel while Photon glides its colour with the colours |
| An email | `style-coverage.email.baseline.txt`: `BoxStyle.Transition.*` and each state's `.*` are ladders ("a message is drawn once") | the new members fall under the same lines |
| Who writes a transition | 24 files of `src/` name `TransitionSpec`, and the components and Material state one on 8 lines; 9 files of the samples; the company site's `src/` in 44 files and 99 lines, 73 of them the one-entry `TransitionSpec.Colors()` (`grep -rh TransitionSpec src`) | the common line must keep compiling |
| Motion roles and springs | #2465 and #341 are open; `MotionRole` exists in no source file; `SpringSpec` is read by nothing | this change must not need either, and must not have to change shape when they land |

## Decisions

### D1. A transition holds an entry per group of channels, and the later entry wins

`TransitionSpec` stays the one value a box, a part look, a text, a pinned header and an anchored panel take, and it
gains its further entries:

```csharp
// One motion: the line every app writes today, unchanged.
Transition = TransitionSpec.Colors(),

// Each channel its own: the colours on one, the corners on another, the rest of the geometry on a third.
Transition = TransitionSpec.Of(StyleChannels.Colors, effects)
    .And(TransitionSpec.Of(StyleChannels.Size, spatial))
    .And(TransitionSpec.Of(StyleChannels.Corners, noBounce)),

// One for everything and another for the colours.
Transition = TransitionSpec.All().And(TransitionSpec.Colors(15)),
```

- `TransitionSpec.Others`: the entries after this one, an `IReadOnlyList<TransitionSpec>?`, null for a spec of one
  entry. An entry in the list holds no list of its own.
- `first.And(next)`: `first`'s entries followed by `next`'s, flattened.
- `spec.MotionOf(channel)`: the entry a channel glides on, which is the LAST one that covers it, as a spec of that one
  entry; null when none does. Every realizer asks it and none reads `DurationMs`, `DelayMs`, `Easing` or `Channels`
  of a transition any other way.
- `TransitionSpec.Merge(under, over)`: `under`'s entries followed by `over`'s; null when both are.
- `TransitionSpec.Snap(channels = All)`: an entry of no time, which says "at once" on purpose (Flutter's
  `AnimationStyle.noAnimation`, Compose's `snap()`).
- Two transitions with the same entries in the same order are equal, as two of one entry are today.

**A channel no entry names changes at once**, as it does today. **One for the rest** is an entry over `All` written
first.

Why this shape, against the three others weighed:

1. *A list on the box* (`Transitions = [a, b]`, as `Shadows` is). It is CSS's own shape and the simplest type. It
   changes the line of every box that glides for a case most never meet (the company site alone writes the one-entry
   form in 44 files), and writes an array per box per build where a struct is written today.
2. *A record with a member per channel* (`new() { Colors = …, Corners = …, Rest = … }`, as `PartStyle` is). Two layers
   cannot be merged without choosing whether the upper one's `Rest` beats the lower one's `Colors`; an ordered list has
   no such question, because `All` written later is a statement about every channel. And a channel added later is a
   member added to it, to its JSON and to its twin.
3. *A new enum of channels in place of `StyleChannels`*, with `All` computed. The pin allows a type to leave with every
   API that takes it. It rewrites every `StyleChannels.X` an app has for no capability the families of D2 lack.

### D2. Six families, and a name for a part of one

The six first members of `StyleChannels` are the FAMILIES. Together they are everything a box glides, which is what
`All` (63) means and goes on meaning:

| Family | What glides | Why it is one |
|---|---|---|
| `Colors` | the fill's colour, the border's colours, the ink handed to text and icons | Compose's effects kind; one duration over `background, border, color` in Fluent and Carbon |
| `Opacity` | the box's opacity | apart from the geometry and from the colours where an author fades a part on a speed of its own (Compose's placeholder; its extended floating button, whose width is on `FastSpatial` and whose alpha on `FastEffects`) |
| `Transform` | translation, rotation and scale | one value in the vocabulary (`Transform2D`); Compose's label travels on one spec |
| `Shadow` | the elevation's shadows and the box's own | Compose's elevation has its own two specs |
| `Filters` | the box's blur and its backdrop's | the scrolled header's veil |
| `Size` | the sizes and their caps, a state's size, the corners, the type a state changes | Compose's spatial kind: what "may change the shape or bounds" |

`StyleChannels.Corners` (64) is appended: the corners alone. It names a PART of `Size`: an entry over `Size` or over
`All` covers the corners, and an entry over `Corners` covers nothing else. Material's button is the evidence: its shape
on an effects spring while its scheme calls shape spatial, and in a button group (`ButtonGroup.kt`) the same box
widens under a press on `FastSpatial`.

- **Position and scale** stay one family: no author read states them apart on one box, and the web has one
  `transform`. What would settle it: a component of a reference system that moves and scales one box on two motions.
  The web could then write `translate`, `rotate` and `scale`, which are properties of their own.
- **The type** stays in `Size`: a label's type and its travel share one spec in Compose.
- **The border** is not a family: its colours are of `Colors`, and its width is geometry. Its width glides on neither
  target today (the start), which is gap G3 below and not a channel to name here.
- **The day a channel is added**, it joins a family, so `All` and that family glide it from that day, and it gets a
  name of its own only when an author states it apart, appended as `Corners` is. A test per target enumerates what
  that target glides (every `GlideChannel` on Photon, every property the web's lists can write) and fails on one that
  belongs to no family.

The pin (`EnumValueAbiTests`) holds: no number moves, one line is appended.

### D3. A state states the motion into it

`StyleDiff.Transition` and its mirror `PartDiff.Transition`, each a `TransitionSpec?`. While the state holds, its
entries are laid over the box's own, as `TransitionSpec.Merge(box, state)` reads: a channel the state names takes the
state's motion, and every other channel keeps the box's.

```csharp
// Fluent's focus line: gone in 50 ms, grown in 200.
new BoxStyle
{
    Transform = Transform2D.Scale(0, 1),
    Transition = new TransitionSpec(StyleChannels.Transform, 50),
    Focus = new StyleDiff
    {
        Transform = Transform2D.Scale(1, 1),
        Transition = new TransitionSpec(StyleChannels.Transform, 200),
    },
}
```

- A diff that states only a transition is not empty (`StyleDiff.IsEmpty`): it changes how the box moves while the state
  holds.
- `BoxStyle.Collapsed` refuses one where it is written, as it refuses a size and a type: a collapsed look follows the
  scroll and has no motion.
- `PartStyle.Disabled` may state one, laid over the look's when the part is disabled: Compose moves into disabled at
  once, which is `Disabled = new PartDiff { Transition = TransitionSpec.Snap() }`.

### D4. A change glides on the motion of the look it arrives at

The one rule. A box's transition is a member of its effective look, resolved as every other member is: the box's own,
then `Scrolled`, `Populated`, `Hover`, `Focus` and `Pressed`, each laid over the last, channel by channel. When
anything changes what the box draws, each channel glides on the motion that look states for it AFTER the change.

| The change | The motion each channel takes |
|---|---|
| Rest into a state | the state's entry for the channel, else the box's |
| A state back to rest | the box's |
| One state straight into another (hovered, then pressed) | the box's, with the hover's and the press's laid over: the press's where it names the channel |
| A state ends and another still holds (released while hovered) | the box's with the hover's laid over: the look arrived at is the hovered one |
| Several states at once naming different channels | each channel the highest state that names it: a focus that states the colours and a press that states the corners both apply |
| A rebuild while a state holds (a focused field becomes a focused field with an error) | the new look's own transition with its focus diff's laid over |
| A box first drawn | none: a transition animates a change, never an arrival (as today) |
| A member the collapsed look names | none: it follows the scroll (as today) |

Why this rule: it is Compose's first two lines word for word, WinUI's `To` before `From`, and the only one CSS can
read without script (measured below). It is also what Photon's clock already does with the spec it is handed.

It is NOT Compose's third line, "a state -> no state = outgoing transition for the old state": here the way back is
the rest's, the same from every state. With the tokens Material ships, both say the same for a hover and a focus
(G2 below gives the numbers and what stays unsaid).

### D5. A glide turned round takes the part of its time it has gone

A glide that returns to the value it started from before it ends takes the time of its new motion multiplied by the
part of the way it had travelled, from the value drawn, on both targets. It is the CSS Transitions rule, which a
browser applies whatever is written, so Photon's clock takes it:

- A track keeps, beside what it keeps today, the value its glide left (CSS's reversing-adjusted start value) and a
  factor, 1 for a glide that is not a reversal.
- When the target changes to the value the running glide left: the new glide starts from the value drawn; its factor
  is `clamp(eased * old + (1 - old), 0, 1)`, `eased` being the old glide's curve at the moment of the change and `old`
  its factor; its duration is the new motion's times that factor; a delay of zero or more is kept whole.
- Any other new target starts a whole glide from the value drawn, factor 1.
- It is judged over a whole CSS property, never one track: CSS's reversing-adjusted start value is the property's value.
  A colour's four components, a transform's five and every number of a shadow list are shortened only where all of them
  go back to where they left; where one does not, the property takes a whole glide. `TransitionState.Retarget` decides
  it, once for every group of tracks.
- A table's and a sheet's mark is not a CSS transition on the web (the runtime plays it, as Flutter's implicit
  animations play theirs), so it glides whole on Photon too.

Compose's `Animatable.animateTo` starts a duration-based glide again with its whole time (as it is known to; its
source was not read for this change: unverified). That would be the author's own behaviour for the 120 ms elevation
and the state layer's 15 and 45 ms, and a browser cannot do it without script; Open question 2 asks whether Photon
alone should.

### D6. Looks merge their motions by channel

`PartStyle.Merge` takes `TransitionSpec.Merge(under.Transition, over.Transition)` and `PartStyle.ApplyTo` takes
`TransitionSpec.Merge(box.Transition, Transition)`, where each took the upper one whole; `PartDiff.Merge` merges its
new member the same way. A
theme that states `Colors` over a base that states `Corners` keeps both; one that states `All` re-times everything;
one that wants the base's glide gone says `TransitionSpec.Snap()` first.

Every theme record in the tree was read for it (`grep -rn Transition src/eQuantic.UI.Primitives/Theme
src/eQuantic.UI.Material`): no shipped slot states a transition except Material's buttons (`MaterialButtons.Morph`),
laid over a button whose own box states none, so no golden moves. The census and the variant matrix prove it.

### D7. What the web writes

One `transition` list, as today, each property once with the timing of the entry its channel takes
(`TransitionSpec.MotionOf`), in the order the properties are written today. A spec of one entry writes the bytes it
writes today.

A state's motion is written as a custom property per channel, and only by a box one of whose states states a
transition:

- For each channel such a state names, the box's resting rule declares `--eq-glide-<channel>` (colors, opacity,
  transform, shadow, filters, size, corners) as the resting timing, `0s` where the rest does not glide it, and the
  list's entries for that channel's properties read `var(--eq-glide-<channel>)`.
- Each state's rule declares the property for the channels it names, in the family the state's other declarations
  already use. An entry over `Size` writes both `size` and `corners`.
- The cascade does the rest: the three control states already differ by specificity, so the highest state that names
  a channel wins that channel, which is D4.
- Every time is written through `TokenCss.MotionTime`, in a custom property too, so less motion needs no rule of this
  change's own.
- The slot of a box a state resizes, a type's four properties and an outline's colour take their channel's timing the
  same way.
- The pieces of a cut border (#3011) glide three properties, on three channels: the colour on `Colors`, the width on
  `Size`, the radius on `Corners`. They took the box's durations and curves by position while they stated their
  properties apart, so with more than one motion the corners glided on the colours' time. The box writes their whole
  list, `--eq-cut-glide`, which is `none` where nothing glides them.

Why custom properties and not the whole list again in each state's rule: `transition` is one property, so a rule that
rewrote it would replace every channel, and two states that hold at once would hide each other's motion, the fault
#712 met with `box-shadow` and closed with `--eq-border-inset`. The resting declaration is required: measured, a box
that reads the name and declares none takes the motion of a box around it that is in its state.

**One property, one motion.** A property named twice takes its last entry (specification, and measured). Where two
channels of the vocabulary land in one CSS property the web cannot give each its own: that is `box-shadow`, which
carries the shadows, the focus ring's slot and a state's inset border side. It glides on the `Shadow` channel's
motion. The inset side is G3.

**The twin loads before a theme.** `TransitionSpec` and the generated `Curve` and `Motion` are modules of their own in
the runtime (`shared/transition-spec.ts`, `shared/motion.generated.ts`). The recipes the design system ships state
transitions (the icon button's, the segmented control's), and it builds them while it loads, before `vocabulary.ts`,
which imports it, has declared a class.

Bytes, from the strings as they would be written (`python3`, lengths of the declarations): Material's button today,
`Colors | Size` at 100 ms, is one declaration of 804 bytes; with the colours at 15 ms and the geometry at 100 it is
786; with the focus's 45 ms as well it is 726, a list of 576 and two declarations of 75. Each is one atomic class,
written once however many boxes carry it.

### D8. What Photon keeps and runs

- Nothing new per node for the channels: a track already holds its duration, delay and curve. Each site that asks
  `TransitionClock.Only(style.Transition, channel)`, or tests the spec's `Channels` itself, asks `MotionOf(channel)`
  of the box's EFFECTIVE transition instead; the measure walk and the emit walk read one answer, as they do for the
  states.
- `EmitVisitor.Over` lays a state's transition over the style's with the other members, so the track retargets under
  the motion of the look arrived at with no other change.
- A collapsed look's channels leave the transition as `Merge(transition, Snap(follows))`.
- Two floats more per track for D5.
- Cost: a box of one entry and no state's transition pays what it pays today. The effective transition of a box in a
  state that states one must allocate nothing per frame (the merged value is kept with the node's tracks, or the
  channel is resolved through the layers without building it). `PerfHarnessTests` holds both.

### D9. What an email draws

A message is drawn once, at rest: no transition, no state and so no state's motion. The baseline's lines
`BoxStyle.Transition.*` and `BoxStyle.<State>.*` already cover `Others` and each state's `Transition`; no line is
added, and a test holds that a message's markup is the same with and without them.

### D10. Roles, springs and less motion

- **A theme's motion roles (#2465).** That slice changes what an entry's motion IS (a role or a stated duration and
  curve, resolved where the subtree's theme is known). This one changes how many a box holds and which one a change
  takes. They meet in one place: `MotionOf` answers an entry, and nothing outside it reads a duration. On the web a
  role's variable goes where a literal goes, inside the list or inside `--eq-glide-<channel>`.
- **A spring (#341, #2465).** An entry whose motion is a spring needs no other shape. On Photon a track holds its
  motion already, so it would hold a simulation in place of a duration and a curve (`Simulation` exists in the
  vocabulary), each channel its own. On the web a spring released from rest follows the same fraction of its way
  whatever the distance, so an entry lowers to a time and a `linear()` easing, one per property, in the same list or
  the same custom property. What CSS cannot do is carry a glide's velocity into the next one, and D5's shortening
  applies to it: both are #341's to settle, with the runtime if it must, and neither asks this shape to change.
  Unverified here: that a sampled `linear()` matches Compose's spring to the pixel, since Compose ends a spring at an
  absolute threshold and so its duration grows with the distance.
- **Less motion (#499, #2673).** Unchanged and not weakened: Photon's clock snaps every track under the setting
  whatever entry it was handed, and the web's times all pass through `--eq-motion`. A state cannot state its way out
  of the person's setting.

## Material's motions, value by value

What `MaterialTheme` can state once this lands, and what it still cannot. "Sayable" means a duration and a curve;
every scheme token is a spring and waits for #2465 with #341.

| Component | What moves | Compose | After this change |
|---|---|---|---|
| Button (every kind) | state layer, hover | in and out 15 ms linear | `Colors` at 15 ms linear on the look: exact |
| | state layer, focus | in 45 ms linear, out 15 | `Focus.Transition` over `Colors`, 45 ms linear: exact |
| | elevation, hover (filled 0 to 1, elevated 1 to 2) | in 120 ms (0.4, 0, 0.2, 1); out 120 ms (0.4, 0, 0.6, 1) | `Hover.Transition` over `Shadow` and the look's own `Shadow` entry: exact |
| | shape, pressed | `DefaultEffects`, a spring of 1.0 and 1600 | apart from the colours now (`Corners`); its VALUE is not sayable. It keeps the 100 ms on the standard curve it has today, which is not Compose's (Open question 4) |
| | press | a ripple: alpha in 75 ms, radius 225 ms, out 150 ms | not sayable: G4 |
| | into and out of disabled | at once | `Disabled.Transition = Snap()` for the way in: exact; the way out glides: G2 |
| Icon button | shape, pressed and selected | `DefaultEffects` | as the button's shape |
| | state layer | as the button's | exact |
| Switch | handle's travel and size (16, 24, 28 pressed) | `FastSpatial`, 0.9 and 1400 | `Transform` and `Size` apart from the colours; the value is a spring |
| | colours | do not glide | `Snap(Colors)`, or no entry: exact |
| Text field | label's travel and type | `FastSpatial` | `Transform` and `Size` on one entry; a spring |
| | label's, container's and border's colour | `FastEffects`, 1.0 and 3800 | `Colors` on its own entry; a spring |
| | border's width (1 to 2 focused) | `FastSpatial` | does not glide on either target: G3 |
| | placeholder | in `SlowEffects`, out `FastEffects` | `Focus.Transition` over `Opacity` and the part's own: the direction is sayable, the values are springs |
| Tab, checkbox | colour to selected `DefaultEffects`, back `FastEffects` | | a rebuild: the selected look states one entry and the unselected look the other (D4); springs |

This change writes the button rows that are exact. The switch, the icon button and the fields state theirs in their
own slices, on this vocabulary.

## Gaps this change names and does not close

| # | The gap | Evidence | What closes it |
|---|---|---|---|
| G1 | A motion that is a spring | all six specs of both of Compose's schemes | #2465 (a role may be a spring) with #341 (the integrator); D10 says why the shape holds |
| G2 | The motion OUT of a state, by the state left; and out of a condition | Compose: the state layer leaves a drag in 150 ms and a hover in 15; the elevation leaves a press and a focus in 150 ms and a hover in 120; back from disabled at once. Flutter's ink fades a press in 200 ms and a hover in 50, each on its own time | A second member on `StyleDiff`, used only where the look arrived at names no state's motion for the channel, as WinUI ranks `From` under `To`. Photon knows the state it left. A browser does not: no selector matches a state just left, and the one CSS route found (a property an animation of the state holds, read by the rest's transition) works in Firefox 146 and not in Chromium 145 (measured), so the web needs the runtime to mark the control. Nothing the author's default tokens draw needs it for a hover, a focus or a press (a button's elevation moves only under a hover); the first thing that does is a dragged look, which the vocabulary does not have. Open question 1 |
| G3 | A border's width does not glide, and a state's inset side glides with the shadows on the web | Compose glides a field's border width on `fastSpatialSpec()` and its colour on `fastEffectsSpec()`; the start's row | A slice of its own under #2451, before #815's group 8: the width joins `Size` on both targets, and the web draws a state's inset side where the colours' and the geometry's motions reach it. Proposed, 5 points |
| G4 | The ripple | `RippleAnimation.kt` | #1045's: a paint that grows from the point touched is not a state's diff |

## Realization per target, and what holds it

| Piece | Web (C# and its twin) | Photon | Email | Held by |
|---|---|---|---|---|
| An entry per channel | one list, each property its channel's timing | each track retargets under `MotionOf(channel)` | nothing | `StyleCoverageTests` asks `BoxStyle.Transition.Others` of every realizer; `S6TransitionRealizerTests`, the twin's spec, `S6PaintTransitionTests` |
| `Corners` | `border-radius` alone | the four `Corner` tracks | nothing | a frame half way with the corners on 100 ms and the sizes on 400 |
| A state's motion | `--eq-glide-<channel>` at rest and in the state's family | the effective transition | nothing | a browser test and a Photon frame, half way in and half way out |
| Several states | the cascade, per custom property | `Over`, in the states' order | nothing | `TwoStatesOnOneBoxTests` and the browser's twin of it |
| A glide turned round | the browser's own rule | D5 | nothing | the same numbers asked of both |
| Less motion | `--eq-motion` in every time | the clock | nothing | `reduce-motion-transitions.spec.ts` and Photon's, with a state's transition |
| A family for everything that glides | every property a list can write | every `GlideChannel` | nothing | an enumeration per target |

Mutants worth writing, each of which a test above must kill: a realizer reads the first entry for every channel; the
earlier entry wins; a state's transition replaces the box's whole; the way out takes the state's motion; a glide turned
round takes its whole time; `Size` or `All` stops covering the corners; the web declares no resting value for a
channel's custom property; a time inside a custom property is written without `MotionTime`; `PartStyle.Merge` takes
the upper transition whole.

## The surface that moves

`eQuantic.UI.Primitives`, declared in `PublicAPI.Unshipped.<branch>.txt` by `./scripts/public-api.sh update`:

- arrive: `TransitionSpec.Others` (read alone: `And` writes it), `TransitionSpec.And(TransitionSpec)`,
  `static TransitionSpec.Merge(TransitionSpec?, TransitionSpec?)`, `TransitionSpec.MotionOf(StyleChannels)`,
  `static TransitionSpec.Snap(StyleChannels)`, `StyleChannels.Corners = 64`, `StyleDiff.Transition` (get, init),
  `PartDiff.Transition` (get, init);
- leave: nothing.

The pins: `enum-values.baseline.txt` gains `StyleChannels.Corners = 64`; `part-style-mirror.baseline.txt` gains
nothing (the diff's member is mirrored); the three style-coverage baselines gain no line; the developer surface
baseline does not move. The twins: `TransitionSpec` and `StyleChannels` in `shared/vocabulary.ts`,
`TransitionSpecValue` and `StyleDiffValue` in `shared/nodes.ts`, the part diff in `shared/theme-slots.ts`, the theme's
JSON in `ThemeBridge.cs`. The served runtime grows by the twin's code and records its delta.

What an app meets:

- Nothing to change where it states one transition.
- `PartStyle` over a box, or a look over a look: a transition now adds to the one beneath it by channel. To replace it
  as before: `Transition = TransitionSpec.Snap().And(mine)`.
- A glide turned round on Photon is shorter, as in a browser.
- Under `MaterialTheme` a button's state layer takes 15 ms (45 into a focus) where it took 100.

## Measured

In Chromium 145.0.7632.6 (headless shell) and Firefox 146.0.1, on 2026-12-26, two pages read with the Web Animations
API (`getAnimations()`, each transition's own timing, so nothing waits on a clock). The first column holds each page's
rules, and the delivery's browser tests (tasks 5.4 and 6.2) ask the same again and keep asking. Both engines agree on
every line but one.

| Asked | Answer |
|---|---|
| `transition: opacity var(--t)`, the state's rule setting `--t: 400ms ease-in 50ms` over a rest of `100ms linear` | in: 400 ms, ease-in, 50 ms delay. Out: 100 ms linear. The after-change style reads the custom property |
| The same with `calc(400ms * var(--m, 1))` inside the property | 400 in, 100 out: a time may carry the less-motion factor there |
| A property named twice, `opacity 100ms, opacity 400ms`; and `all 100ms, opacity 400ms`; and `opacity 400ms, all 100ms` | 400; 400 with the other properties at 100; 100. The last entry that names it |
| In 400 ms, turned round at a quarter (opacity 0.4 of 0.2 to 1), the way back stated at 100 ms | the way back takes 25 ms, and is at 0.3 half way through it |
| The same with the way back stated at 400 ms | 100 ms |
| A custom property held by an animation of the state, read by the rest's transition, after the state ends | Firefox: the state's value (300 ms, and 200 ms for a second state). Chromium: the rest's (100 ms). Not a base to build on |
| A registered length glided beside a `box-shadow` that reads it and is listed too | both transitions start: the property that reads it runs its own. Listed alone, only the length glides |
| A child that reads a custom property its parent's state sets | it takes the parent's state's 400 ms; with a declaration of its own, its own 70 ms |
| A list of four entries, two reading `--gc` (15 ms at rest, 45 ms under one state) and one reading `--gk` (no time at rest, 300 ms under a second state held with the first), one literal at 100 ms | into the first state the colour takes 45 ms; into the second the corners take 300 ms and the literal 100; when the second ends and the first holds the corners change at once; when the first ends the colour takes 15 ms |

Read again while the change was built, in `androidx-main` at commit `81a15b38f0c76e5c8f3c242ba72e4bcda1daaa32` (#1045
pins no Compose version; the token files say `VERSION: 41.1.19`): `Ripple.kt` (`DefaultTweenSpec`, 15 ms linear; 45 ms
linear into a focus or a drag; out of a focus, a hover or a press 15 ms, out of a drag 150), `internal/Elevation.kt`
(`DefaultIncomingSpec` 120 ms `FastOutSlowInEasing`; `HoveredOutgoingSpec` 120 ms and `DefaultOutgoingSpec` 150 ms on
(0.4, 0, 0.6, 1)), `FilledButtonTokens` and `ElevatedButtonTokens` (the levels of the table below). No value differs.

Read in code and not run: Photon's whole restart of a reversed glide (`TransitionState.Resolve`). Not measured:
WebKit, which the delivery's runner has.

Measured while the change was built, on 2026-12-26:

- `PerfHarnessTests`, bytes a steady frame of 24 gliding cards allocates: 38,880 with one entry and with three; held
  pressed, 38,883 with the press stating a motion and 38,883 with it stating none. Photon builds no merged transition
  (`BoxMotion` asks each layer's `MotionOf`), so D8's first option is not needed.
- `control-states.spec.ts`, in Chromium and Firefox: 100 and 400 ms for the colours and the corners of one box; into a
  hover 400, out of it 100; into a press 200, out of it 100; the box inside a hovered box keeps its 70 ms and takes 300
  into its own hover; a glide turned round at a quarter takes 25 ms (0.55, 0.475 at half) and turned round again 350.
  `ChannelMotionScreenTests` reads the same values off Photon's frames of the same screen.
- Under `MaterialTheme`: 15 ms linear at rest and 45 into a focus, half way at 22.5 and 7.5; the elevation at 60 ms of
  120 is at 0.7756 of its way, on both targets.

## Risks and trade-offs

- **`Channels`, `DurationMs`, `DelayMs` and `Easing` are the FIRST entry's** on a spec of several. A reader that takes
  them for the whole is the first mutant; a source guard refuses a realizer that reads them outside `MotionOf`.
- **The merge by channel is a change of behaviour** for a look that counted on replacing. No shipped look does; an
  app's might. It is in the migration lines.
- **`Corners` is a bit that means a part of another bit.** `HasFlag` no longer answers "does this glide"; `MotionOf`
  does, and the same guard holds it.
- **One PR of 13 points.** The two issues share the entries, the merge and the web's custom properties; split, the
  second would rewrite what the first had just written in both lowerings. Open question 3.

## Open questions, the owner's

1. **The motion out of a state by the state left (G2).** Recommendation: not now. Material's default tokens draw no
   case of it for the states the vocabulary has, a browser cannot select it without the runtime, and it is an added
   member on `StyleDiff` when a dragged look arrives, ranked under the arrived-at look's as WinUI and Compose rank it.
2. **A reversed glide: the browser's rule on both targets (D5), or a whole restart on Photon alone, if Compose's is
   confirmed to be one.**
   Recommendation: the browser's on both, one behaviour held by one set of numbers. The difference shows only on a
   duration-based glide longer than a few frames, of which Material has the elevation's 120 ms, and a spring makes the
   question disappear.
3. **One pull request for both issues, or two.** Recommendation: one, 13 points. If two: #2728 first (task groups 1
   to 4 and Material's colours apart from its shape, 8 points), then #3012 (groups 5 and 6 and the focus's and the
   hover's values, 5 points), and this change is split along that line.
4. **Material's shape until a spring can be stated.** Recommendation: it keeps the 100 ms on the standard curve it has
   today, named in the theme as owed to #2465 and #341. Snapping it instead would move the goldens for no gain in
   fidelity.
5. **G3 as a slice of its own** (a border's width glides, and a state's inset side takes the colours' and the
   geometry's motions on the web). Recommendation: file it under #2451, 5 points, before #815's group 8, after #712
   lands, whose machinery it changes.

## Sources (all read 2026-12-26)

- Compose, `https://github.com/androidx/androidx/tree/androidx-main/compose`: `material3/material3/src/commonMain/kotlin/androidx/compose/material3/`
  `MotionScheme.kt`, `Button.kt`, `IconButton.kt`, `Switch.kt`, `Checkbox.kt`, `Tab.kt`, `internal/Elevation.kt`,
  `internal/TextFieldImpl.kt`, `internal/AnimatedShape.kt`, `tokens/StandardMotionTokens.kt`,
  `tokens/ExpressiveMotionTokens.kt`, `tokens/MotionTokens.kt`, `tokens/MotionSchemeKeyTokens.kt`,
  `tokens/FilledButtonTokens.kt`, `tokens/ElevatedButtonTokens.kt`, `tokens/SwitchTokens.kt`, `ButtonGroup.kt`,
  `FloatingActionButton.kt`;
  `material/material-ripple/src/commonMain/kotlin/androidx/compose/material/ripple/Ripple.kt` and
  `RippleAnimation.kt`; `animation/animation-core/src/commonMain/kotlin/androidx/compose/animation/core/Easing.kt`.
- Material's own motion page, `https://m3.material.io/styles/motion/overview/how-it-works`: not readable (the page is
  drawn by script), so what the specification says of spatial and effects motion is unverified and Compose's source
  stands.
- Flutter, `https://github.com/flutter/flutter/tree/master/packages/flutter/lib/src`: `widgets/implicit_animations.dart`,
  `animation/animation_style.dart`, `material/button_style.dart`, `material/button_style_button.dart`,
  `material/ink_well.dart`, `material/ink_highlight.dart`, `material/ink_ripple.dart`, `material/constants.dart`,
  `material/input_decorator.dart`, `material/switch.dart`.
- CSS Transitions, `https://drafts.csswg.org/css-transitions/#starting` and `#reversing`, and
  `#transition-property-property`.
- Fluent 2, `https://github.com/microsoft/fluentui/tree/master/packages`: `tokens/src/global/durations.ts`,
  `tokens/src/global/curves.ts`, and under `react-components/`: `react-input/…/useInputStyles.styles.ts`,
  `react-button/…/useButtonStyles.styles.ts`, `react-switch/…/useSwitchStyles.styles.ts`,
  `react-tabs/…/useTabAnimatedIndicator.styles.ts`.
- Carbon, `https://carbondesignsystem.com/elements/motion/overview/`, and
  `https://github.com/carbon-design-system/carbon/tree/main/packages`: `motion/src/tokens.ts`, `motion/index.scss`,
  `styles/scss/components/button/_mixins.scss`, `styles/scss/components/toggle/_toggle.scss`.
- Polaris, `https://github.com/Shopify/polaris/blob/main/polaris-tokens/src/themes/base/motion.ts`.
- Apple, `https://developer.apple.com/documentation/swiftui/view/animation(_:value:)` and
  `https://developer.apple.com/documentation/swiftui/view/animation(_:body:)`.
- Microsoft Learn: `https://learn.microsoft.com/en-us/dotnet/maui/user-interface/visual-states`,
  `https://learn.microsoft.com/en-us/uwp/api/windows.ui.xaml.visualtransition`,
  `https://learn.microsoft.com/en-us/aspnet/core/blazor/components/css-isolation`.
