## Context

#1611 is the content half of #1549. The style and builder half, #1610 (PR #2000), leaves the family in this shape:
`AppBar(string title, NavigationTheme? style = null)` with `Leading` (`VisualNode?`) and `Actions`
(`IReadOnlyList<IconButton>?`, refused past three) as `init` members; `BottomNavigation` and `NavigationRail` taking
`(items, selected, onSelect, style, destinationBuilder)`, the rail with `Leading` as an `init` member; and
`NavItem(Icons Icon, string Label, Icons? SelectedIcon = null) { BadgeCount }`. The family's baseline
(`tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/navigation.baseline.txt`) then holds five lines: one
owed (`AppBar.Title  text  #1549`) and four kept (`Crumb.Destination`, `Crumb.Label`, `NavItem.Label`, `Tabs.Labels`).

What the guard measures (`CatalogCustomizationTests.CarriesText`): a `string`, a sequence or map of text, or a
delegate answering text. It does NOT measure a glyph: `NavItem.Icon` (`Icons`) and `AppBar.Actions` (a list of one
catalog component) were never entries, so the guard cannot see this change's other half. That gap is #2001.

The two mechanisms this builds on are on main. #1577: `BoxStyle.Content` (a `ContentStyle` of role, type, line limit,
alignment and icon size) beside `BoxStyle.Foreground`, carried down every producer's walk, and `VisualNode`'s
conversion from `string`. #1580: content is a node named as Flutter names it (decision 1), an item's name stays a
string (4), a repeated part has a builder that draws content while the component keeps the chrome (5), all of it a
constructor parameter (7). And #1567: `MergeSemantics`, a subtree heard as one stop named by what it says, on both
targets.

