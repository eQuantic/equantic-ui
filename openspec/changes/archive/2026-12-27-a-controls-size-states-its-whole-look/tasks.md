# Tasks

The order is the measurement, the vocabulary, the theme's crossing with its TypeScript twin, the components, the
default size, Photon's theme and the handoff, Material's, the proof on both targets, the documentation.
`design.md` names each type and why. Read `.github/instructions/vocabulary.instructions.md` and
`runtime.instructions.md` first. Every build and suite runs through the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly as given.

The slice starts after #712 is on `main`: a part's border is a `ThemeBorder`, and group 2 adds to it. The spec
delta's two modified requirements are written on #712's text. No realizer changes in this slice: a change to
`WebRealizer`, `shared/lowering` or the native framework's layout is a sign the design was left.

## 1. Measure what the design rests on

- [x] 1.1 Pin the start on the branch as cut: the variant matrix, the component parity fixture, the transpiled
      pins, `ThemeBridgeTests`' and `PartStyleFixtureTests`' pins, and the census's baselines. Keep the outputs.
- [x] 1.2 The frame after a press in `PerfHarnessTests`, in bytes, under `PhotonTheme` and under `MaterialTheme`,
      before any edit. Write both in `design.md` under "Measured, and not".
- [x] 1.3 The theme's JSON in bytes under `PhotonTheme` and `MaterialTheme`, before any edit, and the size of its
      `controls` and `button` members.
- [x] 1.4 A test that states what the design computed by hand: a medium button's label under `PhotonTheme` is 15
      on 19, semi-bold, 0.1, `Linear(1, 1.3)`, and a medium segment's 15 on 18.5 on the `Label` role's own scaling;
      at each size and density. It passes before any edit, and is what groups 4 and 6 are held to.
- [x] 1.5 The owner's answer to `design.md`, Open 1 (Photon's extra small) and Open 2 (the default size), written
      there. Group 5 is not started without the second.
- [x] 1.6 Proof: each of 1.2 to 1.4 is a number in `design.md`, and 1.4's test is on the branch, green.

## 2. The vocabulary

- [x] 2.1 `SizeVariant.XSmall = 4`. `SizeLadder.XSmall`, in `Merge`; `SizeLadder.Of(SizeVariant)` and
      `DensityLadder.Of(SizeVariant, Density)`, each refusing a value outside the enum by name.
- [x] 2.2 `Sizing`: every switch names five arms and throws on a sixth, `Radius` and `HitTarget` included. The
      extra small's arms are the values of 1.5.
- [x] 2.3 `SizeStyles`: `All` and a `PartStyle?` per size, `Of`, `LookOf`, `Merge` (the nearest layer whole, as
      `VariantStyles.Merge`). `SizeStylesTests` holds the record to the enum by reflection, and `Merge` and
      `LookOf` to `VariantStylesTests`' cases, written for a size.
- [x] 2.4 `ControlsTheme`: `DefaultSize`, `OutlineWidth`, `Container` and `CompactContainer` arrive, in `Merge`;
      `LabelSize`, `Icon` and `Radius` go. Every construction in `src`, `tests` and `samples` moves to the lines of
      `design.md`, "The surface that moves".
- [x] 2.5 `ThemeBorder.WithWidth(float)` and `PartStyle.WithOutlineWidth(float)`: a look with no border is itself;
      a side with no width keeps none; the four diffs' borders follow. A negative width is refused where it is
      written, as #712 refuses one.
- [x] 2.6 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff: three
      `*REMOVED*` pairs and no other removal.
- [x] 2.7 Proof: `EnumValueAbiTests` passes with one line added and none changed; the refusal test of D1 (every
      method of `Sizing` that takes a size, and both `Of`, called with `(SizeVariant)255`) fails on the tree as cut
      and passes here; `PartStyleMirrorTests` passes untouched, since no member of `PartStyle` that names one of
      `BoxStyle`'s arrives.

## 3. The theme crosses, C# and its TypeScript twin in the same commits

- [x] 3.1 `ThemeBridge`: the ladder's new members and `SizeStyles` cross member by member, as `VariantStyles`
      does; a nullable `SizeVariant` crosses as its camel-cased name.
- [x] 3.2 `shared/theme-slots.ts`: `SizeLadder.xSmall`, `SizeStyles` with `of`, `lookOf` and `merge`,
      `ControlsTheme`'s members and its reader; `ThemeBorder.withWidth` and `PartStyle.withOutlineWidth`.
