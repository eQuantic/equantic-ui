# Tasks

Five slices, each a pull request with a change of its own that takes over its group here and its requirements
(`design.md`, "The slices"). Inside a group the order is the engineers': the vocabulary before a realizer, a realizer's
C# with its TypeScript twin in the same commit, the components after both, the documents last.

## 1. Measure what the design rests on (before the first edit of each slice)

- [ ] 1.1 What each of the nine components says (role, name, selected, heading level) on the web and in Photon's
      semantics, and what the arrow keys do in a tab strip, pinned as they are; the variant matrix, the transpiled pins,
      `ThemeBridgeTests` and the family's census file as cut.
- [ ] 1.2 The theme's JSON in bytes under `PhotonTheme` and `MaterialTheme`, and the served runtime's size, as cut.
- [ ] 1.3 On a tree that holds #1561 (pull request #3107), before anything is added to it, on both targets: a `Hero`
      of one tag that is in the first of three cells and, after a rebuild, in the third, flies; with a `shuttle` that
      draws a box of its own it keeps its corners where the default picture is cut; two rows that change in one commit
      with one tag fly neither and say so; a Hero in a box that scrolls flies over what stands beside the box. Each
      written as a test that fails, which N1 and N2 turn green.
- [ ] 1.4 On both targets: a box's fixed width a rebuild changes from 0 to 56 glides about its centre in a centred
      stack, and the row that holds the stack does not move.
- [ ] 1.5 In the same three browsers: a paused animation whose delay is `calc(var(--eq-collapse) * -1s)` draws its
      keyframes at the curve's value for five fractions, 0 and 1 among them, and at 0 with the property unset.
- [ ] 1.6 On Photon and on the web: a grid of three tracks (`Flex`, `Auto`, `Flex`) with a start of 48, an end of 96
      and a middle of 120, then of 400, in a row of 360: where the middle stands.
- [ ] 1.7 The same screens in Compose's Material 3 (a primary and a secondary tab row, a short navigation bar, a rail, a
      small, a medium and a large top app bar, at rest, selected, hovered and half collapsed), captured once and kept
      beside the goldens: what `MaterialTheme` is compared with.

## 2. N1: a Hero flies inside the scope it stands in (under #193, beside #1561; after #3107 is on `main`) (#3121)

- [ ] 2.1 `HeroScope` in the vocabulary, its factory, `NodeKind` appended, `IVisualNodeVisitor`'s member; `HeroSide`'s
      scope and the filter in `HeroFlights.Commit`, with the notice's words ("in a scope"); the twins. Every realizer
      fails to build until it visits the scope.
- [ ] 2.2 Photon: the paint walk marks a scope's end in the display list and hands each Hero its scope; `HeroClock`
      draws a scope's shuttles there, under the clips and the transform in force, and the screen's at the frame's end
      as before.
- [ ] 2.3 The web: the lowering marks the scope's element, C# and TypeScript; `shared/heroes.ts` draws a scope's flights
      in a layer inside it, out of the document around each write and cut by the nearest box that clips, as the
      placeholder is. The email realizer draws the scope's child.
- [ ] 2.4 `PublicAPI.Unshipped.<branch>.txt` in each project; the served runtime's delta; the two sentences of the
      `motion` spec #1561 wrote ("a tag names one Hero on a screen", "every shuttle SHALL be drawn above the page")
      modified in this slice's own change; read each diff.
- [ ] 2.5 Proof: `HeroFlightsTests` for two scopes that change in one commit, a Hero that would leave its scope, and a
      scope that leaves with its page; on both targets and in a browser, a row inside a box that scrolls whose mark
      flies from a cell out of view with no pixel outside the box at the start, the middle and the end; a mark in a
      scope under a row of labels stays under them in flight; every test of #1561 unchanged and green. Each assertion
      seen failing first without the fix and with the most plausible wrong one (the tag filtered and the flight still
      drawn over everything).
- [ ] 2.6 The wiki's section on Heroes in five languages, a subsection under the release's mark; the ledger entry
      citing the slice's issue; `docs/FLUTTER-PARITY.md`'s row for `HeroControllerScope`; the company site searched
      for what it says of Heroes.

## 3. N2: tabs (#3124)

- [ ] 3.1 `TabsTheme`, `TabsParts`, `TabIndicatorSize`, `TabsOverflow` with their `Merge`; `NavigationTheme.Tabs` and
      the tab strip's part of `Default`; the tab members of `NavigationTheme` go. Their twins and the bridge's pin, read
      line by line. `EnumValueAbiTests`' baseline.
- [ ] 3.2 The one order the family lays a part's layers and its `Selected` set in, written once.
- [ ] 3.3 `Tabs.Build`: the parts from the slot; the indicator by `IndicatorSize`; the cells in a `HeroScope`, inside
      what scrolls, and the selected tab's indicator a `Hero` whose shuttle draws the indicator's own box and whose
      path lengthens it by `IndicatorStretch`; the divider only where one is stated; `Overflow.Scroll` with the selected
      tab brought into view. It reads no variant's colours and no colour of the theme.
