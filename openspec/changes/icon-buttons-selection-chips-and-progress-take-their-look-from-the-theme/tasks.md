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

- [ ] 3.1 `IconButtonTheme`: `Container`, `Unselected`, `Selected` and `Default`; its seven loose members go.
      `ControlsTheme.Selected`, in `Merge`, the bridge and the twin.
- [ ] 3.2 `IconButton.Build`: the layers of #2570's D7 with the kind's table in the kind's place, then
      `Unselected` or the two `Selected` looks where the button toggles. No `IconButtonKind.` member, no
      `theme.Colors(` and no `?? ` fallback of a look is left in `IconButton.cs`.
- [ ] 3.3 `ChipTheme`: the members of the design's D6 and `Default`; `Controls` and its thirteen loose members go.
      `Chip.Build` reads its kind's looks, the selected ones laid over, and decides nothing by `ChipKind`.
- [ ] 3.4 `PhotonTheme` answers both defaults. Regenerate the transpiled pins and the parity fixture; read the
      diffs.
- [ ] 3.5 `MaterialTheme`: the four icon buttons with their three looks and five sizes, `DefaultSize =
      SizeVariant.Small`, `MaterialIconButtons.Narrow` and `.Wide`; the filter and input chips, the tag as the
      suggestion chip, `MaterialChips.Assist` and `.Suggestion`. Its notes about 18dp icons go.
- [ ] 3.6 Proof: the variant matrix's `Components.IconButton.txt` and `Components.Chip.txt` and their parity
      entries are byte for byte what 1.1 kept, but for #2570's new cells; a test beside Material's recipes asserts
      each number and role of the design's tables and fails on the tree as cut; goldens on the web and on Photon
      of each icon button kind (plain, off, on, pressed, disabled) at the small and the large size, and of a filter
      chip off, on and disabled, with an assertion beside each; the census lists no look of `IconButton` or `Chip`
      but the fifteen kept rungs of D3.

## 4. The checkbox, the radio, the switch and the slider

- [ ] 4.1 `CheckboxParts` and `CheckboxTheme`, `RadioParts` and `RadioTheme`, `SwitchParts` and `SwitchTheme`,
      `SliderTheme`, each with its `Merge`; `SelectionControlsTheme` holds the four and its `Default`; its 22
      loose members go, and `DensityPair` and `ControlMetrics.AtDensity` with them. Their twins, and the bridge's
      pin read line by line.
- [ ] 4.2 The one order a control lays its sets in (rest, compact, each condition, a combination last), written
      once for the four components.
- [ ] 4.3 `Checkbox.Build` and `RadioGroup.Build`: the parts from the sets; the state layer placed about the mark
      where a layer states one, and no node added where none does; the label a part.
- [ ] 4.4 `Switch.Build`: the handle by its centre, half the track's height from the end it rests at, its travel
      the track's width less its height; the state layer about the handle. `SwitchInset` is gone.
- [ ] 4.5 `Slider.Build`: its five parts, `HandleGap` as the row's gap, the group's disabled opacity read from
      `Container.Disabled`, then from the theme.
- [ ] 4.6 `PhotonTheme` answers the default. Regenerate the pins; read the diffs.
- [ ] 4.7 `MaterialTheme`: the checkbox, the radio button, the switch and the slider from the design's tables and
      1.4's numbers, built per theme.
- [ ] 4.8 Proof: the matrix's four files and their parity entries are byte for byte what 1.1 kept; a cross-pin
      reads the switch's handle on both targets under `MaterialTheme`, off, on and pressed each way (16, 24, 28
      and 28 across, about one centre per side, the track and its siblings still); a test asserts a checkbox that
      is selected and in error is filled with the error role under Material and fails with `SelectedError` left
      out; 1.2's test passes on the real checkbox, radio and switch; goldens on both targets of each control in
      each set and state, with an assertion beside each; a browser test hovers a Material checkbox and reads the
      layer's rectangle and fill.

## 5. Progress, refresh and the skeleton

- [ ] 5.1 `ProgressTheme`: the bar's parts, `Prominent`, `TrackExtent` and `TrackGap`, `Stop`, `Sweep` and
      `Shimmer`, the refresh's parts and threshold, the skeleton's parts and glint, and `Default`; its nine
      members go. `ProgressTrack`, appended to `EnumValueAbiTests`' baseline.
- [ ] 5.2 `ProgressBar.Build`: the track whole or remaining, by the set's value, the stop where a look states one,
      the indicator's fill by role for the bar's variant. `PullToRefresh.Build` and `Skeleton.Build` read their
      parts and their motion.
- [ ] 5.3 `PhotonTheme` answers the default; `MaterialTheme` the linear indicator from the design and 1.4.
      Regenerate the pins; read the diffs.
- [ ] 5.4 Proof: the matrix's `ProgressBar`, `PullToRefresh` and `Skeleton` files are byte for byte what 1.1
      kept; goldens on both targets of Material's bar at 0, 40 and 100 percent, with the gap and the stop
      asserted, and of a determinate bar under each `ProgressTrack`; the loop's duration read from the lowered
      node and the display list under a theme that states another `Sweep`.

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
