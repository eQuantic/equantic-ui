# Tasks

Feature #2448, designed in #2449. Five pull requests, one per group below, each closing its own sub-issue of
#2448 (filed with `scripts/new-issue.py`, points in brackets, 35 in all). They land IN ORDER 1, 2, 3, 5, with
group 4 at any time before 5: every group builds and passes alone, and none but group 5 changes what a screen
draws, because until group 5 flips `Space.S4` from a constant to a step, a member that takes a `Space` receives
today's constants as literals. Group 3 needs group 2 (a slot's `Space?` flows into a node's `Space` member). Group
5 is last and archives the change. design.md §5 names each group's files and the lanes they meet.
Every group ends with `./scripts/public-api.sh update` read line by line (the `*REMOVED*` lines are the break
list of design.md §4) and with the check against the real thing.

## 1. The vocabulary, the theme's scale and its resolution on every target [8]

### The value and the scale (`eQuantic.UI.Primitives`)

- [x] 1.1 `Space` becomes a `readonly record struct Space(SpaceStep Step, float Value)` in
      `Theme/Tokens.cs`'s place (its own file, `Theme/Space.cs`), STILL carrying `public const float S1 … S16`
      and `Gutter` as today, so no call site moves in this group; `[ZeroConstructs]` naming the twin's
      constructor; the implicit conversion from `float` marked `[ConversionPassesThrough]` (the `SizeValue`
      precedent); `operator *(Space, float)`, `operator *(float, Space)` and unary `-` keep the step; no `+`.
      Verify: `SpaceTests` executes design.md §1's table (the probe's measured answers: `Column(12)` is
      `{None, 12}`, `(Space?)null ?? 12` is a `Space`, `2 * S2` is `{S2, 2}`, `S4 == 16` is false)
- [x] 1.2 `SpaceStep` (append-only, `None = 0, S1 = 1 … S16 = 16`, each value its multiple of the 4dp grid)
      and `SpaceScale` (a sealed record: `S1 … S16` in dp, `Default` with today's ten values, `OnGrid(unit)`,
      `Of(SpaceStep)`, `Resolve(Space)`), and `ResolvedInsets` (`Start`, `Top`, `End`, `Bottom`,
      `Horizontal`, `Vertical`). Verify: `EnumValueAbiTests` pins `SpaceStep`; `SpaceScaleTests` resolves
      every step on `Default` to today's constant and on `OnGrid(6)` to 6 × its value, and a literal to itself
- [x] 1.3 `IAppTheme.Spacing => SpaceScale.Default`; `PhotonTheme` and `MaterialTheme` state theirs (today's
      values); `OverriddenTheme` forwards it (`OverriddenThemeTests` fails until it does), and
      `AppThemeExtensions.With` gains `SpaceScale? spacing = null` laid over the wrapped theme's, with its TS twin.
      Verify: the `OverriddenThemeTests` member walk; a theme that states no scale resolves `S4` to 16;
      `PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)).Spacing.S4` is 24 on both sides

### The twin and the wire

