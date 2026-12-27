# Proposal

Closes #2728 and #3012, two slices of feature #2451 (`docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`,
row H22) under epic #1035. Material's fields (#815, group 8 of `a-text-field-takes-every-parts-look-from-the-theme`,
gaps G5 and G6) and the measure of Material against Compose (#1045) are written on it.

## Why

A box states one motion for everything that glides in it, and the same one whichever way it goes. The design languages
state neither. Read in their sources on 2026-12-26: Compose's Material 3 fades a state layer in 15 ms, linear, and in
45 ms where the state is a focus, raises a button in 120 ms on one curve and lowers it in 120 ms on another, morphs the
same button's shape on a spring of damping 1.0 and stiffness 1600, glides a field's border colour on one spring and its
width on another, and fades a placeholder in on a slow spring and out on a fast one. Fluent 2 grows an input's focus
line in 200 ms and takes it away in 50. With one `TransitionSpec` a theme that gives the shape its motion gives the
hover's colour the same one (`MaterialButtons.Morph` states `Colors | Size` at 100 ms for both), and nothing can say
that the way in differs from the way back.

## What Changes

- **A transition states a motion per channel.** A `TransitionSpec` holds further entries, each with its own channels,
  duration, delay and curve, written `first.And(next)`. Where two entries name a channel the later one wins, so
  `TransitionSpec.All().And(TransitionSpec.Colors(15))` is one motion for everything and another for the colours. A
  channel no entry names changes at once, as today, and `TransitionSpec.Snap()` says so on purpose.
- **The corners have a name of their own.** `StyleChannels.Corners` is appended: the corners alone, which
  `StyleChannels.Size` and `All` go on covering. The six first members are the families, and every number a box glides
  belongs to one of them, so a channel added later glides under `All` the day it is added.
- **A state states the motion into it.** `StyleDiff.Transition` and `PartDiff.Transition`: laid over the box's own
  channel by channel while the state holds, as every other member of a diff is. A change glides on the motion of the
  look it ARRIVES at, whether a state or a rebuild brought it: into a state on the state's, back to rest on the box's,
  from one state into another on the second one's.
- **Looks merge their motions channel by channel.** `PartStyle.Merge` and `PartStyle.ApplyTo` lay a transition over
  the one beneath it entry by entry, where they replaced it whole, and `PartDiff.Merge` does the same for its new
  member: a theme that states the colour's motion over a base that states the shape's keeps both.
- **A glide turned round half way takes the part of its time it has gone**, on Photon as in a browser. Measured: a
  100 ms way back turned at a quarter of the way in takes 25 ms in Chromium 145 and in Firefox 146, and Photon's clock
  restarted the whole 100.
- **`MaterialTheme`'s buttons state Compose's own values** where a duration and a curve can: the state layer's 15 ms and
  45 ms, linear, and the elevation's 120 ms on its two curves, each apart from the shape's.

What changes for a developer: nothing an app already writes stops compiling, and a box that states one motion draws
what it draws today, the same bytes on the web. What an app may meet: a part look that stated a transition over a box
that stated another now adds to it, where it replaced it (`TransitionSpec.Snap().And(mine)` replaces it again); a
reversed glide on Photon is shorter, as it always was in a browser; the width and the height of `MaterialTheme`'s
buttons no longer glide; the delay of an `Anchored` or `Overlay` motion is applied on the web, where it was dropped;
and a list whose entries all snap writes `transition: none`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `motion`: a transition's entries and which one a channel takes; the families of channels; the look arrived at; a
  glide turned round; what an email draws.
- `interaction-states`: a state states the motion into it; several states at once; what the web writes for it.
- `theme-slots`: a part look and its diffs merge their transitions by channel; Material's buttons' motions.

## Impact

- **Public surface** (`eQuantic.UI.Primitives`): arrive `TransitionSpec.Others`, `.And`, `.Merge`, `.MotionOf` and
  `.Snap`, `StyleChannels.Corners`, `StyleDiff.Transition`, `PartDiff.Transition`. Nothing leaves.
  `TransitionSpec`'s equality becomes the equality of its entries.
- **Realizers**: the web realizer and its TypeScript twin (`TokenCss`, `WebLoweringVisitor.Containers`,
  `lowering/styles.ts`, `lowering/containers.ts`, the theme's JSON in `ThemeBridge` and `theme-slots.ts`), Photon's
  measure and emit walks and `TransitionState`. An email is drawn once and states no motion.
- **eQuantic.UI.Material**: `MaterialButtons`.
- **The developer surface outside C#**: nothing.
- **What it leaves named and unbuilt**: a motion that is a spring (#341, #2465), which the entries take without another
  change of shape; the motion out of a state by the state LEFT; a border's width, which glides on neither target; the
  ripple. `design.md` gives each its evidence and what closes it.
- **Principles**: `docs/PRINCIPLES.md` 4 (written once, realized per target, held by `StyleCoverageTests`), 5 (no
  target's word: a channel is named for what glides, never for a CSS property), 6 (Flutter first), 13 (the merge
  changes and no member stays to keep the old one) and 14 (the four gaps are reported, not worked around). It bends
  none.
