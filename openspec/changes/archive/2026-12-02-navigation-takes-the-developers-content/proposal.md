## Why

#1611 is the content half of #1549 (navigation takes the developer's own content, builders for its destinations,
and a style of its own), a family slice of #1545. Its style and builder half, #1610, is PR #2000. The family
decisions are #1580's (`openspec/changes/archive/2026-11-16-the-catalog-takes-the-developers-content-and-style`,
decisions 1 to 9) and the mechanism is #1577's
(`openspec/changes/archive/2026-11-23-content-takes-the-look-its-component-hands-down`): content takes the look its
component hands down, and a `string` is a node. No family has shipped its content half yet, so this change sets the
precedent the other four follow.

The capability it reveals is general: a ready-made component that draws the developer's content in its own chrome
must take that content as a node, not as a string, an enum value or one catalog component, and must hand it the look
it used to stamp on its own text and glyph, and the semantics it used to give it, from the nodes it already draws.
Today an app bar shows only a string as its title and at most three `IconButton`s as its actions, and a destination
shows only one of the twenty-five curated `Icons`: no icon pack's glyph, no avatar, no logo.

## What Changes

- **`AppBar`**: `title` becomes a `VisualNode`; `leading` and `actions` move into the constructor (#1580 decision 7)
  and `actions` widens from `IReadOnlyList<IconButton>?` to `IReadOnlyList<VisualNode>?`, with no cap: the
  constructor no longer throws on a fourth action, and the doc comment keeps spec B3's guidance (three, then an
  overflow menu). The new shape is
  `AppBar(VisualNode title, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null, NavigationTheme? style = null)`,
  and the factory mirrors it. The bar hands the title, on the box it already draws around it, the title's role, type,
  one line, and hands the bar's contents its ink and icon size on its own box.
- **The title is the screen's heading through its box, not its text**, as Flutter's `AppBar` wraps its title in
  `Semantics(header: true)`: the bar puts the title inside `MergeSemantics(title, headingLevel: 1)`, so the whole
  title is ONE heading named by what it holds, text or an image's label. The vocabulary's one addition for it is the
  constructor parameter `MergeSemantics(VisualNode child, int? headingLevel = null)`, which its factory mirrors;
  `Text.HeadingLevel` and `ContentStyle` do not change. The web lowers the heading to an `h1` when the title lowers to
  phrasing content only (a text, its runs, an inline glyph or image), so every text title stays an `h1`, and to a
  `div` with `role="heading"` and `aria-level` when it holds a box.
- **`NavItem`**: `Icon` and `SelectedIcon` become `VisualNode`, Flutter's `NavigationDestination(icon: Widget,
  selectedIcon: Widget?, label: String)`: `NavItem(VisualNode Icon, string Label, VisualNode? SelectedIcon = null)`.
  `Label` and `BadgeCount` stay. `BottomNavigation` and `NavigationRail` draw the node inside the pill and hand it the
  tint and the icon size they drew the glyph with, on the pill's own box, so `Icon(Icons.Mail)` is tinted by the
  selection as the glyph was.
- **`NavigationRail`**: `leading` moves into the constructor, after `destinationBuilder`, so the factory reaches it.
- **No conversion to a node is added.** A glyph is written as Flutter writes it, `Icon(Icons.Mail)` (or
  `new Icon(Icons.Mail)` where the file writes `new`), at every call site.
- **BREAKING** (preview): every signature above changes shape and nothing is kept beside it. The `*REMOVED*` lines of
  the `PublicAPI.Unshipped` files and one migration line per retyped, moved or relaxed member go into the release
  notes and the wiki's Upgrading page:
  1. `new AppBar("T") { Leading = l, Actions = [a] }` becomes `AppBar("T", leading: l, actions: [a])`.
  2. `AppBar.Actions` is `IReadOnlyList<VisualNode>?`: code that read an action as an `IconButton` casts it.
  3. `AppBar` takes any number of actions: code that relied on the `ArgumentException` for a fourth checks its own
     count.
  4. `AppBar.Title` is a `VisualNode`: `AppBar("Inbox")` is unchanged; code that read `bar.Title` as a `string` keeps
     the string it passed.
  5. The title's heading is its box: a text title is still an `h1`, now around the title's `span`; a title that
     holds a `Row` or another box is a `div` with `role="heading"` and `aria-level="1"`.
  6. `NavItem.Icon` and `NavItem.SelectedIcon` are `VisualNode`: `new NavItem(Icons.Mail, "Inbox")` becomes
     `new NavItem(Icon(Icons.Mail), "Inbox")`; code that drew `Icon(item.Icon, …)` draws `item.Icon` inside a box
     that states the tint and the icon size.
  7. `new NavigationRail(items, s) { Leading = l }` becomes `NavigationRail(items, s, leading: l)`.
- The family's baseline loses `AppBar.Title  text  #1549`; the four `kept:` entries stay with their reasons.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `catalog-customization`: a navigation component takes its content as nodes (the title, the leading, the actions,
  a destination's icon and its selected icon), the title is one heading through its box, and the family's baseline
  keeps only the entries kept with a reason.
- `screen-reader-parity`: a merged subtree can be one heading, named by what it holds, on both targets.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `MergeSemantics`'s widened constructor and its get-only `HeadingLevel`,
  its factory in `UI.cs`, and its hand-written twin in `src/eQuantic.UI.Runtime/src/shared/vocabulary.ts`.
- **Components** (`eQuantic.UI.Components`): `AppBar`, `NavItem`, `BottomNavigation`, `NavigationRail`, `UI.cs`,
  `ListDetail` (a call site); their transpiled twins under `src/eQuantic.UI.Runtime/src/shared/components/`.
- **Realizers**: none learns a component. The two that read a merge read its level: the web's lowering on the
  server (`WebLoweringVisitor.Semantics.cs`, `MergedReading.cs`) and its browser twin (`lowerMergeSemantics`,
  `mergeReading` in `lowering.ts`) write the merge's host as an `h{level}` when its lowered content is phrasing only,
  and as a `div` with `role="heading"` and `aria-level` otherwise, and Photon's semantics walk
  (`SemanticsVisitor.Merging.cs`) gives the merged stop the level, which the three bridges already turn into the
  platform's heading trait. The email walk passes a merge through, as it does today.
- **eqc**: nothing.
- **Templates and samples**: `WalletMobile`, the `equantic-native` template's two shells; `DefaultUIDashboard`'s
  `NavItem` is a local method, untouched.
- **Docs in the repository**: the handoff's B3 block (`docs/design/Photon DS - Phase B.dc.html`) and Phase A's
  rule list state "max 3" actions and the old signature, and `docs/HANDOFF-FIDELITY-AUDIT.md` quotes `AppBar.cs` lines
  this change removes (the throw, the title's `Text`), which `DocsIndexTests` reads; all of them follow here.
- **Public surface moves**: the `PublicAPI.Unshipped` files of `src/eQuantic.UI.Primitives` and
  `src/eQuantic.UI.Components`. The developer surface (`developer-surface.baseline.txt`) does not move.

Principles followed: 2 (a gap of the SDK, not one app's), 4 (written once; no realizer learns a component), 5 (no
target word: `leading`, `title`, `actions`, `icon` and `heading` would exist without the web), 6 (Flutter's `AppBar`,
`NavigationDestination`, `IconTheme` and `Semantics(header:)` answered first), 7 (the handoff is corrected here), 9
(the guard that fails), 13 (the old shapes go, with no conversion kept to spare the call sites), 15. Bent: none.