- [x] 3.3 `DesignSystemTsGenerator.AppendSizeSwitch`: a `case` per value and a `default` that throws naming the
      size. Regenerate the design system and the enum unions; read the diff: the four existing sizes' numbers are
      unchanged.
- [x] 3.4 Proof: `ThemeSlotsTests` passes with every new member held to its form and its `Merge`;
      `ThemeBridgeTests`' pin moves by the new members alone, read line by line; the runtime's suite
      (`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`) passes, with a spec that reads a theme's JSON
      holding a `SizeStyles` and answers the same look as the C# for each size.

## 4. The components

- [x] 4.1 `ControlMetrics`: `Rung` and `RungAt` go for the ladders' own `Of`; `LabelSize`, `Icon` and `Radius` go;
      `Container(context, size, family)` answers the size's look through the ladder's layers, the compact table
      laid over on a compact target; `OutlineWidth` and the default size resolve as numbers do.
- [x] 4.2 `Button.Build`: the five layers of D7, the size's look and the kind's laid in order, then
      `WithOutlineWidth` where the ladder states one. The type's resize and its 1.25 go. `ButtonLabelTypeTests` is
      rewritten: a recipe that states a type or a role states the label's type at every size, and one that states
      neither takes the rung's.
- [x] 4.3 `SegmentedControl`, `Stepper` and `CodeBlock.MetricsFor` read the rung's look where they read
      `LabelSize` and `Radius`, each keeping today's fallback where the look states none. `IconButton` and
      `Avatar` name the extra small in their own lookups (16; the avatar's values of 1.5).
- [x] 4.4 `TextInput`, `NumberInput` and `MoneyInput` refuse the extra small as they refuse the small, in one
      sentence that names both.
- [x] 4.5 Regenerate the transpiled pins and the component parity fixture; read the diffs.
- [x] 4.6 Proof: 1.4's test passes unchanged; the variant matrix's existing cells and the parity fixture's
      existing entries are byte for byte what 1.1 kept; the frame after a press is within `PerfHarnessTests`'
      ceiling, and its number is in `design.md` beside 1.2's; `VariantSwitchTests` passes, and its sibling for a
      size (no `SizeVariant.` member in `Button.cs` but a default) fails on the tree as cut.

## 5. The default size is the theme's

- [x] 5.1 The `size` parameter and the `Size` property of the nine controls of D6 become `SizeVariant?`, resolved
      at build: the instance's style, the theme's family slot, the theme's `Controls`, the component's own.
- [x] 5.2 `UI.cs`'s factories follow their constructors; the generated factory surface is rebuilt.
- [x] 5.3 `ControlMatrix.CellsOf` adds, for a control with a size axis, the cell with no size stated. The new
      cells are appended to each pin.
- [x] 5.4 Proof: under `PhotonTheme` the cell with no size is the cell of the component's own default, byte for
      byte; under a theme that states `DefaultSize = SizeVariant.Small` in its `Button` slot, `Button("Save")`
      is the small cell on the web and on Photon; a call site that names a size compiles unchanged across `src`
      and `samples`.

## 6. Photon's theme and the handoff

- [x] 6.1 `PhotonTheme.Controls`: the numbers from `Sizing`, and `Container` and `CompactContainer` as D8 has
      them. `ButtonTheme.Default`: its `Controls` with the button's label per size and density, its icons and its
      shape step; `Container.All` loses its `Role` and `Type`.
- [x] 6.2 `docs/design/tokens.json`: `controlMetrics.xsmall` with its compact numbers, `avatar.xsmall`,
      `sizeVariants.values[4]`, and the API notes that name four sizes. The handoff pages that print the ladder
      gain the rung, each figure a `data-token`.
- [x] 6.3 Measure the theme's JSON again and write the bytes beside 1.3's. Where `PhotonTheme`'s grew by more
      than the looks it now states, say why in `design.md`.
- [x] 6.4 Proof: `HandoffTokenPinTests`, `HandoffSdkCoverageTests`, `HandoffFigureTests` and
      `HandoffVocabularyTests` pass; the variant matrix under `PhotonTheme` differs from 1.1's by appended cells
      alone; `NoShippedThemesSlot_CopiesOneOfItsRoles` passes, the shape step named and no radius copied.

## 7. Material's five sizes

- [x] 7.1 `MaterialTypeScale`: the fifteen roles from `TypeScaleTokens` at 41.1.19, on `TypeScaling.Platform`,
      published in `MaterialTheme.Values`; `MaterialTheme.Type` reads it. Its sources cross to the browser as
      `MaterialColorRoles`' do.
- [x] 7.2 `MaterialTheme.Button.Controls`: the table of `design.md` whole, at both densities, and
      `DefaultSize = SizeVariant.Small`. `MaterialButtons.Text` and `.Elevated` lose their padding; the pressed
      shape leaves `Container.All`. `MaterialButtons.Square`.
- [x] 7.3 `OneSize` states five rungs, and every other ladder `MaterialTheme` states gains its fifth. A test walks
      a shipped language theme's slots and fails on a `SizeLadder` that states some rungs and not all.
- [x] 7.4 The package's README says where it states the tokens and Compose's code departs: the 2dp and 3dp
      outlines, and no 36dp button under a pointer.
- [x] 7.5 Proof: a test beside the recipes asserts each cell of the table from the theme (height, padding, gap,
      icon, the label's size, line box, weight and tracking, the outline's width, the pressed step) and fails on
      the tree as cut at every size but the small's height; the completeness test of #2568 passes (laid over
      `ButtonTheme.Default`, each recipe draws what it draws alone, at every size).

