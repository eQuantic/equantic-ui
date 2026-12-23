# Tasks

The order is the vocabulary, then the bridge and its twin, then the button, then the two themes, then the proof
on both targets, then the documentation. `design.md` names each type and why. Read
`.github/instructions/vocabulary.instructions.md` and `runtime.instructions.md` first. Every build and suite runs
through the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`, kept exactly as given.

The slice starts after #2567 (pull request #2600) is on `main`: its census is the instrument of group 7. Where
#2469 has retyped `EdgeInsets` first, `PartStyle.Padding` takes the type it has; where this lands first, #2469
retypes it with the rest.

## 1. Measure what the design rests on

- [x] 1.1 Pin the start before any edit: run `VariantMatrixTests`, the component parity fixture, the transpiled
      pins and the census on the branch as cut, write the goldens of 8.1 from the button as it is, and keep the
      outputs. Every later group is read against them.
- [x] 1.2 What each target writes for a border's colour at width 0. Today every button's box carries
      `BorderStrong` beside a width of 0. Lower and emit `new BoxStyle { BorderColor = c }` and the same box with
      no colour: if either target's output differs, `ButtonTheme.Default` states what the switch wrote and the
      design's table gains the line; if neither does, the recipes leave it null.
- [x] 1.3 `Over` against what each target blends: a box of `#FFFFFF` at 0.08 over a box of `#6750A4`, read back
      from Photon's Reference backend and from Chrome (`getComputedStyle` cannot say; read a canvas of the
      page), against `Color.Over`'s arithmetic. Write the three numbers in the test's comment. A difference of
      more than 1 in a channel is a finding to bring back before group 2 goes on.
- [x] 1.4 The bytes of the theme's JSON for a page under `PhotonTheme` and under `MaterialTheme`, before the
      change, to compare in 3.5.
- [x] 1.5 The colour Compose draws a state layer in. Read `Surface.kt` and the indication it uses under
      `androidx-main`, or a Compose screenshot of a hovered outlined button. The token files state the opacity
      alone, and group 6's recipes take the label's colour on Flutter's reading. If Compose draws another, the
      recipes follow Compose and `design.md` is corrected.
- [x] 1.6 Proof: each of 1.2 to 1.5 is a number or a quoted line in this change's `design.md`, under "Measured,
      and not", replacing the sentence that says it was not measured.

## 2. The vocabulary

- [x] 2.1 `Color.Over(Color under)` and `ColorToken.Over(ColorToken under)`: source-over of straight alpha in
      sRGB, per leg, the More legs from the More legs. Tests: over an opaque colour, over a translucent one,
      over transparent (the layer itself), and a token whose More legs differ.
- [x] 2.2 `ColorRole`, with a member per `ColorToken` property of `IAppTheme` and per member of `VariantColors`,
      numbered and appended to `enum-values.baseline.txt`. `ColorRoleTests` derives both lists by reflection
      and fails on a role with no member and on a member with no role.
- [x] 2.3 `ThemeColor`: the conversions from `ColorToken` and `ColorRole`, `Of(role, variant)`, `None`,
      `WithOpacity`, `Over`, `Resolve(theme, variant)`, value equality, and `ColorRoleExtensions`. Tests: every
      role resolves to the theme's own member under `PhotonTheme` and under a theme that recolours it; a
      variant's role follows the variant it is resolved for and the one it names; the opacity scales every leg;
      `None` answers null and erases what is under it in a merge.
