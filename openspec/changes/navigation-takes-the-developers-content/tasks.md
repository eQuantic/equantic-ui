## 1. The vocabulary, first (everything after it compiles against it)

- [ ] 1.1 `VisualNode`: `implicit operator VisualNode(Icons glyph)` and `implicit operator VisualNode(IconGlyph glyph)`, each `new Icon(glyph)` naming no size, colour or label, documented beside the conversion from `string`; their twins `VisualNode.fromIcons` and `VisualNode.fromIconGlyph` in `src/eQuantic.UI.Runtime/src/shared/vocabulary.ts`, next to `fromString`
- [ ] 1.2 `ContentStyle.HeadingLevel` (`int?`, 0 to 6, refused outside them on the accessor as `Text.HeadingLevel` is), carried by `ContentStyle.Merge` with the role, as `Type` is: an inner box that names a role without a level does not inherit the outer level; the twin's `ContentStyle` and its `merge`
- [ ] 1.3 `Text.HeadingLevel` and its constructor parameter become `int?` (null takes the box's); `TextLook` gains `HeadingLevel`, and `Text.Under` answers its own level, else the box's when the text took the box's role, else 0; the twin's `Text` and `under` likewise
- [ ] 1.4 Every reader of `text.HeadingLevel` reads `text.Under(look).HeadingLevel`: `WebLoweringVisitor.Text.cs` and the browser's lowering, `SemanticsVisitor.Text.cs` (it already carries `_content`), `EmailVisitor`, `eQuantic.UI.Testing`'s `AnnouncedTree`; `grep -rn 'HeadingLevel' src` and `grep -rn 'headingLevel' src/eQuantic.UI.Runtime/src` (the twin's `Text` in `vocabulary.ts`, its lowered shape in `shared/nodes.ts`) find no other reader
- [ ] 1.5 `./scripts/public-api.sh update` for `eQuantic.UI.Primitives`; read the diff: two conversions, one property, two widened members, and their `*REMOVED*` lines
- [ ] 1.6 Check: `ContentDefaults` tests on every producer (web server, web browser through vitest, Photon semantics, email) for a text that takes a box's heading, one that names its own role and does not, and one that says `headingLevel: 0`; the conversion tests in C# and in the twin, including a null `Icons?` lifted to no node; the conformance suite executed on both sides

## 2. The components (C# with its twin regenerated in the same step)

- [ ] 2.1 `AppBar(VisualNode title, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null, NavigationTheme? style = null)`; `Leading` and `Actions` lose their `init` (the cap of three stays on the constructor's assignment, its message unchanged); `Build` states on the padding box it already draws around the title `Content = { Role = Title, Type = <the title TypeStyle>, MaxLines = 1, HeadingLevel = 1 }`, and on the bar's own box `Foreground = TitleColor ?? TextPrimary` and `Content = { IconSize = Md }` (the title, the leading and the actions inherit the ink); no new box anywhere
- [ ] 2.2 `NavItem(VisualNode Icon, string Label, VisualNode? SelectedIcon = null)`, `BadgeCount` unchanged
- [ ] 2.3 `BottomNavigation` and `NavigationRail`: the pill draws `isActive ? item.SelectedIcon ?? item.Icon : item.Icon`, with the pill's own box stating `Foreground = tint` and `Content = { IconSize = BarIconSize ?? Md }` (the rail's `RailIconSize ?? Dense`); `Badge.Over` wraps the node as it wrapped the glyph; no new box
- [ ] 2.4 `NavigationRail(items, selected, onSelect, style, destinationBuilder, leading)`: `Leading` loses its `init`
- [ ] 2.5 `UI.cs`: the `AppBar` and `NavigationRail` factories mirror the widened constructors (`UiFactoryConformanceTests`)
- [ ] 2.6 Every call site: `samples/WalletMobile/WalletApp.cs` (three bars, two destination lists), `src/eQuantic.UI.Components/ListDetail.cs`, the `equantic-native` template's two shells (the drawer shell's `Icon(item.Icon, IconSize.Md, tint)` becomes `item.Icon` in a box stating that tint and size), and the tests that write `{ Leading = … }`, `{ Actions = … }` or compare `item.Icon` (`Wave2ComponentTests`, `HeadingOutlineTests`, `NavigationShellTests`, `NavigationAndCollectionSlots*`, `PressedFillPlacement*`, `PressSweepTests`, `ComponentCatalog`); `grep -rnE 'Leading *=|Actions *=' samples src/eQuantic.UI.Templates tests` finds no app bar or rail left
- [ ] 2.7 `./scripts/public-api.sh update` for `eQuantic.UI.Components`; read the diff. No `StatefulComponent` is touched (the three are `StatelessComponent`), so `AdoptConfig` and its baseline do not move; say so in the pull request
- [ ] 2.8 Twins: build `src/eQuantic.UI.Components` so `AppBar.ts`, `BottomNavigation.ts`, `NavigationRail.ts`, `UI.ts` and their maps are regenerated, never edited; the transpiled pins recorded again with `EQ_UPDATE_TRANSPILED=1`, the diff only the new parameters and the conversions' calls
- [ ] 2.9 Check: the variant matrix (`VariantMatrixTests`) for `AppBar`, `BottomNavigation` and `NavigationRail` run WITHOUT the update variable first; its expected diff is only the colour class moving from the `h1` and the `svg` to the box that hands it down, the `### css`, `### semantics` and `### photon` sections unchanged. Record that move with `EQ_UPDATE_VARIANT_MATRIX=1` only after reading it; any other line that moves is a defect. The parity fixture (`ComponentParityFixtureTests`) has no navigation component and does not move; run it to show so

## 3. The guard

- [ ] 3.1 `EQ_UPDATE_CATALOG_CUSTOMIZATION=1` on `CatalogCustomizationTests`: `navigation.baseline.txt` loses `AppBar.Title  text  #1549`, and the four `kept:` lines stay word for word
- [ ] 3.2 Check: the test passes without the variable; with `AppBar.Title` put back to `string` it fails naming the entry

## 4. Tests that fail without the change, on both targets

- [ ] 4.1 Web (`tests/eQuantic.UI.Web.Tests`, a `NavigationContentRealizerTests`): a node title (`Row` of an `Icon` and `Text("Acme")`) drawn with the text as the one `h1` and the icon beside it; a string title lowered as the variant pin lowers it; an action that is not an `IconButton` (a `Text`) drawn in the title colour; a fourth action refused; a destination whose icon is an `IconGlyph` of a pack drawn as its `svg` with the selection's tint, a destination whose icon names its own colour kept in it, a `SelectedIcon` node drawn only when selected, the `BadgeCount` badge over a node, the destination's `aria-label` its `Label` in every case
- [ ] 4.2 Photon (`tests/eQuantic.UI.Native.Engine.Tests`, a `NavigationContentTests`): the same trees, asserting the semantic tree (one heading named `Acme`, level 1; the destination named by its label, selected) and the paint (the glyph's tint, the icon size from the slot)
- [ ] 4.3 Both targets: the tabs template's pattern, one static `NavItem` list handed to a `BottomNavigation` and a `NavigationRail` inside an `AdaptiveNode`, draws every glyph in both arms on the web and in the selected arm on Photon, each destination pressable (design.md, the risk of a node placed twice)
- [ ] 4.4 Each test fails on main and on the most plausible wrong fix: a bar that wraps the title in a box of its own (the pins move), a pill that hands no `Foreground` (the glyph is drawn in the page's ink), a heading that reaches a text naming its own role
- [ ] 4.5 Check: the Web, Native.Engine, Components and Compiler suites through the host's lock, the Conformance suite whole, and `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`; the served runtime measured against its budget (`tests/eQuantic.UI.Server.Tests/Budgets`), a delta file only if it grows past what a change may add; `dotnet new equantic-native` with each shell built from the local feed; `samples/WalletMobile` and `samples/DefaultUIDashboard` built, and the dashboard's console opened in a browser with its rail and the wallet's bar looked at

## 5. Documentation and the ledger

- [ ] 5.1 The wiki's `Components` page in all five languages (English, `locale/pt-BR`, `locale/es`, `locale/fr`, `locale/de`): the app bar's `leading`, `title` and `actions` as nodes, a destination's `icon` and `selectedIcon` as nodes with a pack glyph shown, one commit on a wiki branch named like the pull request's
- [ ] 5.2 The wiki's `Upgrading` page in English and Portuguese: the `*REMOVED*` lines and one migration line per retyped or moved parameter, as proposal.md lists them
- [ ] 5.3 `docs/ledger/navigation-takes-the-developers-content.md`, one dated entry citing #1611 and #1549
- [ ] 5.4 Check: the wiki guards against the wiki branch (`EQ_WIKI_DIR` at a worktree of it), `LedgerTests`, `./scripts/check-openspec.sh`

## 6. Archive

- [ ] 6.1 `./scripts/openspec.sh archive navigation-takes-the-developers-content --yes` inside the pull request, before it merges, so `openspec/specs/catalog-customization` and `openspec/specs/content-defaults` match the code; `./scripts/check-openspec.sh` passes after it