## 8. Proof on both targets

- [x] 8.1 The fall-through assertion of D1 over the matrix: no sized control's extra small cell equals another
      size's of the same variant and density, among the sizes of a control that draws them apart at all. It holds a
      fall-through that draws a whole extra small cell as another size's (with `SizeLadder.Of`'s arm discarding to
      the extra large, `Avatar` and `IconButton` fail). It does not hold each lookup by itself, since a cell differs
      by any one value: `SizeLookupRefusalTests` does, calling every function of `Sizing` that takes a size, the
      `Of` of both ladders and `SizeStyles.Of` with a value outside the enum.
- [x] 8.2 Goldens under `MaterialTheme`, on the web and on Photon: the filled and the outlined button at each of
      the five sizes, at rest and pressed, and the square style at rest. Beside each, an assertion of its height,
      its outline's width and its corners (pressed: 8, 8, 12, 16, 16).
- [x] 8.3 Goldens under `PhotonTheme`: the extra small button, icon button, segmented control, stepper and avatar,
      comfortable and compact, on both targets.
- [ ] 8.4 The census (`CatalogLookTests`): no entry for `Button` arrives; every rung of `ControlsTheme.Container`,
      `.CompactContainer` and `.OutlineWidth` moves a button; a line that names a member this slice removed is
      gone, and the baselines only shrink.
- [ ] 8.5 The gallery of `samples/PhotonDesktop` and the dashboard sample show the five sizes; run each, under
      `PhotonTheme` and `MaterialTheme`, and look at a press at the extra large in a browser and in the Photon
      window.
- [ ] 8.6 Proof: the full suites of `tests/eQuantic.UI.Web.Tests` and `tests/eQuantic.UI.Native.Engine.Tests`
      on the runner; 8.1 and 7.5 each shown failing without the change they hold.

## 9. Documentation

- [x] 9.1 The wiki, in its five languages, on a branch named as this one: `DesignSystem`, a section for a
      control's sizes under the version mark of the release it ships in (what a size states, the default size,
      `MaterialButtons.Square`), and `Upgrading`'s entry with the three migration lines and the extra small's
      switch arm.
- [x] 9.2 `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`: slice 4 as delivered, C5
      and R7 as this change settled them, the three gaps it found; `docs/design-systems/README.md`'s line.
      `docs/FLUTTER-PARITY.md`: the row for `ButtonStyle`'s size members and `VisualDensity` (it has
      none, so none changed).
- [ ] 9.3 A ledger entry under `docs/ledger/`, citing #2570; the served runtime's delta under
      `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`.
- [x] 9.4 Search `../equantic-web`'s `src/` on its `origin/main` for `SizeVariant`, `LabelSize` and a control's
      sizes; the pull request's body says what was found.
- [x] 9.5 Proof: `./scripts/check-openspec.sh`; the docs guards against the wiki branch (`EQ_WIKI_DIR`);
      `WikiVersionMarkTests` and `DocsSnippetTests` on the new section; archive the change before the merge.
