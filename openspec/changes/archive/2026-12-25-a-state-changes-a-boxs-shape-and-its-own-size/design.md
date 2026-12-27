# Design

Slice 3 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md` (#2569), designed on
2026-12-22 together with #2602 (`a-part-takes-its-look-for-its-controls-state`), which reshapes the same types.
The two land apart, this one first. It is on the 1.0 path: #2572 (selection controls) and #2574 (navigation)
fill the members it adds.

Every claim about the tree names the file or the command that shows it, read on `79c96f74e` (#2568's branch,
not merged). Every claim about a design system, a framework or a platform names the page it was read on, in
"Sources", each read on 2026-12-22. Sources were downloaded and read as files, never quoted from memory.

## Prior art

**Flutter.** A button's shape is a member of `ButtonStyle` resolved by the button's states
(`resolve<OutlinedBorder?>` against `statesController.value`, `button_style_button.dart`), and the `Material`
under it tweens between two shapes (`ShapeBorderTween`, on `Curves.fastOutSlowIn`, over the style's
`animationDuration`). A switch's thumb is no box at all: `_SwitchPainter.paint` draws it, its radius a `lerpDouble`
between the resting and the pressed radius by the press reaction (`kRadialReactionDuration`, 100 ms), and
Material 3's numbers are in the switch's own config (`activeThumbRadius => 24.0 / 2`, `inactiveThumbRadius => 16.0 / 2`,
`pressedThumbRadius => 28.0 / 2`). The same painter draws the Cupertino thumb wider by up to 7 while pressed
(`_pressedThumbExtension = isCupertino ? reaction.value * 7 : 0`), anchored at the edge it rests against and
never about its centre. It costs a painter per component: nothing an app composes out of boxes can grow when
pressed without writing its own animation and its own painter.

**Jetpack Compose's Material 3.** `Button(onClick, shapes: ButtonShapes, …)` "morphs between the shapes provided
in `shapes` depending on the state of the interaction". It reads `collectIsPressedAsState()` and animates one
progress from the resting shape to the pressed one (`AnimatedShapeState`), each corner interpolated as it is
DRAWN: `lerp(a.toPx(shapeSize, density), b.toPx(shapeSize, density), t)`, where a full corner (`CircleShape`, 50
percent) is half the shape's shorter side. The motion is `MotionSchemeKeyTokens.DefaultEffects`, under the
comment "MotionSchemeKeyTokens.DefaultEffects is intentional here to prevent any bounce in this component": a
spring of damping 1.0 and stiffness 1600 in both of Compose's schemes. A press reversed mid-flight starts from
the shape drawn ("we flip the progress and reverse the velocity"). The switch's thumb is a layout node
(`ThumbNode`): its size is the pressed handle's while pressed OR dragged, the selected handle's when checked or
holding an icon, the unselected one's otherwise; it measures its content at the animated size
(`measurable.measure(Constraints.fixed(actualSize, actualSize))`) and places itself at
`minCenterX + dragOffset - currentThumbSize / 2f`, so its CENTRE never moves and the track, a box of a required
size, is not laid out again. Its motion is `MotionSchemeKeyTokens.FastSpatial`: damping 0.9 and stiffness 1400
in the standard scheme, 0.6 and 800 in the expressive one, which overshoots. It costs what Flutter's does: the
behaviour is a modifier node of that one component.

**Material Web**, Google's own implementation on the target we lower to, writes the handle inside a
`handle-container` that centres it (`display: flex; place-content: center; place-items: center`), states the
pressed size under the control's state (`.selected:not(.disabled):active .handle { height: …pressed-handle-height;
width: …pressed-handle-width }`) and transitions `height, width` (250 ms, 100 ms linear while pressed).

**.NET MAUI.** A visual state holds setters, and a setter sets any bindable property, a size included: the page's
own example doubles an `Entry`'s `FontSize` under `Focused`. Nothing glides, and the layout around the element
moves with it. A `Switch` has the states `On` and `Off` and the platform's own thumb.

**Blazor** styles with CSS. Its Fluent UI library's design token page (`fluentui-blazor.net/DesignTokens`)
answered no content on 2026-12-22, so nothing here rests on it.

**Fluent 2** (Fluent UI React v9) changes neither a button's shape nor a switch's thumb size with a state: its
switch transitions `transform` alone. So this slice gives Fluent nothing to state, and must take nothing from it.

What this design does better than each: a state's shape and size are DATA on the box (and on the part's look), so
any box of any component, the catalog's or an app's, morphs and grows under its control's state with no painter
and no animation code, on the web with no JavaScript, and the theme states the values.

## The start, measured

- `StyleDiff` (`src/eQuantic.UI.Primitives/Nodes/StyleDiff.cs`) has ten members and neither a corner nor a size.
  `PartDiff` mirrors six of them, and `part-style-mirror.baseline.txt` lists `BoxStyle.Width` and `.Height` as
  `anatomy`.
- A state is the CONTROL's on both targets already (`StyleSink.StateSelector`, `EmitVisitor.EffectiveStyle`),
  and it is known at EMIT on Photon: `PressScope` is built for the emit walk, and `MeasureVisitor` never sees it
  (`PhotonRealizer.Realize` hands `pressed`, `focused` and `hovered` to `EmitState` alone). So a state can change
  what a box paints and nothing it measures.
- A fixed size that CHANGED between builds already glides on Photon, in layout
  (`MeasureVisitor.MeasureBoxUnderItsLook`, the `Size` channel): "measured at the interpolated size, so
  everything that depends on it (the child's wrap, the siblings' share of the row) follows the glide too". That
  is a layout change, and stays one. A state's size is another thing: it moves nothing around the box.
- `StyleChannels` has six flags and `All = 63`, pinned in `enum-values.baseline.txt`, whose rule is "a line that
  changes is the bug". So no seventh flag can join `All`.
- The web writes a corner as it is written: `TokenCss.Radius` writes `Px(radii.TopLeft)`, and the scale's full
  step is 999 (`Tokens.cs`, `Radius.Full`, "engine-clamped").
- The web's sheet stated less motion for presences, spinners, loops and the caret, and for no box's transition,
  until #2719 (`ThemeStylesheet.cs`, `TokenCss.MotionTime`); Photon's clock snaps every channel under the setting
  (`TransitionClock.Resolve`).
- A lowered `Box` is a block (`Display = CapsItsChild(box) ? Display.Flex : null`), and the runtime lowers a
  component on its own, so a box cannot count on what its parent is.

## Decisions

### D1. A state states the box's corners: `StyleDiff.CornerRadius`

`CornerRadii?`, the box's corners while the state is active, replacing `BoxStyle.CornerRadius` whole. Null keeps
the box's. It applies in every family a `StyleDiff` is read in: `Hover`, `Focus`, `Pressed`, `Scrolled`,
`Pinned.ScrolledStyle`, and `Collapsed`, which blends each corner by the header's fraction as it blends a colour.

### D2. A state states the box's own size: `StyleDiff.Width` and `.Height`

`float?` each, in the vocabulary's units. While the state is active the box's own rectangle has that size ABOUT
THE CENTRE of the rectangle layout gave it; what the box holds is laid out in the new rectangle; and nothing
outside the box moves: its parent measures and places it at its resting size, as before. It is to size what
`Transform` already is to position: "anchored at the box CENTER… layout is untouched".

- **The box states BOTH of its sides.** A state's `Width` or `Height` is legal on a box whose own `Width` AND
  `Height` are fixed numbers, whichever side the state changes. The web, the runtime's twin and Photon refuse any
  other box where each realizes it, with one message the vocabulary writes (`StyleDiff.RequireStatedSize(in BoxStyle)`: "A state sets
  Width on a box that does not state both its Width and its Height as numbers: state both, since a state's size
  replaces the box's own and nothing around the box may move"). Why both: a new width can wrap the content again
  and change a hugging height, so the box's room would change and move its siblings, which this decision rules
  out, and the web cannot reserve a height it does not know (D5). One mechanism and one refusal, the same on both
  targets, and no share of a flex line stands for a side.
- **A number, not a `SizeValue`.** Fill and Hug are answers of the layout around the box, which a state's size
  never asks.
- **About the centre, and an edge by a transform.** Material's handle grows about its centre (Compose places it
  at its centre minus half its size). A thumb that widens from the edge it rests against (Flutter's Cupertino
  switch) is the same member with `Transform = Transform2D.Translate(±half the growth, 0)` in the same diff,
  both centre-anchored and paint-only, so no second anchor is stated anywhere.
- **`Collapsed` refuses a size**, where it is written, as it refuses `BorderWidth`: a collapse blends paint on
  every scroll frame, and a size lays the box's content out again. `Scrolled` takes one like any state.

Weighed and not taken: **a scale** (`Transform2D.Scale`) is there already and is not this: it stretches the
corner radii, the border and the content with the box, where Compose measures the content again at the new size
and keeps the icon's own size. **A real layout size** (what a rebuilt `Width` does) moves the siblings, which is
what the issue rules out and what no author read here draws for a state. A group whose pressed member takes
room from its neighbours (Material's button group) is that group's layout, and #2454's.

### D3. The part's look mirrors them, and a part states its own size

- `PartDiff.CornerRadius` (`CornerRadii?`), `PartDiff.Shape` (`ShapeScale?`, the theme's step, as
  `PartStyle.Shape` is beside `PartStyle.CornerRadius`; the corner wins), `PartDiff.Width` and `.Height`
  (`float?`). A nearer diff that names a step and no corner drops the corners under it, which would win over the
  step (`PartDiff.Merge`, as `PartStyle.Merge` does). `PartDiff.Resolve` gains the theme it already takes for colours as what reads the step.
- `PartStyle.Width` and `.Height` (`SizeValue?`, `BoxStyle`'s own type), so a look that states a state's size
  states the size it replaces, and a condition can restate it (Material's selected handle). Two lines leave
  `part-style-mirror.baseline.txt`'s `anatomy`: a part whose size its language states is a look.
- `PartStyle.ApplyTo` sets all of them, and `PartStyleMirrorTests` holds them by reflection, as it holds the rest.

### D4. The shape and the size glide with the box's transition, on the geometry channel

`StyleChannels.Size` is the box's GEOMETRY: its width, height and caps, as today, and now its corners and a
state's size. No flag is added: `All` cannot move (the start), and Material's own motion scheme draws the line
in the same place, a spatial spec being for "animations that may change the shape or bounds". A box that states
no transition, or one without that channel, changes shape and size at once.

- **A corner glides as it is drawn.** Each corner's radius is first held to half the box's shorter side, then
  interpolated, as Compose does. Measured in Chrome 159: a corner written 999 gliding to 8 on a box 40 tall is
  still drawn full at half of a linear glide (its computed radius is 503.5px), and only by 99 percent is it
  17.91px; the same box written 20 is at 14px at half.
- **A glide reversed mid-flight starts from what is drawn**, which `TransitionClock` and a CSS transition both do.
- **Less motion.** A person who asked for less motion sees the state's shape and size at once, on both targets.
  Photon's clock already snaps every channel. The web writes no rule of this change's own: every time the SDK
  writes in a transition carries `var(--eq-motion)`, which the sheet sets to 0 under the setting (#2673, #2719),
  and `border-radius`, `width` and `height` take their time from the same writer.
- **What it glides ON is the transition's motion**, a duration and a curve today. Material's two motions here are
  springs. A spring is #341's and a role that may be one is #2465's (`docs/design-systems/2450-…`, G10), both
  before #1045, and this design adds nothing to wait for: the same two members glide on whatever the box's
  transition states.

### D5. The web

- **A corner** is `border-radius` in the state's rule, with `border-radius` among the geometry channel's
  transition properties. Where a diff of the box states corners and the box states its height or its width, the
  realizer writes every radius held to half the shorter side the box can have while the look it belongs to is in
  force, so the browser interpolates the drawn radii: at rest the box's own sides, and in a state's rule, on each
  axis, the side that state states or the box's where it states none, and every side a state in force with it lays
  (one over it in the cascade always, one under it only where it states none). CSS draws a radius no larger than
  half the side it has, so one held long is drawn right and one held short is not. A state that changes the size and states no corners writes the box's corners held to
  its own sides, unless a state below it in the cascade states corners, whose rule then stands. Photon holds each
  look the same way (D6).
- **A size** is written as two elements, for a box that states one in a state and for no other: a SLOT of the
  box's resting size, which takes the box's place in layout (its flex share, its `Positioned` insets, its
  alignment), and the box itself, centred in the slot (`position: absolute; left: 50%; top: 50%;
  translate: -50% -50%`), whose `width` and `height` the state's rule sets, each as what it adds to the resting
  side (`calc(100% + 12px)`). Measured in Chrome 159: inside a
  block in normal flow and inside a flex row, a box that rests at 16 and is 28 under the state is drawn at
  144,14 to 172,42 where it rested at 150,20 to 166,36 (the same centre), its parent and its siblings do not
  move, an 8 by 8 child centred in it stays centred, and half way through a linear glide it is 22 by 22. With
  the box's own `transform: scale(1.5)` it is 42 by 42 about the same centre: `translate` and `transform`
  compose.
- At rest the box takes the slot's size (`width: 100%; height: 100%`), and the caps of a `Fill` stay on the
  slot, so what a parent does to the slot (a stretch, a flex share) reaches the box as it would with no slot
  between them.
- **The resting size glides on the slot.** The slot carries the box's transition for the size properties alone,
  and the box fills it. A state's side written over the slot adds up with that glide, as Photon's two tracks do: a
  length there glides toward a 100% that is gliding too, and a handle released from 28 as it is turned on would
  fall under the 24 it ends at (to 23.5 on a linear glide).
- **Photon keeps one rectangle.** The node is measured at its resting size, which is what its parent places, and
  its rectangle becomes the state's once every ancestor is placed. A header's scrolled look that sizes a box is
  read, at measure time, from where its view was scrolled to.
- **Why a slot and not negative margins**, which need no element. Measured: a box written `width: 28px;
  margin: -6px` in a block parent in normal flow moves the PARENT (drawn at 14 and 28 tall where it rested at
  20 and 16 tall), because a vertical margin collapses through a block; inside a flex or a flow-root parent it
  does not. A box cannot count on its parent (the start), so the mechanism is the box's own. Material Web does
  the same: a container that centres the handle.
- The slot is no surface. Every rule that reaches a control's surface (the focus ring's, the default press
  transition's, `.eq-pressable > :first-child`, and the lift that brings a child above the hit slop) reaches
  THROUGH it to the box, written for the slot's class on both producers, so the ring is drawn round the box's
  drawn rectangle and never round its resting one.
- No JavaScript: each is a rule under the state's family selector, as every member of a diff is. First paint and
  hydration are equal: the slot is in the markup both producers write, state or no state.
- **Cost.** One declaration per member per state in the page's atomic sheet, deduplicated like every other; one
  extra element for each box that states a size in a state (a handle, a thumb), and none for any other box.

### D6. Photon

- **The control's states reach layout.** One type answers "which states is this box drawn in" for both walks
  (`ControlStates`, in `eQuantic.UI.Native.Framework`): the nearest control's scope, the host's tracking and a
  `Simulated` node's picture, which `EmitVisitor` computes alone today. `MeasureVisitor` asks it for a box that
  states a size in a state; `EmitVisitor` asks it for everything it asks itself today. One implementation, so the
  two walks cannot disagree, and #2602 adds its node to one place.
- **A size.** `MeasureBoxUnderItsLook` answers its parent the resting size, measures the box's content in the
  state's size (glided on the geometry channel, a track of its own beside the rebuilt size's), and gives the
  node the state's rectangle about the resting rectangle's centre. Hit regions and semantics follow the node's
  rectangle, as they follow a transform.
- **A corner.** `EffectiveStyle` lays the state's corners over the box's, and the chrome draws radii the clock
  resolved, one track per corner, each held to half the shorter side of the rectangle of that frame. The fill,
  the border, every shadow and the clip read the same four numbers. No shader changes.
- **Cost.** A state change already draws the frame again, layout included (`Realize` measures and emits every
  frame it is asked for). A box with a state's size adds one measure of its own content at the new size, and a
  glide keeps frames coming while it runs, as any transition does.

### D7. An email

An email draws no state (`docs/design-systems/2451-…`, section 5): one line of its baseline, as for every member
of a diff.

### D8. What each language states with it

| | Material 3 (Compose's tokens, 41.1.19) | Fluent 2 | Apple |
|---|---|---|---|
| A pressed button's shape | `PressedContainerShape`: `CornerSmall` (8) for the 32 and the 40 high, `CornerMedium` (12) for the 56, `CornerLarge` (16) for the 96 and the 136, from a round shape of `CornerFull` | none | not published |
| A selected button's shape | `SelectedContainerShapeRound` and `…Square`, per size | none | not published |
| A handle's size | 16 unselected, 24 selected or holding an icon, 28 pressed (and dragged, in Compose), in a 52 by 32 track with a 2 outline | none: the thumb only moves | Apple publishes no number; Flutter's Cupertino switch widens the thumb by 7 from its resting edge |

`MaterialTheme` states the pressed shape in this slice, for the size its ladder draws today:
`Container = new() { All = new() { Pressed = new() { Shape = ShapeScale.Small } } }` laid in its recipe, and
`MaterialButtons.Elevated` the same. The other four sizes' pressed shapes are slice 4's (#2570), which makes a
rung state its shapes. The switch's handle is drawn from its tokens by a sample composed of the vocabulary and by
the goldens here, and the catalog's `Switch` takes it in #2572, with its other parts.

What that ladder gives a container today: `MaterialTheme` states no button height, so it is `Sizing`'s, 32, 40,
48 and 56 (26, 32, 40 and 48 compact), and its radius is 999 at every rung, so the resting corners a pressed one
glides from are half its height, 20 at the default size.

The expected numbers of the tests: a box 40 high and full at rest is drawn with corners of 20, and of 8 pressed;
half way through a linear glide, 14. A handle of 16 is 28 pressed about the same centre, and 22 half way; its
8 by 8 child keeps its centre. The track and the handle's siblings keep every coordinate.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| A state's corners | `border-radius` in the state's rule, the drawn radii written | radii resolved per frame, held to the rectangle | none | `StyleCoverageSuite` (#2527) enumerates `StyleDiff` by reflection and fails on each of the three members until the web, the twin and Photon draw it |
| A state's size | the slot, and `width` and `height` in the state's rule | the resting size to the parent, the state's rectangle to the box and its content | none | the same suite; a cross-pin of the handle's rectangles on both targets, at rest, pressed and half way |
| The glide | the geometry channel's properties; less motion is the SDK's one rule (#2673) | the clock's tracks | none | a frame half way on Photon; the computed values half way in a browser; Photon's under less motion |
| A box that does not state both sides | refused | refused | not asked: it draws no state | one test per realizer, reading the vocabulary's message |
| The ring of a sized surface | round the box inside the slot | round the frame's rectangle | none | a focused control whose surface a state sizes draws the ring round the box's drawn rectangle |
| The part's look | none of its own: `ApplyTo` answers a `BoxStyle` | the same | the same | `PartStyleMirrorTests`; `ThemeSlotsTests` (every member crosses and merges) |
| Material's pressed button, and the handle | a golden each, with the token's number asserted beside it | the same | none | the assertions of D8 |

**What is not held.** Corners are held only where the box states a side AND a look of it names corners, on both
targets, from one file (`src/Shared/StateCorners.cs` and its twin). Any other box keeps its radii as written, and
each target holds them where it draws: a box that states neither side and whose corners a state changes
interpolates the written radii, so a change from a full corner shows at the end of the glide (the measurement of
D4). On the web nothing could hold it, since CSS has no unit for "half this box's side" that interpolates against a
length. The ladder's line is that box alone: the catalog's controls state their height, and so does any box a state
sizes.

## The surface that moves

- `eQuantic.UI.Primitives`: `StyleDiff.CornerRadius`, `.Width`, `.Height` and `StyleDiff.RequireStatedSize`;
  `PartDiff.CornerRadius`, `.Shape`, `.Width`, `.Height`; `PartStyle.Width`, `.Height`. `PartDiff.Resolve`
  reads the theme's shape. Nothing goes from it.
- `eQuantic.UI.Native.Framework` (experimental): `ControlStates`, `ControlScope`, `ActiveStates`,
  `LayoutContext.States`, and `GlideChannel.StateWidth`, `.StateHeight` and `.Corner`.
- `eQuantic.UI.Native.Components` (experimental): one public signature goes. `PhotonRealizer.Realize` gains a
  `heldControlAt` parameter, which #2602 of the same pull request needs, so the shape without it is removed.
- `eQuantic.UI.Material`: no name; its buttons' pressed shape.
- The runtime's twins: `shared/nodes.ts`, `shared/style-atomizer.ts`, `shared/lowering/styles.ts`,
  `shared/theme-slots.ts`, the generated design system.
- `enum-values.baseline.txt`: no line moves. The developer surface outside C#: nothing.
- What an app meets: nothing to change. A box under `TransitionSpec.All()` or one that names `StyleChannels.Size`
  now glides a corner that a rebuild changed, where it snapped.

## The branches in flight

- **#2528** (`origin/feat/a-fill-is-a-brush`): `StyleDiff.Background` is a `Brush` and `PartDiff.Background` a
  `ThemeBrush`. No member here reads a fill. Whichever lands second adds its lines to `IsEmpty`, `Over`,
  `LaidOver`, `PartDiff.Merge` and `PartDiff.Resolve`, which both edit.
- **#2482 and #712** (`origin/feat/a-shadow-and-a-border-as-their-author-states-them`, designs only): a state's
  border "is drawn in the room the resting border keeps" and never moves layout, the rule a state's size follows
  here. The border's band and every shadow of the list read the box's radii and its rectangle, so a state's
  corners and size reach them with no further member.
- **#2602**: lands after this, and adds its node to `ControlStates`.

## Gaps this found, each for another slice

| The gap | Evidence | Where it closes |
|---|---|---|
| A box glides every channel on ONE motion | Compose glides a button's state layer in 15 ms, linear (`Ripple.kt`), its shape on a spring of 1.0 and 1600, and a switch's handle on one of 0.9 and 1400; `BoxStyle.Transition` is one `TransitionSpec` | #2728, under #2451, before #1045: a box's transition states a motion per channel |
| The motion is a duration and a curve | the two springs above | #341 and #2465, as #2450's plan has it (G10) |
| The web glides a box's transitions under less motion, and Photon snaps them | `ThemeStylesheet.cs`; `TransitionClock.Resolve` | #2673, fixed by #2719: a transition the SDK writes takes no time in a browser under the setting (Fluent does the same: `transitionDuration: '0.01ms'`). This change writes no rule of its own |
| A pressed member of a group takes room from its neighbours | Compose's button group | #2454, as that group's layout |
| A corner's profile under a state | #346 gives `CornerRadii` a profile | #346 settles whether two profiles glide; a state's corners take the box's profile until then |

## Measured, and not

Measured, in Chrome 159.0.8154.113, headless, from three pages written for it (2026-12-22): the corner glide of
D4; the slot and the negative margin of D5; that `translate` and `transform` compose. Read in source, each file
downloaded on 2026-12-22: everything under "Prior art".

Not measured: anything on Photon or on a device, and no build was run (task group 1 is the measurement on
Photon's Reference backend). Not read: `m3.material.io` (its states page answered a title and no content), so
what Material's specification says of the morph's motion is unverified and Compose's source is what stands.
Compose's `Button` morphs only through the overload that takes `shapes`; that the token files state a pressed
shape for every size is what this package follows.

Measured by the build (2026-12-24), on Photon's Reference backend: Material's buttons, whose resting corners were
999 and are now written held at 20, draw the goldens of rest, hover and focus taken before this change with no
pixel past the tolerance. In a browser, `control-states.spec.ts` reads the handle half way and at its end, its
slot and its track unmoved, the corner half way and the ring of a sized surface, in Chrome and in Firefox. Not
measured: Safari, the composition of `translate` with `transform` in a second engine, and nothing on a device.

Measured on a Linux runner (2026-12-25): the switch's track, handle and siblings stand on the same rectangles at
rest, pressed and pictured in `control-states.spec.ts`, in Chromium and Firefox, and in `StateShapeNativeTests`. Not
measured: Safari. Nobody drove `/control-states` in the macOS shell.

## Settled

1. **The estimate is 8**, where the plan gave 5: the control's states reach Photon's layout, and the web gains the
   slot and its twin.
2. **`Width` and `Height` are the names**, the box's own members', as every member of a diff has.
3. **The geometry channel stays `StyleChannels.Size`.** A member of the vocabulary's enums is never deleted or
   moved (`EnumValueAbiTests`), and a rename deletes one. Its summary says what it covers.
4. **#2602 lands in the same pull request**, after this change's commits.

## Sources, each read on 2026-12-22

- Compose Material 3, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `Switch.kt`, `Button.kt`, `internal/AnimatedShape.kt`, `MotionScheme.kt`, and under `tokens/`:
  `SwitchTokens.kt`, `ButtonXSmallTokens.kt`, `ButtonSmallTokens.kt`, `ButtonMediumTokens.kt`,
  `ButtonLargeTokens.kt`, `ButtonXLargeTokens.kt`, `ShapeTokens.kt`, `StandardMotionTokens.kt`,
  `ExpressiveMotionTokens.kt` (each `// VERSION: 41.1.19`)
- Compose foundation, `RoundedCornerShape.kt` and `CornerSize.kt`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/foundation/foundation/src/commonMain/kotlin/androidx/compose/foundation/shape/>
- Compose's ripple, `Ripple.kt`:
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material/material-ripple/src/commonMain/kotlin/androidx/compose/material/ripple/Ripple.kt>
- Flutter, `switch.dart`, `button_style_button.dart`, `material.dart` and `constants.dart`, under
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>
- Material Web, the switch's handle:
  <https://raw.githubusercontent.com/material-components/material-web/main/switch/internal/_handle.scss>
- Fluent UI React v9, the switch's styles:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-switch/library/src/components/Switch/useSwitchStyles.styles.ts>
- .NET MAUI, visual states: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/visual-states?view=net-maui-10.0>
- MDN, `border-radius` and `linear()`:
  <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/border-radius>,
  <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Values/easing-function/linear>

Not reached: <https://m3.material.io/foundations/interaction/states/state-layers> (a title and no content) and
<https://www.fluentui-blazor.net/DesignTokens> (no content).
