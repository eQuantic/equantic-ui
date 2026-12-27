# Tasks

The order is the measurement, the flex's negative gap with both realizers and the twin, the slot and its crossing,
the two components, Photon's theme and the handoff, Material's, the proof on both targets, the documentation.
`design.md` names each type and why. Read `.github/instructions/vocabulary.instructions.md` and
`runtime.instructions.md` first. Every build and suite runs through the host's lock,
`python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly as given.

The slice starts after #712, #2569 and #2570 are on `main`. Beyond group 2 no realizer changes: a change to
`WebRealizer`, `shared/lowering` or the native framework's layout there is a sign the design was left.

## 1. Measure what the design rests on

- [x] 1.1 Pin the start on the branch as cut: the variant matrix, the parity fixture, the transpiled pins,
      `ThemeBridgeTests`' and `ThemeSlotsTests`' pins, and the census's lines for the two components. Keep the
      outputs.
- [ ] 1.2 In Compose's Material 3, five long labels in a `SingleChoiceSegmentedButtonRow` 390dp wide: whether a
      label is cut, breaks onto lines inside its segment, or overflows. A photograph and the tree's sizes.
      Read in the source and not run: no Android toolchain here. No photograph, no tree sizes.
- [x] 1.3 A `Row(gap: -1)` of three bordered boxes, fixed and flexible, left to right and right to left, on the web
      and on Photon today: where each box starts, and which is drawn over which.
- [x] 1.4 A box whose `Width` a rebuild changes, under a transition that names `StyleChannels.Size`: whether it
      glides on both targets.
- [x] 1.5 Whether `CornerRadii`'s corners follow the reading direction on both targets: a box with one round corner
      drawn right to left.
- [x] 1.6 A hugging control (`Stretch = false`) wider than what holds it, today, on both targets.
- [x] 1.7 An `IconGlyph` in a slot record: whether `ThemeBridge` and the twin carry one as a node does.
- [x] 1.8 The owner's answers to `design.md`, Open 1 to 7, written there.
- [x] 1.9 Proof: each of 1.2 to 1.7 is a paragraph in `design.md` under a "Measured" heading, with the page or the
      test that showed it kept on the branch.

## 2. A flex's gap below zero (only what 1.3 found missing), C# and its TypeScript twin in the same commits

- [x] 2.1 The web realizer and `shared/lowering`: a negative gap as a start margin on each child after the first, on
      the main axis, mirrored by the direction; a wrapped flex within each line.
- [x] 2.2 Photon's flex layout: the same arithmetic, and the row's own size less the overlaps.
- [x] 2.3 Proof: the cross-pin of the spec's three scenarios on both targets; each fails with the gap held to zero.

## 3. The slot

- [x] 3.1 `SegmentedOverflow`; `StepperParts` with its `Merge`; `SegmentedTheme` as `design.md` D1 writes it; the
      nine members go. Every construction in `src`, `tests`, `samples` and the templates moves by the proposal's
      lines.
- [x] 3.2 `ThemeBridge` and `shared/theme-slots.ts`: the record crosses member by member, the glyph included; the
      enum's union is generated.
- [x] 3.3 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff: nine
      `*REMOVED*` pairs under `SegmentedTheme` and no other removal.
      Besides the nine, the removals `design.md` adds by name: `CornerRadii`'s four corners, and `Flexible`'s constructor
      and factory, widened.
- [x] 3.4 Proof: `ThemeSlotsTests` holds every member to its form and its `Merge`; `ThemeBridgeTests`' pin moves by
      the slot alone, read line by line; `EnumValueAbiTests` gains one enum and changes no line.

## 4. The components

- [x] 4.1 `SegmentedControl`: the track and each segment from their parts, laid in D1's order; the row's `Gap`,
      `Wrap` and `RunGap` from the slot; the selected mark's box; each part's disabled look. It writes no colour, no
      role, no transition and no opacity of its own.
- [x] 4.2 `Stepper`: its container, its buttons and its value from `StepperParts`.
- [ ] 4.3 Proof: under `PhotonTheme` the variant matrix, the transpiled pins and the parity fixture do not move (a
      line that moves is a defect); the accessibility tree and the arrow keys of the control under `Truncate` and
      `Wrap` on both targets, the spec's three scenarios, each failing when the handler's order follows the lines'
      geometry instead of the segments' order.
      The cells' classes moved where a corner mirrors (the slider's track) and where a hugging control is capped. Segment
      order and line order are the same in a row wrap, so no handler can follow one and fail the other.

## 5. Photon's theme and the handoff

- [x] 5.1 `PhotonTheme.Segmented` as `design.md` D7 writes it, the stepper's parts included;
      `docs/design/tokens.json` gains the recipes, and `HandoffTokenPinTests` holds them.
- [x] 5.2 The census: no line of `SegmentedControl`, `Stepper` or `SegmentedTheme` but kept ones; it draws the cells
      of the spec.
      Measured by a census of the two components alone: the whole census runs in the Linux proof.
- [ ] 5.3 Proof: the census passes, and fails when `SegmentedControl` writes a colour (the spec's scenario).
      Not run: a census writes for twelve minutes on this host.

## 6. Material's segmented button (after #2571 for the 18dp check)

- [x] 6.1 Read the token file again at the version #1045 pins, and write every value of `design.md` D7's table with
      the file and the constant beside it in a comment. State `Overflow` by what 1.2 found.
- [ ] 6.2 Proof: the golden of the design's table compared on both targets, with a pixel asserted on each seam, each
      outer corner and the check, left to right and right to left; the same screen in Compose photographed beside
      it, the differences listed and each explained or filed.
      Held by assertions on rectangles, corners and the mark on both targets (both directions on the web) and by the
      pixels of seams, outer corners and check on Photon; no golden image shared by both, and no Compose photograph.

## 7. Cura's filters, and the sample

- [x] 7.1 The sample's `/segmented` page: a thumb over a track, joined segments, and Cura's five filters at 390
      under `Wrap`, under the theme switcher.
- [ ] 7.2 Proof: the page in a browser and in the Photon desktop shell, side by side, captured; the five segments'
      tops and the track's height read on both.

## 8. Documentation

- [x] 8.1 The wiki, in its five languages, on a branch named as this one: Fields and Styles gains "A segmented
      control's parts, and what it does when its segments do not fit", under the version mark of the release it
      ships in; Upgrading gains the migration lines.
- [x] 8.2 `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`: slice 8 as delivered, C7's
      sentence on the selection mark corrected, rows for G1 to G5. A ledger entry under `docs/ledger/`.
- [x] 8.3 The company site (`../equantic-web`, `origin/main`): search `src/` for `SegmentedTheme`,
      `SegmentedControl` and the members that go, and say in the pull request's body what was found.
- [ ] 8.4 Proof: the docs guards pass against the wiki branch; `./scripts/check-openspec.sh` passes; the change is
      archived before the merge.
