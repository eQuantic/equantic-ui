# Tasks

The order is the measurement, the vocabulary, the web with its TypeScript twin, Photon, the button and the
themes, the proof on both targets, the documentation. `design.md` names each decision and why. Read
`.github/instructions/vocabulary.instructions.md`, `runtime.instructions.md` and the native track's first. Every
build and suite runs through the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly
as given.

The slice is written on #2569's commits, in the same pull request, after #2568: #2569 moves the control's states
into one type both of Photon's walks ask, and this slice teaches that type one node.

## 1. Measure what the design rests on

- [ ] 1.1 Pin the start: the interaction suites of both realizers, the variant matrix, the component parity
      fixture and the transpiled pins, on the branch as cut.
- [x] 1.2 In a driven browser (the e2e harness, a real pointer and a real focus), on a page with the markup of
      `design.md` D7: `:hover`, `:active` and `:focus-visible` on a host that generates no box, with the entry,
      a button inside it and a nested control each focused, hovered and pressed in turn. Chrome and one other
      engine. If a host with no box does not match one of them, the host takes a box and `design.md` says so.
      (Chrome 159 matches every one. The other engine is 6's browser test, in CI.)
- [ ] 1.3 Which tests and pins move when a box inside a disabled pressable stops applying its own hover: run the
      suites with that one change alone and list them in `design.md`.
- [x] 1.4 The bytes a field's focus look adds to a page's atomic sheet with the selectors of D7, before and
      after compression, written under "Cost".
- [ ] 1.5 Proof: each of 1.2 to 1.4 is a quoted result in `design.md`, under "Measured, and not".

## 2. The vocabulary

- [x] 2.1 The `Control` node (`child`, `disabled`), its `NodeKind`, its line in `IVisualNodeVisitor` and in every
      visitor of the tree, its factory in `UI`, its twin through the generators. Every realizer and every
      coverage suite that enumerates nodes fails to build or fails by name until it handles the node.
- [x] 2.2 `ButtonTheme.Icon` (`VariantStyles?`), in `Merge`, in the bridge and in the twin. `ButtonTheme.Default`
      leaves it null.
- [x] 2.3 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff.
- [x] 2.4 Proof: the solution builds only with every visitor implemented; `ThemeSlotsTests` holds the new member.

## 3. The web, and its twin in the same commits

- [x] 3.1 `LowerControl` and its twin: the host, the class, nothing for a disabled one; the walk's nearest
      control knows its kind.
- [x] 3.2 The three families for a box whose nearest control is a `Control`, in `StyleSink.StateSelector` and
      `stateSelector`, with the weights of D7 and the hover's gate. A box whose nearest control is a pressable
      writes what it wrote.
- [x] 3.3 A box inside a disabled control writes no hover rule, pressable or `Control`. `Simulated` pictures a
      `Control`.
- [ ] 3.4 Proof: the cross-pin of classes and rules between the two producers; the hydration suite on a page
      with a `Control`; the e2e scenarios of the spec delta, each failing with the state read from the part's
      own box.

## 4. Photon

- [x] 4.1 `ControlStates` reads a `Control`: hovered by the hover chain, focused and pressed by the rules of D8,
      masked when disabled, pictured by `Simulated`. The host keeps the positions under a held pointer.
- [x] 4.2 A box inside a disabled control applies no hover.
- [x] 4.3 Proof: the same scenarios driven through the host's input, read from the Reference backend; the native
      interaction suites of 1.1 pass, less the tests 1.3 listed.

## 5. The button, and the themes

- [x] 5.1 `Button` draws its leading node and its spinner in a box of `Icon.Of(Variant)` when the look states
      anything, through `PartStyle.ApplyTo` with the button's disabled condition.
- [x] 5.2 `MaterialTheme`'s buttons state `Icon` from `FilledButtonTokens`, `FilledTonalButtonTokens`,
      `ElevatedButtonTokens`, `OutlinedButtonTokens` and `TextButtonTokens` at the version the package pins: the
      disabled ink, and each state's where it differs from the label's.
- [x] 5.3 Proof: the census's `Button` entries for the icon's ink go; the variant matrix's pins under
      `PhotonTheme` do not move; the package's completeness test holds.

## 6. The proof on both targets

- [x] 6.1 Fluent's subtle button from a test theme with the values of `design.md` D10: a golden at rest, hovered
      and pressed on both targets, with the label's and the icon's colours asserted beside each.
- [ ] 6.2 A sample screen in `samples/DefaultUIDashboard` and its native head: a field composed of the
      vocabulary inside a `Control`, with a button that is a part of it and one that is a control of its own,
      driven by hand in a browser and in the macOS shell, and pictured with `Simulated`.
- [x] 6.3 Each fix proved as `docs/PROVING.md` says: every new test fails without its change and with the most
      plausible wrong one (the nearest control taken as the outermost; a nested `Control` counted as a part; a
      disabled control's hover left on).

## 7. The documentation

- [x] 7.1 The wiki, in its five languages, on the branch named like this one: Interaction and Accessibility, a
      marked subsection for a control of several nodes and for what a disabled control draws; Fields and Styles,
      the button's icon. Upgrading: the disabled hover.
- [x] 7.2 `docs/ELEMENT-TREE-PLAN.md`, `docs/design-systems/2451-…` and `2452-…` as this change left them,
      corrected for what the build measured. `docs/FLUTTER-PARITY.md`: the row for `WidgetStateProperty` and
      `WidgetStatesController`. One entry under `docs/ledger/` citing #2602.
- [x] 7.3 The served runtime's delta under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`.
- [x] 7.4 The company site (`../equantic-web`, `origin/main`) searched for `Pressable`, `Hover =` and
      `ButtonTheme`; the pull request's body says what was found.
- [ ] 7.5 Proof: `WikiVersionMarkTests`, `DocsIndexTests` and `./scripts/check-openspec.sh` pass; archive the
      change with `openspec archive a-part-takes-its-look-for-its-controls-state --yes` before the merge.