- [ ] 3.4 `PhotonTheme` answers the default, the handoff's travel among it (200 ms, a stretch of 0.15), and
      `docs/design/tokens.json` states both; `MaterialTheme` states the primary tabs and `MaterialTabs.Secondary` from
      the files `design.md` D8 names.
- [ ] 3.5 Proof: the matrix's `Tabs` file regenerated and its diff read line by line (the Hero's mark and the scope's,
      and nothing else), its goldens at rest unchanged by a pixel under `PhotonTheme`; under each theme on both targets
      the indicator's rectangle and corners at the start, the middle and the end of its flight to the third tab (15%
      longer at the middle under `PhotonTheme`, as wide as each label and never under 24 under `MaterialTheme`); a
      second press half way; Reduce Motion; two strips on one page that change in one commit, each flying its own; the
      label's three colours by state in a browser test that hovers and presses; a strip of twelve tabs that scrolls and keeps the selected one
      in view under the arrow keys; what a strip says unchanged against 1.1; goldens with an assertion beside each,
      compared with 1.7.
- [ ] 3.6 The census: the family's lines for `Tabs` gone or `kept:`; a source test for `Tabs.cs`. The wiki's Fields
      and Styles page in five languages under the release's mark, the ledger entry, the company site searched.

## 4. N3: the navigation bar and the rail (#3127)

- [ ] 4.1 `DestinationsTheme`, `DestinationParts` with their `Merge`; `NavigationTheme.Bar` and `.Rail` and their part
      of `Default`; the bar's, the rail's and the shared pill members go. Twins and the bridge's pin.
- [ ] 4.2 `BottomNavigation.Build` and `NavigationRail.Build`: the stack of indicator, state layer and icon; the state
      layer only where a layer states one; the label a part.
- [ ] 4.3 `PhotonTheme` answers the default; `MaterialTheme` states the bar and the rail from the files D8 names, and
      `MaterialBars.Tall`.
- [ ] 4.4 Proof: the two components' matrix cells and transpiled pins regenerated and their diff read line by line (the
      indicator beside the icon, and nothing else); their goldens unchanged by a pixel under `PhotonTheme`; under
      `MaterialTheme` the bar 64 tall, the indicator 0, then about half, then 56 by 32 about one centre while the
      icon's rectangle does not move, on both targets; a hovered destination's state layer in a browser; a badge
      over an icon where it stood; what a destination says unchanged against 1.1; compared with 1.7.
- [ ] 4.5 The census, a source test per file, the wiki in five languages, the ledger entry, the company site searched.

## 5. N4: app bars (#3128)

- [ ] 5.1 `BoxStyle.CollapseCurve` in the vocabulary and its twin; the web's lowering as 1.5 found it; Photon's blend
      through the curve. `StyleCoverageTests` fails until both draw it. If 1.6 found a flex track that does not hold
      what it holds on one target, the grid is changed there first, with its own cross-pin.
- [ ] 5.2 `AppBarTheme`, `TitleAlignment`, `TitleCollapse` with their `Merge`; `NavigationTheme.AppBar` and its part of
      `Default`; the bar's and the title's members go. `AppBar(subtitle:)`, `SliverAppBar(subtitle:, size:)`, their
      factories and twins.
- [ ] 5.3 `NavigationToolbar`, `AppBar.Build`, `SliverAppBar.Build`: the parts from the slot; a centred title; the
      subtitle outside the heading; the expanded height by size; `Crossfade` with the toolbar's title the one heading
      and the expanded one excluded from the accessibility tree.
- [ ] 5.4 `PhotonTheme` answers the default; `MaterialTheme` states the small, medium and large bars and
      `MaterialAppBars.CenterAligned`, `.MediumFlexible` and `.LargeFlexible` from the files D8 names.
- [ ] 5.5 Proof: the matrix's `AppBar` and `SliverAppBar` files byte for byte under `PhotonTheme`; under
      `MaterialTheme` on both targets a large bar at five fractions of its collapse (its height, each title's opacity
      against the curve, the container's colour), one heading at each, in the browser's accessibility tree and in
      Photon's; a small bar's fill once content is under it, with no shadow; a centred title with one action, with
      three, and too long; right to left; compared with 1.7.
- [ ] 5.6 The census, source tests, the wiki's Components page (the app bar's sections, each change a subsection under
      its own mark) in five languages, the ledger entry, the company site's ten `AppBar(` calls read for what moves.

## 6. N5: breadcrumb, pagination and the page indicator (#3129)

- [ ] 6.1 `BreadcrumbTheme`, `PaginationTheme`, `PageIndicatorTheme` with their `Merge`; their part of `Default`; the
      remaining members of `NavigationTheme` go, and the record holds its seven records and nothing else.
- [ ] 6.2 The three components read their parts; the census draws the cells its three "read in no cell" lines name (a
      page indicator past eight pages, a pagination with an ellipsis).
- [ ] 6.3 Proof: the three matrix files byte for byte under `PhotonTheme`; a theme that states a selected page's fill
      and a separator's glyph draws both, on both targets; what each says unchanged against 1.1.
- [ ] 6.4 The family's census file holds only `kept:`; the plan's row for slice 10 says what was delivered; the wiki,
      the ledger entry; `./scripts/check-openspec.sh`.
