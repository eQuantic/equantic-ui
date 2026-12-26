# Tasks

The order is the measurement, the vocabulary with both realizers and the TypeScript twin, the border's gap, the slot,
the component, the family, Photon's theme and the handoff, Material's, the proof on both targets, the documentation.
`design.md` names each type and why. Read `.github/instructions/vocabulary.instructions.md`,
`runtime.instructions.md` and the web and native realizers' instructions first. Every build and suite runs through
the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly as given.

The slice starts after #712, #2602 and #2570 are on `main`. If the owner takes `design.md`'s Open 1, groups 1 and 2
are one pull request, group 3 a second, and groups 4 to 10 the third, each leaving `main` whole.

## 1. Measure what the design rests on

- [ ] 1.1 Pin the start on the branch as cut: the variant matrix, the parity fixture, the transpiled pins,
      `ThemeBridgeTests`' and `ThemeSlotsTests`' pins, and `inputs-and-pickers.baseline.txt`. Keep the outputs.
- [ ] 1.2 In Chrome and Firefox, from one page: whether `:placeholder-shown` matches an empty input whose placeholder
      is a single space, and an input the browser filled in; and that a rule on
      `.eq-control:has(:is(input, textarea):not(:placeholder-shown))` applies on a page whose scripts are off. WebKit on
      the delivery's runner.
- [ ] 1.3 Whether a `Text` and a `TextEntry` that state no type take `font-size`, `line-height`, `letter-spacing` and
      `font-weight` from a rule on the box around them, as lowered today.
- [ ] 1.4 A `TextInput` at twice the text size, on both targets: whether its text is cut by the fixed height.
- [ ] 1.5 Photon's frame for a text shaped again at each frame of a 300 ms glide, in `PerfHarnessTests`.
- [ ] 1.6 Whether `Transform2D.Translate`'s x follows the reading direction, on both targets.
- [ ] 1.7 Photon's frame for a border drawn less an interval, against #712's band: 480 controls, as #712 measured.
- [ ] 1.8 The gap on the web, two ways, in Chrome and Firefox: three pieces with the label in the middle one, and a
      `fieldset` with a `legend`; each at rest, open, mid glide, right to left, with a radius of 4 and of 28.
- [ ] 1.9 Read `openspec/specs/catalog-customization`'s rule for a part's reach, and measure on both targets what a
      `LabelPart` inside a container beside a trailing button names.
- [ ] 1.10 The owner's answers to `design.md`, Open 1 to 7, written there.
- [ ] 1.11 Proof: each of 1.2 to 1.9 is a paragraph in `design.md` under "Measured, and not", with the page or the
      test that showed it kept on the branch.

## 2. A control's populated state, a state's type and an entry's look: the vocabulary, both realizers, the twin

- [ ] 2.1 `BoxStyle.Populated`, `PartStyle.Populated` (in `Merge` and `ApplyTo`), `Control.Populated`.
      `StyleDiff.Type`, `PartDiff.Role` and `.Type` (in `Merge` and `Resolve`). `ContentStyle.Caret`,
      `PartStyle.Caret`. `TextEntry.DrawsPlaceholder`, `.ReadOnly`, and `role` as `TypeRole?`.
- [ ] 2.2 The web realizer: the populated family in `StyleAtomizer` beside the three node families, held to the
      nearest control as the focus is; the placeholder an entry always writes inside a control with a populated diff;
      a state's type; the caret; `aria-placeholder` and `aria-readonly`.
- [ ] 2.3 The TypeScript twin in the same commits: `shared/nodes.ts`, `shared/lowering/styles.ts`, the entry's
      lowering. The twin writes the declarations byte for byte.
- [ ] 2.4 Photon: the control's populated fact from the entry's editing value, in the type both walks ask; a state's
      type in shaping, interpolated while it glides; the caret's colour; a read-only entry.
- [ ] 2.5 The order of the states in both realizers: populated over the collapsed look and under the hover.
- [ ] 2.6 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff.
- [ ] 2.7 Proof: `StyleCoverageSuite` fails on each new member until both realizers draw it, and passes;
      `PartStyleMirrorTests` passes with the new members; the sample's `/control-states` gains a populated field,
      and `control-states.spec.ts` asks Chrome and Firefox for it with scripts off and after a keystroke; a Photon
      frame of the same field before and after a character. Each fails with the rule removed, and with the rule
      written on the focus's selector.

## 3. A border leaves a gap for a child that sits on it

- [ ] 3.1 `Border.Cutout`; the node `BorderCutout`, its `NodeKind` appended; `IVisualNodeVisitor.Visit(BorderCutout, …)`
      on every realizer, the email walk drawing its child. The refusal of a cutout with no marked child.
- [ ] 3.2 The web, by the technique 1.8 chose, with its twin; a state's border opening the gap by a rule.
- [ ] 3.3 Photon: the band less an interval, on Metal, Vulkan and the Reference backend; the gap's length gliding on
      the geometry channel.
- [ ] 3.4 Proof: one golden both targets are compared with: the box of the spec's first scenario on a gradient, a
      pixel asserted inside the gap, 3 inside each end and 1 outside, left to right and right to left;
      `StyleCoverageTests` for `Border.Cutout`; the frames of an opening gap never shorter than the one before.