- [x] 2.4 `PartDiff` with `Merge` and `Resolve(theme, variant)`.
- [x] 2.5 `PartStyle` with `Merge` (a diff merged member by member; a type rides the role it was written for, as
      `ContentStyle.Merge` has it) and `ApplyTo(box, theme, variant, disabled)`. Tests for each member, for the
      shape (`CornerRadius` over `Shape` over the box's), and for the three ways a disabled look resolves: a
      stated diff, none stated (the three colours at the theme's opacity, driven at 0.38 and 0.45), and no
      hover, focus or pressed either way.
- [x] 2.6 `PartStyleMirrorTests` and `Coverage/part-style-mirror.baseline.txt`: the names and types against
      `BoxStyle`, `ContentStyle` and `StyleDiff`, `ApplyTo` setting each mirrored member, and every member left
      out listed as `anatomy` or `later #N`. The baseline is written by hand, and its regenerator serves a
      removal alone.
- [x] 2.7 `VariantStyles` with `All`, `Of`, `Every` and `Merge`, and the test that holds it to `Variant`.
- [x] 2.8 `ButtonTheme`: `Container` and `Default` arrive, `Merge` merges the table, and the six members go.
      Fix every call site the compiler names; delete what the change replaced (`PublicAPI.Shipped.txt` keeps
      its lines, the branch's `PublicAPI.Unshipped.<branch>.txt` carries the six `*REMOVED*` pairs and the
      arrivals).
- [x] 2.9 Proof: the new tests fail with the most plausible wrong implementation of each and pass with the
      right one, as `docs/PROVING.md` says: `Over` that ignores the under colour's alpha; a `Merge` that
      replaces a diff whole; a disabled look that keeps its hover; a mirror that passes with a member renamed.

## 3. The bridge and its twin

- [x] 3.1 `ThemeBridge.SlotValue`: a form for a `ThemeColor` (a token as the tuple a slot colour is today, so a
      literal's bytes are unchanged; a role with its `of`, `opacity` and `over`; none), a `CornerRadii` and a
      `TransitionSpec`. A slot that is its record's `Default` is not written.
- [x] 3.2 `ThemeSlotsTests`: `Populated` learns the three leaf types, so `EveryMemberOfEverySlot_CrossesUnderItsName`
      and `EverySlotRecord_MergesMemberByMember` hold the new records with no list edited by hand;
      `NoShippedThemesSlot_CopiesOneOfItsRoles` walks every record a slot holds and reads a `ThemeColor`; and
      `ARecolouredRole_RecoloursTheControlsThatReadIt` gains a theme that answers no Button slot and its own
      `Colors(Primary)`.
- [x] 3.3 The runtime's twins in `shared/theme-slots.ts`: `ThemeColor` with `resolve`, `PartDiff`, `PartStyle`
      with `applyTo`, `VariantStyles`, the reader of each from the wire, `slotClasses`, and `over` on the colour
      and the token. Their specs beside them, with the same cases as group 2.
- [x] 3.4 `DesignSystemTsGenerator` writes `ButtonTheme.Default`'s twin from the C# value. No second copy is
      written by hand.
- [x] 3.5 Proof: `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime` green; `theme-bridge.spec.ts` reads a
      theme the C# bridge wrote, with a role, a role at an opacity over another and a literal, and resolves each
      to what C# resolves, through one shared fixture; the JSON of 1.4 measured again, and the served runtime's
      budget read (`tests/eQuantic.UI.Server.Tests/Budgets/served-runtime.json`).

## 4. The button

- [x] 4.1 `Button.Build` builds its box (the ladder's height, padding, gap, icon size and radius, the minimum
      width, `Expand`, one line, and the label's type at the ladder's size on the 1.25 line box, as `design.md`
      D6 writes it) and calls `ApplyTo` with the look of its variant and `Disabled || Loading`. The spinner takes
      no colour. Every `??` to a number, a weight or a role's colour leaves the file.
- [x] 4.2 `VariantSwitchTests`: `Button.cs` names no member of `Variant` but its constructor's default. It fails
      on the file as it is today.
- [x] 4.3 `PhotonTheme.Button` answers `ButtonTheme.Default`.
- [x] 4.4 Proof, against the outputs of 1.1: `VariantMatrix/Components.Button.txt` and
      `component-parity.fixture.json` do not move by a byte; the transpiled pin of `Button` is regenerated
      (`EQ_UPDATE_TRANSPILED=1`) and its diff read; and the dashboard sample is built
      (`dotnet build samples/DefaultUIDashboard`) and its buttons looked at in a browser, at rest, hovered,
      pressed and disabled, in light and dark.

## 5. A page's own recipes cross

- [x] 5.1 A conformance case: a component that builds `new PartStyle { Background = token, BorderColor =
      ColorRole.BorderStrong }` and resolves it, executed on both sides, so the two conversions into a
      `ThemeColor` have their statics on the twin.
- [x] 5.2 Proof: the conformance suite, both sides executed: what the change reaches on a Mac, the whole suite in the
      pull request's run on Linux and Windows.

## 6. Material's buttons

- [x] 6.1 `MaterialTheme.Button`: the four recipes and the filled one for the five other groups, `All`, and
      `MinWidth = 58`, each value from the token file `design.md` names, at 41.1.19, with the file's name beside
      it. The slot's ladder stays as it is: sizes are slice 4's.
- [x] 6.2 `MaterialButtons.Elevated`.
- [x] 6.3 `MaterialPackageConformanceTests`: each recipe is complete (laid over `ButtonTheme.Default` it resolves
      to what it resolves alone, in every variant and disabled); `Elevated` resolves the same in every variant;
      and each value of the design's table is asserted by name against the theme's role.
- [x] 6.4 The package's `README.md` says which token files it states and at which version, and the three places
      Compose's own code departs from them.
- [x] 6.5 Proof: a golden per kind (filled, tonal, outlined, text, elevated) and state (rest, hovered, focused,
      pressed, disabled, each through `Simulated`) on the web and on Photon's Reference backend, with an
      assertion beside each of the token's value: the fill's colour as composited, the elevation's shadow, the
      label's colour. `docs/PROVING.md` 8: the golden alone proves nothing of a state.

## 7. The census and the catalog

- [x] 7.1 `SlotLeaf` gains a second value for a `ThemeColor`, a `CornerRadii` and a `TransitionSpec` where
      `StyleSample` has none, and the census's forms draw a button of every variant disabled, so every leaf of
      every recipe is read.
- [x] 7.2 Remove the 38 `Button` lines of `catalog-look/buttons-selection-and-progress.baseline.txt`
      (`EQ_UPDATE_CATALOG_LOOK=1`, a removal). No line is added: a `ButtonTheme.… moves nothing` the census
      names is a member `Button` does not hand to `ApplyTo`, and is fixed there.
- [x] 7.3 `CatalogCustomizationTests` and its baseline for the buttons' family: read, and corrected where a line
      names one of the six members.
- [x] 7.4 Proof: the census, `CatalogCustomizationTests`, `StyleCoverageTests` and `EnumValueAbiTests` green, and
      the full suites of `tests/eQuantic.UI.Web.Tests`, `tests/eQuantic.UI.Native.Engine.Tests` and
      `tests/eQuantic.UI.Conformance.Tests`.

## 8. Photon's own goldens

- [x] 8.1 A golden per variant and state of the SDK's own button on the web and on Photon's Reference backend,
      with an assertion beside each (the fill is the palette's member the recipe names), under `PhotonTheme` and
      under a theme that answers no slot and a palette of its own.
- [x] 8.2 Proof: the goldens are byte for byte what the same scenes drew on the branch as cut (1.1), which is
      the claim that the switch became data and nothing else.

## 9. Documentation, the ledger and the spec

- [x] 9.1 The wiki, on a branch of the wiki repository named exactly as this one, in English, Portuguese,
      Spanish, French and German: `DesignSystem` (a part look, a colour that names a role, a button's recipes,
      a named kind), `Styling` where it names a button's slot, and `Upgrading` (the six members and the line
      that replaces each, and the three things that change under `MaterialTheme`), under the version mark of
      the release it ships in. `WikiClaimsCompile` follows.
- [x] 9.2 `docs/design-systems/2452-…md`: slice 2's state, the line of C1 that said a state is a `StyleDiff`,
      open question 4 answered, and the gaps this found added to its section 3 with their slices.
      `docs/design-systems/README.md`: the plan's state line.
- [x] 9.3 `docs/ELEMENT-TREE-PLAN.md` 3.10 and `docs/PRINCIPLES.md` 15, where each says a slot's colour is left
      null for the component to read: a recipe names the role.
- [x] 9.4 One ledger entry under `docs/ledger/`, citing #2568.
- [x] 9.5 The company site (`../equantic-web`) searched for `ButtonTheme` and for what it says of a button's
      theme; its own pull request where a sentence no longer holds.
- [x] 9.6 `openspec archive a-part-takes-its-whole-look-from-one-value --yes`, then
      `./scripts/check-openspec.sh`.
- [x] 9.7 Proof: `./scripts/public-api.sh update` run and its diff read, the six removals and the arrivals the
      only lines; the wiki guards against the wiki branch (`EQ_WIKI_DIR`); `scripts/check-commit-messages.sh`.
