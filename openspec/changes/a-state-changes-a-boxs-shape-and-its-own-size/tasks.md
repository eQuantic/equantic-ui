# Tasks

The order is the measurement, the vocabulary, the web with its TypeScript twin, Photon, the part's look and the
themes, the proof on both targets, the documentation. `design.md` names each type and why. Read
`.github/instructions/vocabulary.instructions.md`, `runtime.instructions.md` and the native track's first. Every
build and suite runs through the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly
as given.

The slice starts after #2568 is on `main`. Where #2528 (a fill is a brush) or #712 (a border is one value) has
landed first, the diff's other members have the types those gave them, and nothing here reads them.

## 1. Measure what the design rests on

- [ ] 1.1 Pin the start: run the style coverage suite, `PartStyleMirrorTests`, the transpiled pins and the
      component parity fixture on the branch as cut, and keep the outputs.
- [ ] 1.2 Photon's Reference backend, before any edit: a box 40 high with corners of 999 beside one with
      corners of 20, read back pixel for pixel. They must be the same picture (the engine holds a radius to half
      the shorter side). If they are not, bring it back before group 4.
- [ ] 1.3 What `ControlMetrics` and `MaterialTheme`'s ladder give a button's container today (its height and its
      radius at each size), written in `design.md` under D8, so the goldens of 6.3 state the resting corners
      they glide from.
- [ ] 1.4 Repeat the three Chrome measurements of `design.md` in a second browser engine the machine has
      (Safari): the corner half way, the slot, and `translate` with `transform`. Write the numbers beside
      Chrome's.
- [ ] 1.5 Proof: each of 1.2 to 1.4 is a number in `design.md`, under "Measured, and not".

## 2. The vocabulary

- [ ] 2.1 `StyleDiff.CornerRadius`, `.Width`, `.Height`, in `IsEmpty`, and `StyleDiff.RequireStatedSize(in
      BoxStyle)`, which refuses a state's size on a box that does not state both its sides as numbers, with the
      one message. `BoxStyle.Collapsed` refuses `Width` and `Height` where it is written.
      `StyleChannels.Size`'s summary says geometry: the width, the height, the caps and the corners.
- [ ] 2.2 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff.
- [ ] 2.3 The style coverage suite's stage box states both its sides (`tests/Shared/StyleStage.cs`, and
      `StyleSample.cs` and `StylePath.cs` where a sample needs it), so each size is enumerated in a box that may
      state it.
- [ ] 2.4 Proof: the suite fails on exactly three members for the web, the twin and Photon, and on nothing
      else; `EnumValueAbiTests` passes with no line changed.

## 3. The web, and its twin in the same commits

- [ ] 3.1 `DiffDeclarations` and `diffDeclarations`: a state's `border-radius`, `width` and `height`; `ApplyDiff`
      for a pictured state; `LaidOver`.
- [ ] 3.2 The drawn radii: where a diff of the box states corners and the box states a side, every radius the
      box writes, at rest and in each state, is held to half the shorter stated side.
- [ ] 3.3 The slot: a box that states a size in a state lowers to a slot of its resting size holding the box,
      centred. The slot takes what the box's parent sets on its child; the box keeps its classes, its states and
      its children. The focus ring, the default press transition and the lift reach the box through it. The same in
      `shared/lowering`.
- [ ] 3.4 `TokenCss.TransitionProperties`: `border-radius` on the geometry channel. No rule for less motion here:
      #2673's covers it, and this change merges after it.
- [ ] 3.5 The refusal of 2.1, called where a box is lowered, on both producers.
- [ ] 3.6 Proof: the suite passes for the web and the twin; the hydration contract's suite passes on a page with
      a sized state; a browser test reads the handle's rectangles at rest, pressed and half way, and its
      siblings', and the computed `border-radius` half way; a focused control whose surface a state sizes draws
      its ring round the box's drawn rectangle.

## 4. Photon

- [ ] 4.1 `ControlStates` in `eQuantic.UI.Native.Framework`: the nearest control's scope, the host's tracking
      and a `Simulated` picture, moved out of `EmitVisitor` and `PressScope`, which ask it. No behaviour moves:
      the native suites pass unchanged before 4.2.
- [ ] 4.2 `PhotonRealizer.Realize` hands it to layout. `MeasureBoxUnderItsLook` answers the parent the resting
      size, measures the content in the state's size and gives the node the state's rectangle about the resting
      centre, glided on the geometry channel on tracks of its own.
- [ ] 4.3 `EffectiveStyle` and `Over` lay the state's corners; the chrome resolves one track per corner, held to
      the frame's rectangle; the collapsed look blends corners.
- [ ] 4.4 The refusal of 2.1, called where a box is measured.
- [ ] 4.5 Proof: the suite passes for Photon; a frame at 0, 50 and 100 ms of a linear 100 ms glide draws the
      handle at 16, 22 and 28 and corners of 20, 14 and 8, read from the Reference backend; the same frames
      under less motion draw the end state; the hit region of the handle's control has not moved.

## 5. The part's look, and Material

- [ ] 5.1 `PartDiff.CornerRadius`, `.Shape`, `.Width`, `.Height`, in `Merge` and `Resolve`; `PartStyle.Width` and
      `.Height`, in `Merge` and `ApplyTo`. Two `anatomy` lines leave `part-style-mirror.baseline.txt`.
- [ ] 5.2 Their forms in `ThemeBridge.SlotValue` and their twins in `shared/theme-slots.ts`; the pinned JSON
      regenerated and read.
- [ ] 5.3 `MaterialTheme`'s button recipes and `MaterialButtons.Elevated` state the pressed shape of D8, and a
      transition over the geometry channel. The package's completeness test still holds.
- [ ] 5.4 Proof: `PartStyleMirrorTests` and `ThemeSlotsTests` pass; the variant matrix's pins under `PhotonTheme`
      do not move.

## 6. The proof on both targets

- [ ] 6.1 A cross-pin: the handle's and its siblings' rectangles, at rest, pressed and pictured, equal on the web
      and on Photon.
- [ ] 6.2 A sample screen in `samples/DefaultUIDashboard` and its native head: Material's switch composed of the
      vocabulary (a 52 by 32 track, a handle of 16, 24 and 28) and a button that morphs, driven by hand in a
      browser and in the macOS shell.
- [ ] 6.3 Goldens of Material's pressed button and of the pressed handle on both targets, each with the token's
      number asserted beside it.
- [ ] 6.4 Each fix proved as `docs/PROVING.md` says: every new test fails without its change and with the most
      plausible wrong one (the radius interpolated as written; the size applied to layout; the centre taken
      from the box's start).

## 7. The documentation

- [ ] 7.1 The wiki, in its five languages, on the branch named like this one: Fields and Styles ("A style of
      your own"), a marked subsection for a state's shape and size; Interaction and Accessibility where a
      state's diff is listed. Upgrading: what glides now under `StyleChannels.Size`.
- [ ] 7.2 `docs/ELEMENT-TREE-PLAN.md` 3.10 and `docs/design-systems/2452-…` as this change left them, corrected
      for what the build measured. One entry under `docs/ledger/` citing #2569.
- [ ] 7.3 The served runtime's delta under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`.
- [ ] 7.4 The company site (`../equantic-web`, `origin/main`) searched for `StyleDiff`, `Pressed =` and
      `StyleChannels`; the pull request's body says what was found.
- [ ] 7.5 Proof: `WikiVersionMarkTests`, `DocsIndexTests` and `./scripts/check-openspec.sh` pass; archive the
      change with `openspec archive a-state-changes-a-boxs-shape-and-its-own-size --yes` before the merge.