- [x] 1.4 The runtime's `Space` twin in `value-types.ts` (`step`, `value`, `static from(number | Space)`,
      `times`, `negate`), `SpaceScale` with `resolve`, and the theme's wire shape gains `spacing`
      (`theme-bridge.ts`, the C# writer of the theme's JSON); the design-system generator
      (`DesignSystemTsGenerator`) keeps writing `Space`'s constants in this group. Verify:
      `theme-bridge.spec.ts`'s round trip with a 6-grid scale; `TestRuntime` green

- [x] 1.4a Where a distance is resolved is a parameter, for the fluid spacing of #1039 (design.md §2.3a):
      `LayoutMetrics` (`Layout/LayoutMetrics.cs`, a non-positional struct, `float? WindowWidth { get; init; }`);
      `SpaceScale.Of(step, at = default)` and `Resolve(space, at = default)`, the twin's `of(step, at?)` and
      `resolve(space, at?)`; `Space.IsLiteral` used by the resolver and both writers; `*` and unary `-` (and the twin's
      `times`, `negate`) written as `with`. `MeasureVisitor.Resolve` passes `LayoutContext.WindowWidth`. Verify:
      `SpaceScaleTests` and `space-scale.spec.ts` resolve under three `LayoutMetrics` to the same numbers

- [x] 1.4b The client reads the vocabulary as C# does (design.md §2.3b), from the gate review of slice 1: the interface
      default reads nothing of the theme, the theme carries its scale, a literal is the number it crosses as, `SpaceScale`
      takes the config bag, `Space`'s operators are the twin's statics (eqc calls a vocabulary operator's static), a rung is
      declared in px even at zero and the wire writes it exactly. Verify: `SpaceVocabularyConformanceTests`, executed on
      both sides, fails on each before its fix

- [x] 1.4c From the review before the pull request: a positional struct of the vocabulary written `new Space { Step = … }`
      builds its zero and is assigned what the initializer names (eqc handed the config to the twin's first parameter, so
      `EdgeInsets` had it too), and a step that is no rung throws `ArgumentOutOfRangeException` in the browser. Verify:
      `AStructOfTheVocabulary_IsBuiltFromTheMembersItsInitializerNames` and `AStepThatIsNoRung_ThrowsWhatDotNetThrows`

### Resolution on each producer

- [x] 1.5 Web, C#: `TokenCss.Space(Space)` writes `var(--eq-space-s4)` for a step (`calc(var(--eq-space-s4) *
      2)` for a factor) and `TokenCss.Px` for a literal; `ThemeStylesheet` writes the ten `--eq-space-*` of
      `:root` from `theme.Spacing`; `WebLoweringVisitor.LowerTheme` writes the SPACE SCOPE (the ten variables
      as custom properties on its child's element) where the `Theme`'s scale differs from the one in effect,
      and nothing where it is the same, beside the face scope (#2300); `ScopeRoot` the same for a bridge.
      Verify: a lowering test of a `Theme(OnGrid(6))` over a box writes the ten variables once on the child,
      and a `Theme` with today's scale writes no byte more than before (the pinned markup unchanged)
- [x] 1.6 Web, TypeScript twin: the same in `lowerInherited` / `scopeWhereFacesDiffer`'s sibling and the
      space writer of the shared lowering. Verify: a conformance case lowering the same `Theme` tree on both
      sides writes byte-identical markup, and hydration of a server page under a 6-grid `Theme` reports no
      mismatch
- [x] 1.7 Photon: `MeasureVisitor` holds `_spacing` beside `_faces`, the app theme's scale at the root and a
      `Theme`'s under it, put back after it; `Resolve(Space)` and `Resolve(EdgeInsets)` on the visitor, and
      the intrinsic walks take the scale they are measured under. Verify: a measure test resolving a step
      under a nested `Theme` and its sibling outside it. Done as: the scale is read from the theme `_faces` already
      holds (one field, so the two cannot disagree), `Resolve(EdgeInsets)` waits for `EdgeInsets.Resolve` in group 2,
      and a `Theme` floors at zero in the intrinsic walks today (an `InheritedComponent` is no `SingleChildNode`), so
      none carries a scale there
- [x] 1.8 Email: the realizer resolves a `Space` against the theme it renders with, to px (no `var()`: mail
      clients drop custom properties). Verify: an email test of a 6-grid theme resolves a step to 24 and a section's
      components build with its scale; `padding:24px` itself waits for group 2, where `EdgeInsets` takes a `Space`
- [x] 1.9 Docs: the wiki's theming page (all five languages) gains "A theme states its spacing scale" under
      the release's version mark; a ledger file under `docs/ledger/` cites #2448. Check against the real
      thing: `DefaultUIDashboard` served, `:root`'s `--eq-space-s4` read in the browser's computed style is
      `16px`, and with the sample's theme answering `OnGrid(6)` it is `24px`; nothing else on the page moved

## 2. The layout vocabulary takes a `Space` [8]

- [x] 2.1 `EdgeInsets(Space Start, Space Top, Space End, Space Bottom)`, `All(Space)`, `Symmetric(Space,
      Space)`, `Resolve(SpaceScale) → ResolvedInsets`; `Horizontal` and `Vertical` GO;
      `BoxConstraints.Deflate(ResolvedInsets)`. Verify: RS0016/RS0017 list exactly design.md §4's lines for
      these types; `EdgeInsets.All(12)` and `EdgeInsets.All(Space.S4)` (still a constant here) both compile
- [x] 2.2 `FlexNode.Gap`, `RunGap`; `Row`/`Column` constructors and the `UI.Row`/`UI.Column` factories
      (`Space gap = default`, `Space? runGap = null`); `Grid.Gap`, `RowGap`, its constructor and factory;
      `Spacer.FixedLength`, `Spacer.Fixed(Space)`, `UI.Gap(Space)`; `Positioned`'s four offsets (`Space?`),
      the fractions stay `float?`; `Pinned.Offset`; `Anchored.Gap`; `Sortable.Indent` (`SortPlacement`'s
      algorithms keep taking the resolved `float`). Verify: the solution builds with no source change at any
      call site that passes a number or a `Space.Sn`; `ComponentFactoryTests` (factories mirror their widest
      constructor) green
- [x] 2.3 Web lowering, C# and TypeScript twin, of every member in 2.1 and 2.2 through 1.5's writer; every
      `.Horizontal` / `.Vertical` read in the lowering replaced by a `calc()` of the two sides where a step
      is in it, or the px where both are literals. Verify: the served-markup pins move BY NOTHING (every value is
      still a literal), the transpiled pins (`EQ_UPDATE_TRANSPILED`) move only where a number crosses a call, which
      writes `Space.fromFloat(16)` for the 16 it was (a conversion passes through only into a twin's construction,
      #2425), and the conformance suite executes both sides green
- [x] 2.4 Photon: every read in `MeasureVisitor.*` (28 measured `.Horizontal`/`.Vertical` sites, the gaps,
      `InsetsOf`) resolves through 1.7; `PatternPlacement`, `EmitVisitor.Chrome`/`.Containers` and
      `PhotonHost` read the resolved geometry the measure recorded, never an unresolved `Space`. Verify: the
      Photon layout and golden-image suites unchanged
- [x] 2.5 Email lowering of the same members. Verify: the email pins unchanged
- [x] 2.6 Check against the real thing: `DefaultUIDashboard` in a browser and `PhotonDesktop` on macOS, both
      pixel-identical to `main` (the README captures' targets compared, not retaken)

## 3. The component slots and the control ladder take a `Space` [8]

- [x] 3.1 Every spacing member of a slot record (design.md §4's list: 69 `float?` members become `Space?`;
      the `EdgeInsets?` ones keep their type) and their `Merge`; `ControlsTheme.PaddingX` becomes a
      `SpaceDensityLadder?` and `ControlsTheme.Gap` a `SpaceLadder?` (the new rung records); `Sizing.PaddingX`
      and `Sizing.Gap` return `Space`; `Divider.LeadingInset` becomes `Space?`. Verify: a new
      `SpacingMembersAreSpacesTests` walks every record under `Theme/` and every component by reflection and
      fails on a member named `…Gap`, `…Padding…`, `…Inset`, `…Indent`, `…Margin`, `…Gutter`, `…Spacing` or
      `…Space` typed `float`/`float?` (its baseline of exceptions may only shrink)
- [x] 3.2 `ControlMetrics` and every component that reads a slot's spacing pass the `Space` on to the node,
      or resolve it with `context.Theme.Spacing` where it computes a number. Verify: the catalogue's pins
      unchanged; `CatalogCustomizationTests` green
- [x] 3.3 The twins: `theme-slots.ts`, the generated design system's slot defaults and `Merge`s carry `Space`
      (a number on the wire stays a number, through `Space.from`). Verify: `component-parity.spec.ts` and the
      theme-slot round trip green
- [x] 3.4 `MaterialTheme`, `eQuantic.UI.Spreadsheets` (`FormulaBar`, `NameBox`, `StatusBar`,
      `Spreadsheet.CellPadding`), `eQuantic.UI.Sheet` (`SheetGrid.CellPadding`) and `eQuantic.UI.Charts`
      compile against the new types. Verify: those projects' suites green
- [x] 3.5 Check against the real thing: the dashboard's component gallery in a browser and `PhotonDesktop`,
      pixel-identical to `main`

## 4. eqc: a read of a `static readonly` field is effect-free in argument order [3]

- [ ] 4.1 `BoundArguments.PassedAsWritten`'s `Fixed` also holds a read of a `static readonly` field of a type with
      no explicit static constructor (`beforefieldinit`, read from the symbol, never from a name), so a named call
      written out of the signature's order binds no temporary for it (design.md §5). Verify: a compiler test of a
      call passing `EdgeInsets.Zero` and `SizeValue.Fill` as named arguments written out of the signature's order
      emits no temporary, and the same with a field of a type that has an explicit static constructor still does; the transpiled pins that shrink are regenerated
      (`EQ_UPDATE_TRANSPILED=1`) and read line by line, every change being a temporary that went
- [ ] 4.2 Prove the claim design.md marks as unmeasured: a conformance case of a named call written out of order
      whose arguments are a `static readonly` read and a call with a side effect executes identically in .NET and
      in the browser
- [ ] 4.3 Check against the real thing: the conformance suite executed on both sides, and `DefaultUIDashboard`
      served with its bundle no larger than `main`'s

## 5. The flip: a step resolves through the theme [8]

- [ ] 5.1 `Space.S1 … S16` and `Gutter` become `static readonly Space` steps (`Gutter` = `S4`); the
      design-system generator writes them as steps of the twin, and a default a hand-written twin repeats as a number
      (`Anchored`'s gap, 4) becomes the step too. Verify: the build's errors are EXACTLY the sites
      that meant a number (CS0029 and CS0019, as measured), each fixed by resolving with `context.Theme.Spacing`
      (or the theme the code editor's metrics are measured in), never by writing the old number back; the review
      also greps `== Space.` and `Space.S[0-9]+ ==`, which compile and compare a step with a literal
- [ ] 5.2 `Sizing.PaddingX`/`Gap` and every default that is a step today now resolve per subtree; the
      runtime-provided components (`CodeBlock`, `CodeCompletionView`, `CodeGoToView`, `CodeHoverCard`,
      `CodeSignatureCard`, `CodeEditor`, `BarChart` …) compute their geometry from the theme they draw in; the
      templates (`equantic-app`, `equantic-native`) build. Verify: the transpiled pins move only where a step became
      a read of the twin's step and the markup only where a step became `var(--eq-space-…)`; the served runtime's
      budget measured, and raised only by the measured growth, stated in the pull request
- [ ] 5.3 The test of the feature, on each target: one screen (a `Column(gap: Space.S4, padding:
      EdgeInsets.All(Space.S2))` of three boxes, a `Row(gap: 12)` and a `Chip`) drawn under `PhotonTheme` and under
      a theme answering `SpaceScale.OnGrid(6)`, the screen unchanged: on the web (server markup holding
      `var(--eq-space-s4)`, and the browser's computed `gap`/`padding`: 16→24, 8→12, the literal 12 stays 12, the
      chip's inline padding 12→18) and on Photon (`PhotonTester`'s laid-out rects, the same numbers); and the NESTED
      variant, the same column inside `Theme(theme.With(spacing: SpaceScale.OnGrid(6)))` beside one outside it.
      Verify: it fails before 5.1, and with design.md §6's likeliest wrong fix (resolution through the root theme)
- [ ] 5.4 The catalogue test of the second wrong fix: the code-editor family and `BarChart` drawn under
      `SpaceScale.OnGrid(8)`, every resolved gap and padding that is a step by default exactly doubled
- [ ] 5.5 Conformance: a case per resolution rule (a step, a literal, a factor, a negative offset, a nested
      `Theme`) executed on both sides
- [ ] 5.6 Docs: the wiki's Upgrading page (five languages) carries design.md §7's migration note and the
      `*REMOVED*` lines of groups 1 to 5; the theming page shows a 6-grid theme; a ledger file citing #2448.
      Check against the real thing: `DefaultUIDashboard` under a 6-grid theme in a browser and `PhotonDesktop` on
      macOS, screenshots compared side by side with the default grid, and the README captures unchanged under the
      default theme
- [ ] 5.7 `./scripts/openspec.sh archive spacing-is-a-theme-token --yes` in this pull request, before it merges, and
      `./scripts/check-openspec.sh` green
