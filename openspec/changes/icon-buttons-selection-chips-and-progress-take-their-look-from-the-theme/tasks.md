# Tasks

The order is the measurement, the vocabulary every group shares with its TypeScript twin, then three groups that
each take a part of the family from its slot to its proof on both targets, then the census and the documentation.
`design.md` names each type and why. Read `.github/instructions/vocabulary.instructions.md` and
`runtime.instructions.md` first. Every build and suite runs through the host's lock,
`python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly as given.

The slice starts after #2570 is on `main`. Groups 3, 4 and 5 are separable: if the owner cuts the slice in three
(`design.md`, Open 1), each is a pull request with groups 1 and 2 in the first, and the delta's requirements divide
by component. No realizer changes in this slice: a change to `WebRealizer`, `shared/lowering` or the native
framework's layout is a sign the design was left.

## 1. Measure what the design rests on

- [ ] 1.1 Pin the start on the branch as cut: the variant matrix's files of the nine components, the component
      parity fixture, the transpiled pins, `ThemeBridgeTests`' pins and the family's census baseline.
- [ ] 1.2 A state layer and layout, on the web and on Photon, before any edit: a `Row` holding a `Stack` of an
      18 by 18 box and a 40 by 40 box positioned at −11 on each axis, beside a label. The row's height, the
      label's rectangle and the stack's are read with and without the larger box, and must be the same.
- [ ] 1.3 A box inside a `Draggable`, while it is dragged, on both targets: does it show its `Pressed` look? Write
      the answer in `design.md` under "Measured, and not". It decides whether Material's slider handle narrows
      during a drag in this slice or with #2481.
- [ ] 1.4 Read whole, and write under "Sources" with the day: Compose's `Slider.kt` for the tracks' inner corner
      and the gap, `Chip.kt` for each chip's paddings, `ProgressIndicator.kt` for the gap, the stop and the
      indeterminate durations, and `PullToRefresh.kt`. A number this change states for `MaterialTheme` that is
      in none of the files read is not stated.
- [ ] 1.5 The theme's JSON in bytes under `PhotonTheme` and `MaterialTheme`, and the frame of a gallery of the nine
      components in `PerfHarnessTests`, before any edit.
- [ ] 1.6 Proof: each of 1.2 to 1.5 is a number or an answer in `design.md`; 1.2 is a test on the branch.

## 2. The vocabulary the three groups share, C# and its twin in the same commits

- [ ] 2.1 The rule that lays one table of looks over another, written once where `VariantStyles` has it, and called
      by `VariantStyles`, `SizeStyles` and the two tables of 2.3. `NoRepeatedCodeTests` passes with no new pair.
- [ ] 2.2 `ThemeColor.MidpointWith(ThemeColor)`: its node, its resolution leg by leg, its form in the theme's JSON,
      `ThemeColor.midpointWith` in `shared/theme-slots.ts`, and its hydration beside `Over`'s.
- [ ] 2.3 `IconButtonKind` and `ChipKind` move to `eQuantic.UI.Primitives`, their values unchanged.
      `IconButtonStyles` and `ChipStyles`, each with `All`, a member per kind, `Of`, `LookOf`, `Merge` and
      `Every`, and a test that holds each to its enum.
- [ ] 2.4 A `MotionSpec` as a slot's leaf: its form in `ThemeBridge.SlotValue`, its reader in the twin, and its
      second values in the census's `SlotLeaf`.
- [ ] 2.5 An empty `PartDiff` crosses as an empty object and is read back as one, not as none: a part whose
      `Disabled` is empty is drawn as at rest in the browser as on the server.
- [ ] 2.6 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff.
- [ ] 2.7 Proof: `ThemeColor`'s tests hold `MidpointWith` to `ColorToken.MidpointWith` for each leg, More legs
      included, and fail with the plausible wrong one (a midpoint of the standard legs alone);
      `EnumValueAbiTests` passes with the two enums under their new names and no value changed; `ThemeSlotsTests`
      and the runtime's suite (`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`) pass.

## 3. The icon button and the chip

Delivered by `an-icon-button-and-a-chip-take-their-look-from-the-theme` (#2997), with what group 2 needed for them: 2.1,
2.2 and 2.3. What is left of groups 1 and 2 belongs to the slices that read it: 1.2 and 1.3 and the `StateLayer` part to
#2998, 2.4 (a `MotionSpec` leaf) to #2999, 2.5 (an empty `PartDiff`) to #2998, which is the first to state one.

## 4. The checkbox, the radio, the switch and the slider

Delivered by `a-selection-control-takes-its-look-from-the-theme` (#2998), with 1.2, 1.3, 2.5 and the `StateLayer`
part.

## 5. Progress, refresh and the skeleton

Delivered by `progress-takes-its-track-and-its-motion-from-the-theme` (#2999), with 2.4 (a `MotionSpec` leaf), the
progress half of 1.4, and the bar's part of #3057 (its size, in place of `Prominent`). What is left of this change once
it lands is the whole family's proof and documentation, groups 6 and 7, and 1.5 with 6.4.

## 6. The census, and the proof of the whole family

- [ ] 6.1 `CatalogLookTests`: regenerate the family's baseline after the removals (`EQ_UPDATE_CATALOG_LOOK=1`),
      then write each remaining line's `kept:` reason by hand. The file holds `kept:` lines alone.
- [ ] 6.2 A source test per component of the family, as `VariantSwitchTests` is for `Button`: it fails on a
      `theme.Colors(`, a `Variant.` member other than a default, or a kind's name in a `Build`.
- [ ] 6.3 The gallery of `samples/PhotonDesktop` and the dashboard sample show the family; run each under
      `PhotonTheme` and `MaterialTheme`, in a browser and in the Photon window, and toggle, press and drag each
      control.
- [ ] 6.4 The theme's JSON and the gallery's frame again, written beside 1.5's.
- [ ] 6.5 Proof: the full suites of `tests/eQuantic.UI.Web.Tests` and `tests/eQuantic.UI.Native.Engine.Tests` on
      the runner; 6.2 shown failing with one look put back in a component.

## 7. Documentation

- [ ] 7.1 The wiki, in its five languages, on a branch named as this one: `DesignSystem`, a section for a
      control's parts and conditions under the version mark of the release it ships in, with one example per
      record, and `Upgrading`'s entry with the migration table, one line for each member that went.
- [ ] 7.2 `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`: slice 6 as delivered, the
      convention the family slices after it follow (a set of parts per condition, a table per family's kinds, a
      `Default` in roles), and the gaps of `design.md`; `docs/design-systems/README.md`'s line.
      `docs/design/tokens.json` where Photon's recipes of this family become values.
- [ ] 7.3 A ledger entry under `docs/ledger/`, citing #2572; the served runtime's delta under
      `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`.
- [ ] 7.4 Search `../equantic-web`'s `src/` on its `origin/main` for the four slot records, the two enums and a
      switch's or a checkbox's look; the pull request's body says what was found.
- [ ] 7.5 Proof: `./scripts/check-openspec.sh`; the docs guards against the wiki branch (`EQ_WIKI_DIR`);
      `WikiVersionMarkTests` and `DocsSnippetTests` on the new section; archive the change before the merge.