No family has shipped its content half. This one is the first, so decision 1 is written as the rule the other
families (#1547, #1548, #1550, #1551) follow, and the rest as navigation's application of it.

How Flutter solves it, element by element (docs/FLUTTER-PARITY.md, section 3: the `WidgetStateProperty` row records
`BoxStyle.Foreground` as the colour half of `DefaultTextStyle` and `IconTheme`; the `MergeSemantics` row records
#1567's node):

- `AppBar(leading: Widget?, title: Widget?, actions: List<Widget>?)`. The bar wraps the title in a
  `DefaultTextStyle` of `titleTextStyle` with one line, and in `Semantics(header: true, namesRoute: true)`: the
  heading is a semantics node around the title, never a property of a `Text`. It wraps the leading and the actions
  in an `IconTheme` of its `foregroundColor`, lays the actions in a `Row` with no spacing of its own, and caps nothing:
  Material's "three, then an overflow menu" is guidance.
- `NavigationDestination(icon: Widget, selectedIcon: Widget?, label: String)`: the glyph is a widget the app writes
  as `Icon(Icons.home)`, the label a string (the destination's name and its tooltip). The bar wraps the icon in an
  `IconTheme` whose colour and size follow the selection, and a badge is the app's composition. The other two
  destination types are the same shape, except the rail's label.

The question is about the FIRST tree (principle 6): what a `VisualNode` the developer hands over says, and what the
component's own nodes around it say. No element or render object learns anything new.

## Goals / Non-Goals

**Goals:**

- The app bar's leading, title and actions and a destination's icon and selected icon are nodes, as constructor
  parameters, on the web and on Photon.
- The title is one heading, whatever it holds.
- The rule, stated so the other families' content halves follow it without a design of their own.

**Non-Goals:**

- A destination's, a tab's or a crumb's NAME as a node: they stay `NavItem.Label`, `Tabs.Labels` and `Crumb.Label`,
  drawn by #1610's builders (#1580 decision 5).
- Teaching the guard to measure a glyph (#2001).
- The title as the focus anchor after navigation (Flutter's `namesRoute`), which the audit's B3 row keeps open.

## Decisions

### 1. The rule of a content half (the precedent)

Where a component draws what the developer gives it, the parameter is a `VisualNode` in the constructor, under
Flutter's slot name. The component hands the content, on a box it ALREADY draws, everything it used to stamp on its
own text or glyph: the colour (`BoxStyle.Foreground`), the type, line limit and icon size (`BoxStyle.Content`). What
the part MEANS to a reader (a heading, a group) is a semantics node the component puts around the content, never a
property it stamps on a `Text` inside, and never handed down to every text. The component never inspects the node it
was handed (#1580 decision 3). The call sites change to write the node: a `string` already is one (#1577), and
anything else is written as the node it is (`Icon(Icons.Mail)`), as in Flutter; nothing is added to the vocabulary to
spare a call site (decision 6).

The consequence for the pins is the honest one and is recorded, not avoided: the web lowers `Foreground` as the box's
`color`, which the DOM inherits (`WebLoweringVisitor.Containers.cs`, the `Color = style.Foreground` line), so the
colour class leaves the glyph's `svg` and sits on the pill; and the title's heading is now a host around the title
rather than its `h1`. Decisions 3 and 7 say what each pin shows. The only design that keeps the markup byte for byte
is a component that recognises a bare `Text` or `Icon` among its content and restyles it, which #1580 decision 3
rejected.

### 2. `AppBar.Title` is a node, drawn in the title's look

`AppBar(VisualNode title, ...)`. The bar keeps the padding box it already draws around the title and states on it
`Content = { Role = Title, Type = <the record's TitleSize, TitleLineHeight, TitleWeight>, MaxLines = 1 }`; the colour
(`TitleColor ?? TextPrimary`) is the bar's ink, on the bar's own box (decision 4). `AppBar("Inbox")` converts to
`Text("Inbox")`, which names nothing, and is drawn in the title role and type, one line, in the title colour. A
developer's `Row(Icon(Lucide.Mail), "Acme")` draws the glyph in the bar's ink at the bar's icon size and the text as
the title.

### 3. The title is one heading through its box

The bar's padding box holds `new MergeSemantics(title) { HeadingLevel = 1 }` instead of the title itself. The whole
title is then ONE level-1 heading named by what it holds, read as every merged stop is read (#1567): a title of
`"Acme"` and a caption `"beta"` is one heading "Acme beta", and a logo `Image(logo, label: "Acme")` alone is the
heading "Acme". No `Text` of the title is a heading; `Text.HeadingLevel` and `ContentStyle` do not change.

**What the vocabulary has today, and the one addition.** Nothing in it puts a heading on anything but a `Text`
(`Text.HeadingLevel`, read by the web's `WebLoweringVisitor.Text.cs`, Photon's `SemanticsVisitor.Text.cs`, the email
visitor and the three bridges through `SemanticNode.HeadingLevel`). `Box` and `BoxStyle` carry no semantics, and
`Group` takes its name as a string it is given, not from its content. `MergeSemantics` already does everything a
heading needs but the level: one stop, named by its subtree's parts in reading order, an image's label and a text's
string included, with no geometry of its own. So the smallest addition is one property:

- **`MergeSemantics.HeadingLevel`** (`int`, 0 to 6, refused outside them on the accessor, as `Text.HeadingLevel` is;
  0 is the merge as it is today), and its twin's `headingLevel` in `vocabulary.ts`.
- **Photon** (`SemanticsVisitor.Merging.cs`): with a level, the merged stop is a `StaticText` named by the joined
  parts and carrying `HeadingLevel`, never the first control: a control inside stays a stop of its own after it, and
  is no part of the name (a heading is not pressed). The bridges need nothing: iOS, macOS and Android already report a
  `SemanticNode` with a level as the platform's heading (`PhotonAccessibility.cs` on each shell). A string title reads
  `StaticText "Inbox" (level 1)`, the line the variant pin records today.
- **The web** (`WebLoweringVisitor.Semantics.cs`, `MergedReading.cs`, and their browser twins `lowerMergeSemantics`
  and `mergeReading`): with a level, the merge's host is the stop with `role="heading"` and `aria-level`, named by the
  parts it hides through `aria-labelledby`, as a group host is today; a control inside is left as it is. The host is a
  `div`, not an `h1`, because the title may hold a `Row`, which an `h1`'s phrasing content cannot.
- **Email** passes a merge through to its child (`EmailWalk`), as it does today, so an app bar in an email has no
  heading. No app bar is drawn in an email in the tree.

Rejected: `BoxStyle.HeadingLevel` on the existing box. `Group`'s own documentation gives the reason the vocabulary
already decided: semantics on a layout or paint record is semantics every walk treats as pure layout, and
`StyleDiff`, which a state changes, would then carry it too. Rejected: a new `Heading` node, Flutter's
`Semantics(header:)` by name: a new node kind every visitor of the vocabulary must answer, for what `MergeSemantics`
already does but one number. Rejected: handing the level down on `ContentStyle` to every `Text` of the title (this
change's first draft): it makes each text a heading, so a title with a subtitle has two, and a logo-only title none.

What the pins show for a string title: the semantics line is unchanged; the web's `h1` becomes the heading host
around a `span` carrying the same type classes, and the host's rules join the CSS; the Photon section may gain the
merge's line at the title's bounds. Tasks 2.9 reads that diff before it is recorded.

### 4. `Actions` widen to nodes, with no cap

`actions: IReadOnlyList<VisualNode>?`, Flutter's `List<Widget>`. An `IconButton` is still the usual action; a
`Button`, an avatar, a menu trigger or a `string` are now legal. The constructor no longer throws on a fourth action:
spec B3's "three, overflow to an ActionSheet" is guidance, as Material's is, and the doc comment keeps it as guidance.
The bar adds no spacing between actions: each brings its own target, as an `IconButton` brings 48×48, and the bar's
4dp horizontal padding stays the inset of the last one. Where the cap lived, so the change follows it:

- `AppBar.cs`, the `init` of `Actions` that throws `ArgumentException` (the throw goes with the `init`);
- `tests/eQuantic.UI.Web.Tests/Wave2ComponentTests.cs`, `AppBar_TitleActionsAndLimits`, which asserts the throw and
  asserts four actions draw instead;
- the handoff, which states it as text: `docs/design/Photon DS - Phase B.dc.html` B3 ("actions = Standard
  IconButtons, max 3 (overflow → ActionSheet C3 …)", and the signature `new AppBar(title: string) { Leading, Actions,
  Scrolled }`) and Phase A's rule list ("Max 3 trailing icon actions in an AppBar"). No test reads those lines
  (`DesignTokenTests` reads only the Foundations tokens, and the `Handoff*Tests` read `tokens.json`), so nothing fails;
  principle 7 makes them corrected here, to the new signature and to the three as guidance;
- `docs/HANDOFF-FIDELITY-AUDIT.md` quotes the throw in its C3 ActionSheet row and the title's `new Text(Title, …)` in
  its B3 heading row; `DocsIndexTests` requires every quoted line to occur in the file it names, so both rows are
  rewritten against the new code.

The leading and the actions take the bar's ink and its icon size: the bar's own box states `Foreground = TitleColor
?? TextPrimary` (the title inherits it) and `Content = { IconSize = Md }`, as Flutter's `IconTheme` of
`foregroundColor`. An `IconButton` names its own tint (`GlyphColor ?? TextSecondary`), so every bar drawn today keeps
its actions' colour. No record member is added.

### 5. `Leading` is already a node; it moves into the constructor

`AppBar.Leading` and `NavigationRail.Leading` are `VisualNode?` already, but `init` members, which the declarative
surface does not reach (#1580 decision 7). Both become constructor parameters: `AppBar(title, leading, actions,
style)`, Flutter's order after the required title; `NavigationRail(items, selected, onSelect, style,
destinationBuilder, leading)`, appended so #1610's positional calls keep their meaning. The factories mirror them. The
leading stays outside the heading (`HeadingOutlineTests`: "the back button is beside it, not inside it").

### 6. A destination's icon is a node, written as the node it is

`NavItem(VisualNode Icon, string Label, VisualNode? SelectedIcon = null)`. Every construction writes the node:
`new NavItem(Icon(Icons.Mail), "Inbox")`, or `new NavItem(new Icon(Icons.Mail), "Inbox")` where the file writes `new`.
A pack's glyph is then a destination's icon for the first time (`Icon(Lucide.House)`): the `Icons` parameter could
take only the curated set.

Rejected: implicit conversions to `VisualNode` from `Icons` and from `IconGlyph`. It was this change's first draft, and
its measured case was that every `NavItem(Icons.X, …)` compiles as it is. That is a compatibility argument, which
CLAUDE.md's "NO MEMBER SURVIVES TO KEEP AN OLD SHAPE ALIVE" refuses: in preview the call sites change. On its own
merits it widens the base vocabulary, since every node slot, children lists included, would then take a bare glyph
and draw an unlabelled icon where nothing asked for one; the `string` conversion is justified because text is the
content of nearly every slot, which a glyph is not. Flutter makes the app write `Icon(Icons.home)`, and so does this.

### 7. The pill draws the node and tints it; the badge and the selection stay the chrome

The bar and the rail draw `isActive ? item.SelectedIcon ?? item.Icon : item.Icon` inside the pill box they already
draw, and state on it `Foreground = tint` (`primary.OnSubtle` selected, `InactiveColor ?? TextMuted` otherwise) and
`Content = { IconSize = BarIconSize ?? Md }` (the rail's `RailIconSize ?? Dense`). An `Icon(Icons.Mail)` names no
size and no colour, so it is drawn at the slot's size in the selection's tint, as the bar's own `Icon` was; a node
that names its own colour keeps it, and `SelectedIcon` is how such a node changes with the selection, as Flutter's
`selectedIcon`. The pins show the glyph's colour class on the pill instead of the `svg`, and nothing else.

`BadgeCount` stays on the item, and the component keeps drawing it with `Badge.Over` around whatever node it draws.
Spec B4 makes the badge part of the destination's chrome (anchored to the icon's top-end), and #1580 decision 5 keeps
the chrome the component's: a count is data the app holds, and moving it into the node would make the app repeat it in
`Icon` and `SelectedIcon`.

The selection is unchanged: the pill's fill, the pressed preview, `PressableRole.Destination`, `Selected`, and the
destination's accessible name `Label` on the `Pressable` (#1580 decision 4).

**One list in both arms.** The tabs template hands ONE static `NavItem` list to a `BottomNavigation` and a
`NavigationRail` inside an `AdaptiveNode`, and the web mounts both arms, so each icon node now sits at two positions,
where the component used to build a fresh `Icon` per build. That is sound because a node is a value with no
per-position state: what a position holds lives in the element tree (Flutter's second tree), and the tint is handed
down per pill, never written on the node. The test mounts both arms and changes the selection in one, and the other
keeps its own tint (tasks 4.3).

### 8. Twins and realizers

- The components' TypeScript twins (`AppBar.ts`, `BottomNavigation.ts`, `NavigationRail.ts`, `UI.ts` and their maps)
  are transpiled from the C#, never edited. `Icon(Icons.Mail)` in transpiled code is the `new Icon(IconGlyph.fromIcons(…))`
  eqc already writes.
- The vocabulary's twin is hand-written: `vocabulary.ts`'s `MergeSemantics` gains `headingLevel`, validated as its
  `Text` validates one.
- The web draws a node glyph as any `Icon`: an `svg` sized by `Icon.SizeUnder(_content)`, which the lowering already
  calls, coloured by the inherited `color`. Photon paints it with `EmitState.Foreground` and measures it at
  `SizeUnder`, which both walks already do. Neither learns a component (principle 4,
  `ARealizer_NeverReferencesTheLibraryItRealizes`). The one realizer change is decision 3's heading merge, on the
  web (server and browser) and in Photon's semantics walk.

### 9. The guard: the title leaves, and the glyph was never measured

`EQ_UPDATE_CATALOG_CUSTOMIZATION=1` drops `AppBar.Title  text  #1549`; the four `kept:` lines stay, their reasons
still true. The guard measures text only, so a member that takes the curated glyph or one catalog component where a
node may be wanted passes unseen (`NavItem.Icon` and `AppBar.Actions` before this change; `Button.Leading`,
`FormInput.Leading`, `TextInput.Leading`, `MenuItem.Icon`, `SwipeableRow.ActionIcon`, `TreeNode.Icon`,
`TreeEditRequest.Icon`, `CultureSwitcher.Icon` today). Teaching it that kind writes entries into every family's file,
which the other slices own, so it is #2001; navigation's own members leave the measured set by this change.

## Risks / Trade-offs

- [The pins move] → decisions 1, 3 and 7 say exactly what each shows; the variant matrix runs first without its update
  variable, and any other line that moves is a defect.
- [A developer's own `Text` in the title that names a level becomes a heading inside the heading] → it said so; the doc
  comment says the bar makes the heading.
- [A title merged into one stop hides a control the developer put in it] → a control inside a heading merge stays a
  stop of its own (decision 3), and the screen-reader-parity scenario holds it on both targets.
- [The app bar's heading moves from `h1` to `role="heading"`] → `HeadingOutlineTests` asserts the new shape: one
  element with the heading role and level 1, no `h1`, and no button inside it. A crawler reads ARIA headings less
  reliably than `h1`; the price of a title that may hold a `Row`.
- [The drawer template reads `item.Icon` as a glyph (`Icon(item.Icon, IconSize.Md, tint)`)] → it puts the node in its
  row's leading inside a box that states the tint and the size, the same handing down; task 2.6.

## Migration Plan

One line per retyped, moved or relaxed member, for the release notes and the wiki's Upgrading page (English and
Portuguese), beside the `*REMOVED*` lines of the two `PublicAPI.Unshipped` files:

1. `AppBar.Leading` and `AppBar.Actions` are constructor parameters: `new AppBar("T") { Leading = l, Actions = [a] }`
   becomes `AppBar("T", leading: l, actions: [a])`.
2. `AppBar.Actions` is `IReadOnlyList<VisualNode>?`: code that read an action as an `IconButton` casts it.
3. `AppBar` takes any number of actions: code that relied on the `ArgumentException` for a fourth checks its own count.
4. `AppBar.Title` is a `VisualNode`: `AppBar("Inbox")` is unchanged; code that read `bar.Title` as a `string` keeps
   the string it passed.
5. The title's heading is its box: code or a test that looked for the title's `h1` looks for the element with
   `role="heading"` and `aria-level="1"`.
6. `NavItem.Icon` and `NavItem.SelectedIcon` are `VisualNode`: `new NavItem(Icons.Mail, "Inbox")` becomes
   `new NavItem(Icon(Icons.Mail), "Inbox")`; code that drew `Icon(item.Icon, …)` draws `item.Icon` inside a box that
   states the tint and the icon size.
7. `NavigationRail.Leading` is a constructor parameter: `new NavigationRail(items, s) { Leading = l }` becomes
   `NavigationRail(items, s, leading: l)`.

Rollback is the revert of the pull request; nothing persists.

## Open Questions

1. **The heading host's tag.** Decision 3 writes a `div` with `role="heading"`, which holds any content. An `h1` would
   read better to a crawler but holds only phrasing content, and the title may hold a `Row`. A realizer that wrote
   `h1` when the merge's lowered content is phrasing only would be a second shape for one node; this change does not
   write it.
2. **The guard's glyph kind** is #2001.