## 4. The slot

- [ ] 4.1 `LabelPlacement`, `FieldParts` with its `Merge`, and `InputTheme` as `design.md` D2 writes it; the fifteen
      members go. Every construction in `src`, `tests`, `samples` and the templates moves by the proposal's lines.
- [ ] 4.2 `ThemeBridge` and `shared/theme-slots.ts`: the record crosses member by member, a nested `InputTheme`
      included; the enum's union is generated.
- [ ] 4.3 Proof: `ThemeSlotsTests` holds every member to its form and its `Merge`; `ThemeBridgeTests`' pin moves by
      the slot alone, read line by line; `EnumValueAbiTests` gains one enum and one node kind and changes no line;
      `./scripts/public-api.sh update` shows fifteen `*REMOVED*` pairs under `InputTheme` and no other removal.

## 5. `Field`

- [ ] 5.1 The component, by `design.md` D1 and D5: the parts as boxes in a `Control`; the three placements; the
      transforms of the label and its slot; the placeholder, the prefix and the suffix as parts; the indicator over
      the container; the supporting line in its live region; the counter. Its factory, and its line in
      `CatalogCustomizationTests`' family file.
- [ ] 5.2 The parts' reach, by what 1.9 measured: the label names the entry and nothing else in every placement.
- [ ] 5.3 Proof: the cross-pin of the label's rectangle in six cells on both targets, at the standard text size and
      at 1.5; the accessibility tree of the three placements equal, on the web (`axe`'s run included) and on Photon;
      a field with a value served with scripts off shows its label raised.

## 6. The family

- [ ] 6.1 `TextInput` builds a `Field`: `_focused` and its `SetState` go, `lines`, `readOnly` and `counter` arrive,
      `AdoptConfig` carries them. `NumberInput`, `MoneyInput`, `FormInput` and `DatePicker` follow.
- [ ] 6.2 `SearchField` builds a `Field` from `InputTheme.Search`; its clear button is a part shown while populated,
      and it is no longer built again to show it.
- [ ] 6.3 `Select`'s and `TimePicker`'s closed field build a `Field` from `InputTheme.Picker`, populated as they
      state. Their panels are untouched.
- [ ] 6.4 Proof: a test counts `TextInput`'s builds across a focus, three keystrokes and a blur: one;
      `AdoptConfigCoverageTests` and the factory conformance pass; the variant matrix's diff for the family is read
      against `design.md`, "The surface that moves", and a line it does not name is a defect.

## 7. Photon's theme and the handoff

- [ ] 7.1 `PhotonTheme.Input` as `design.md` D8 writes it; `docs/design/tokens.json` gains the recipes, and
      `HandoffTokenPinTests` holds them.
- [ ] 7.2 The census: `inputs-and-pickers.baseline.txt` loses every line of this slice; `Stepper`'s lines are
      retagged `#814` and `Select`'s panel lines `#2573`, by the owner's answers; the census draws the field in every
      cell of the spec.
- [ ] 7.3 Proof: the census passes, and fails when `Field` writes a colour (the spec's scenario); the parity fixture
      and the goldens under `PhotonTheme` move only as named.

## 8. Material's fields (after #2728 and the slice of G6, and #2571 for the icon)

- [ ] 8.1 Read the token files again at the version #1045 pins, and write every value of `design.md` D8's table with
      the file and the constant beside it in a comment.
- [ ] 8.2 `MaterialTheme.Input`, `MaterialFields.Outlined`, the search bar in `Input.Search`, the motions.
- [ ] 8.3 Proof: the golden of `design.md`'s table, filled and outlined in seven states, compared on both targets
      with a pixel asserted on the indicator or the outline, the label and the container in each cell; the same
      screen in Compose's Material 3 photographed beside it, the differences listed and each explained by Open 2 or
      filed.

## 9. Cura's field, and the sample

- [ ] 9.1 The sample's `/fields` page: every placement, state and kind under the theme switcher, and Cura's field as
      `design.md` writes it, from a theme alone.
- [ ] 9.2 Proof: the page in a browser and in the Photon desktop shell, side by side, captured; Cura's label is 16
      on 22, bold, in the text colour, read from the computed style and from Photon's frame.

## 10. Documentation

- [ ] 10.1 The wiki, in its five languages, on a branch named as this one: Fields and Styles gains "A field's parts
      and where its label sits" and `Field`, under the version mark of the release it ships in; Upgrading gains the
      migration lines.
- [ ] 10.2 `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`: slice 7 as delivered, and
      rows for G1 to G6. `docs/FLUTTER-PARITY.md`: `InputDecorator`'s row. A ledger entry under `docs/ledger/`.
- [ ] 10.3 The company site (`../equantic-web`, `origin/main`): search `src/` for `InputTheme`, `TextInput` and the
      members that go, and say in the pull request's body what was found.
- [ ] 10.4 Proof: the docs guards (`DocsIndexTests`, `WikiVersionMarkTests`, `DocsSnippetTests`) pass against the
      wiki branch; `./scripts/check-openspec.sh` passes; the change is archived before the merge.
