## Why

#1611 is the content half of #1549 (navigation takes the developer's own content, builders for its destinations,
and a style of its own), a family slice of #1545. Its style and builder half, #1610, is PR #2000. The family
decisions are #1580's (`openspec/changes/archive/2026-11-16-the-catalog-takes-the-developers-content-and-style`,
decisions 1 to 9) and the mechanism is #1577's
(`openspec/changes/archive/2026-11-23-content-takes-the-look-its-component-hands-down`): content takes the look its
component hands down, and a `string` is a node. No family has shipped its content half yet, so this change sets the
precedent the other four follow.

The capability it reveals is general: a ready-made component that draws the developer's content in its own chrome
must take that content as a node, not as a string or an enum value, and must hand it the look and the semantics it
used to stamp on its own text and glyph. Today an app bar can show only a string as its title and only
`IconButton`s as its actions, and a destination can show only one of the twenty-five curated `Icons`: no icon pack's
glyph, no avatar, no logo.

## What Changes

- **`AppBar`**: `title` becomes a `VisualNode`; `leading` and `actions` move into the constructor (#1580 decision 7)
  and `actions` widens from `IReadOnlyList<IconButton>?` to `IReadOnlyList<VisualNode>?`, still at most three. The
  bar hands the title the look it drew its own text in (the title role, the record's title type, one line, the
  title colour) and the screen's level-1 heading. The new shape is
  `AppBar(VisualNode title, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null, NavigationTheme? style = null)`,
  and the factory mirrors it.
- **`NavItem`**: `Icon` and `SelectedIcon` become `VisualNode` (`NavItem(VisualNode Icon, string Label, VisualNode?
  SelectedIcon = null)`); `Label` and `BadgeCount` stay. `BottomNavigation` and `NavigationRail` draw the node inside
  the pill and hand it the tint and the icon size they drew the glyph with, so a bare glyph is tinted by the
  selection as before.
- **`NavigationRail`**: `leading` moves into the constructor, after `destinationBuilder`, so the factory reaches it.
- **The vocabulary**: `VisualNode` gains two conversions beside the one from `string`, from `Icons` and from
  `IconGlyph`, each to the `Icon` of it that names nothing; their twins are `VisualNode.fromIcons` and
  `VisualNode.fromIconGlyph`. So `new NavItem(Icons.Mail, "Inbox")` reads as it does today, and a pack's glyph
  (`Lucide.House`) is a destination's icon for the first time.
- **The vocabulary**: `ContentStyle` gains `HeadingLevel`, the level a `Text` that names none takes when it took the
  box's role, and `Text.HeadingLevel` becomes `int?` (null takes the box's). This is how a title that arrives as a
  `string` stays the screen's `h1` without the bar reading the developer's tree.
- **BREAKING** (preview): every signature above changes shape; nothing is kept beside it. The `*REMOVED*` lines
  of `PublicAPI.Unshipped.txt` and one migration line per retyped or moved parameter go into the release notes and
  the wiki's Upgrading page:
  - `new AppBar("T") { Leading = l, Actions = [a] }` becomes `AppBar("T", leading: l, actions: [a])` (or
    `new AppBar("T", leading: l, actions: [a])`): the two init members are constructor parameters now.
  - `AppBar.Actions` is `IReadOnlyList<VisualNode>?`: code that read an action as an `IconButton` casts it.
  - `AppBar.Title` is a `VisualNode`: code that read it as a `string` reads the text it was built from, or keeps
    the string it passed.
  - `NavItem.Icon` and `NavItem.SelectedIcon` are `VisualNode`: a curated or a pack glyph still converts; code that
    compared `item.Icon == Icons.Mail` keeps the glyph it built the item from.
  - `new NavigationRail(items, s) { Leading = l }` becomes `NavigationRail(items, s, leading: l)`.
  - `Text.HeadingLevel` is `int?`: a reader reads `text.Under(look).HeadingLevel`.
- The family's baseline loses `AppBar.Title  text  #1549`; the four `kept:` entries stay with their reasons.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `catalog-customization`: a navigation component takes its content as nodes (the title, the leading, the actions,
  a destination's icon and its selected icon), and its baseline keeps only the entries kept with a reason.
- `content-defaults`: a glyph converts to a node, and a text that names no heading level takes its box's.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `VisualNode` (two conversions), `ContentStyle.HeadingLevel`,
  `Text.HeadingLevel` widened, `TextLook.HeadingLevel`; the runtime's hand-written twin in
  `src/eQuantic.UI.Runtime/src/shared/vocabulary.ts`.
- **Components** (`eQuantic.UI.Components`): `AppBar`, `NavItem`, `BottomNavigation`, `NavigationRail`, `UI.cs`,
  `ListDetail` (a call site); their transpiled twins under `src/eQuantic.UI.Runtime/src/shared/components/`.
- **Realizers**: no component knowledge moves into one. The producers that read a text's heading level read it
  through `Text.Under` (the web's lowering on the server and in the browser, Photon's semantics walk, the email
  realizer, `eQuantic.UI.Testing`'s announced tree); nothing else in a realizer changes.
- **eqc**: nothing; the two conversions cross by the rule `IconGlyph.fromIcons` and `VisualNode.fromString` already
  follow.
- **Templates and samples**: `WalletMobile`, the two native shells of `equantic-native` (`AppBar(label)` keeps
  compiling), `DefaultUIDashboard` (its `NavItem` is a local method, untouched).
- **Public surface moves**: `src/eQuantic.UI.Primitives` and `src/eQuantic.UI.Components` `PublicAPI.Unshipped`
  files. The developer surface (`developer-surface.baseline.txt`) does not move: no MSBuild property, setting or
  template parameter changes.

Principles followed: 2 (a gap of the SDK, not one app's), 4 (written once; no realizer learns a component), 5 (no
target word: `leading`, `title`, `actions`, `icon` are Flutter's), 6 (Flutter's `AppBar`, `NavigationDestination`,
`IconTheme` and `Semantics(header:)` answered first), 9 (the guard that fails), 13 (the old shapes go), 15. Bent:
none; the one compromise, a heading handed down by role rather than a semantics node over the subtree, is design.md's
decision 3, and its better form waits on #1935.
