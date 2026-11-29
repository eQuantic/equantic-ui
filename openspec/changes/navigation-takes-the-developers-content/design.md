## Context

#1611 is the content half of #1549. The style and builder half, #1610 (PR #2000), leaves the family in this shape:
`AppBar(string title, NavigationTheme? style = null)` with `Leading` (`VisualNode?`) and `Actions`
(`IReadOnlyList<IconButton>?`, at most three) as `init` members; `BottomNavigation` and `NavigationRail` taking
`(items, selected, onSelect, style, destinationBuilder)`, the rail with `Leading` as an `init` member; and
`NavItem(Icons Icon, string Label, Icons? SelectedIcon = null) { BadgeCount }`. The family's baseline
(`tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/navigation.baseline.txt`) then holds five lines: one
owed (`AppBar.Title  text  #1549`) and four kept (`Crumb.Destination`, `Crumb.Label`, `NavItem.Label`, `Tabs.Labels`).

What the guard measures (`CatalogCustomizationTests.CarriesText`): a `string`, a sequence or map of text, or a
delegate answering text. It does NOT measure a glyph: `NavItem.Icon` (`Icons`) and `AppBar.Actions` (a list of one
catalog component) were never entries, so the guard cannot see this change's other half. Decision 9 says what that
costs and where it goes.

The two mechanisms this builds on are on main. #1577: `BoxStyle.Content` (a `ContentStyle` of role, type, line limit,
alignment and icon size) beside `BoxStyle.Foreground`, carried down every producer's walk (Photon's measure, paint
and semantics, the web's lowering on the server and in the browser, email), and `VisualNode`'s conversion from
`string`. #1580: content is a node named as Flutter names it (decision 1), an item's name stays a string (4), a
repeated part has a builder that draws content while the component keeps the chrome (5), all of it a constructor
parameter (7).

No family has shipped its content half. This one is the first, so its decisions 1 and 8 are written as the rule
the other families (#1547, #1548, #1550, #1551) follow, and the rest as navigation's application of it.

How Flutter solves it, element by element (docs/FLUTTER-PARITY.md, section 3, the `WidgetStateProperty` row, records
`BoxStyle.Foreground` as the colour half of `DefaultTextStyle` and `IconTheme`):

- `AppBar(leading: Widget?, title: Widget?, actions: List<Widget>?)`. The bar wraps the title in a
  `DefaultTextStyle` of `titleTextStyle` with one line and ellipsis, and in `Semantics(header: true, namesRoute:
  true)`; it wraps the leading and the actions in an `IconTheme` of its `foregroundColor` (`actionsIconTheme` for
  the actions), and lays the actions in a `Row` with no spacing of its own, each `IconButton` bringing its 48dp target.
- `NavigationDestination(icon: Widget, selectedIcon: Widget?, label: String)`: the glyph is a widget, the label a
  string (the destination's name and its tooltip). The bar wraps the icon in an `IconTheme` whose colour and size
  depend on the selection, so a bare `Icon(Icons.home)` is tinted by the bar, and a badge is the app's own
  composition (`icon: Badge(child: Icon(...))`). `BottomNavigationBarItem(icon, activeIcon, label: String?)` and
  `NavigationRailDestination(icon, selectedIcon, label: Widget)` are the same shape, except the rail's label.

The question is about the FIRST tree (principle 6): what a `VisualNode` the developer hands over says, and what the
component's own nodes around it hand down. No element or render object learns anything new.

## Goals / Non-Goals

**Goals:**

- The app bar's leading, title and actions and a destination's icon and selected icon are nodes, as constructor
  parameters, on the web and on Photon.
- A `string` title and a curated glyph compile unchanged at every call site and draw as before, by the look the
  component hands down, never by the component reading the developer's tree.
- The rule, stated so the other families' content halves follow it without a design of their own.

**Non-Goals:**

- A destination's, a tab's or a crumb's NAME as a node: they stay `NavItem.Label`, `Tabs.Labels` and `Crumb.Label`,
  drawn by #1610's builders (#1580 decision 5).
- Teaching the guard to measure a glyph (decision 9: a follow-up of #1545).
- A semantics node that names a composite (#1935).

## Decisions

### 1. The rule of a content half (the precedent)

Where a component draws what the developer gives it, the parameter is a `VisualNode` in the constructor, under
Flutter's slot name, and the component hands it, on a box it ALREADY draws, everything it used to stamp on its own
text or glyph: the colour (`BoxStyle.Foreground`), the type, line limit and icon size (`BoxStyle.Content`), and, for
a heading, the level (decision 3). A value that has one obvious node converts to it (a `string` to its `Text`, a
glyph to its `Icon`, decision 6), so the call sites written today compile and draw as before. The component never
inspects the node it was handed (#1580 decision 3), and never inserts a box of its own around it, so the Photon tree
and the semantic tree of the common case do not move.

What does move, for the common case, is where the web writes the colour: the web lowers `Foreground` as the box's
`color`, which the DOM inherits (`WebLoweringVisitor.Containers.cs`, the `Color = style.Foreground` line), so the
colour class leaves the `h1` (or the `svg`) and sits on the box that hands it. The computed colour is the same,
the class is the same, the CSS of the pin is the same. This is read from the code, not run: the variant matrix run
without its update variable is the measurement (tasks 2.9), and a line that moves other than that one class is a
defect. The only design that keeps the markup byte for byte is a component that recognises a bare `Text` among its
content and colours it itself, which #1580 decision 3 rejected (it reads the developer's tree, and misses a `Text`
inside a `Row`).

### 2. `AppBar.Title` is a node, drawn in the title's look

`AppBar(VisualNode title, ...)`. The bar keeps the padding box it already draws around the title and states on it
`Content = { Role = Title, Type = <the record's TitleSize, TitleLineHeight, TitleWeight>, MaxLines = 1,
HeadingLevel = 1 }`; the colour (`TitleColor ?? TextPrimary`) is the bar's ink, on the bar's own box (decision 4).
`AppBar("Inbox")` converts to `Text("Inbox")`, which names nothing, and resolves to exactly the text the bar built
before: the title role, the title type, one line, level 1. A developer's `Row(Icon(Lucide.Mail), "Inbox")` draws the
glyph in the bar's ink at the bar's icon size and the text as the title.

### 3. The title stays the screen's heading: the level is handed down, riding the role

`Text.HeadingLevel` lives on `Text` (an `h1` is a text block on the web; iOS, macOS and Android put the heading trait
on a static text), so its default joins the other defaults a `Text` takes from its box. `ContentStyle` gains
`HeadingLevel`, and `Text.Under` answers: the text's own level, else the box's when the text took the box's ROLE,
else 0. `Text.HeadingLevel` becomes `int?` (null takes the box's; 0 says "not a heading" inside a heading box), as
#1577 widened `Role`, `MaxLines` and `Align`. `ContentStyle.Merge` carries the level with the role, as it carries
`Type`: an inner box that names a role without a level does not inherit the outer level.

It rides the role for the reason `Type` does: the level was written for the title's role. A badge's count, a chip's
label or a caption the developer sets beside the title name their own role and stay plain text, so a component
nested in the title never becomes a second `h1`. A developer's `Text("Inbox", TypeRole.TitleL)` names its own role
too and so is not the heading; it says `headingLevel: 1` itself. The doc comment and the wiki say so.

**The accessible name when the title is not text.** The heading is named by its text, as both targets name a text:
the web's `h1` by its content, Photon's static text by its string. A title that carries text in the bar's role is
one heading with that text (a `Row` of a logo and `"Acme"` is the heading "Acme", the logo beside it read by its own
label). A title with no text in that role (an `Image(logo, label: "Acme")` alone) is no heading: the screen is read
by the image's label, as an image, and has no level-1 heading. That is a loss against the string title, stated in
the docs, and the open question below.

Two designs were weighed:

- **A, chosen: the level handed down on `ContentStyle`.** Cost: one member, one widened member, and every producer
  that reads `text.HeadingLevel` reads it through `Under`, which each of them already calls for the alignment or the
  role (the web's `WebLoweringVisitor.Text.cs` and its browser twin, Photon's `SemanticsVisitor.Text.cs`, which
  already carries `_content`, the email visitor, `eQuantic.UI.Testing`'s announced tree). The common case lowers to
  the same `h1` and the same semantics line (`StaticText "x" (level 1)`). The heading of a textless title is lost.
- **B, rejected for now: Flutter's `Semantics(header: true)` over the whole title**, as a member on
  `MergeSemantics` or a node of its own. It names a textless title and makes a two-text title one heading. Cost: a
  wrapper on every target, so the common case's markup, semantic tree and Photon tree all move (an `h1` becomes a
  heading role over a `span`, or an `h1` around one); a lowering on each producer; and a second way to make a
  heading beside `Text.HeadingLevel`. Its natural home is #1935's node (Flutter's `Semantics(label:)`), which has no
  design yet. When it lands, B is the bar's better answer, and A's member is the one it replaces.

### 4. `Actions` widen to nodes; three stay three

`actions: IReadOnlyList<VisualNode>?`, Flutter's `List<Widget>`. An `IconButton` is still the usual action, and a
`Button`, an avatar, a menu trigger or a `string` are now legal. The cap is spec B3's density rule ("up to three
trailing actions, overflow to an ActionSheet"), counted per entry whatever the entry is, checked on the constructor's
assignment with its message unchanged (the reason the bar validates there, not in `Build`, is unchanged). The bar
adds no spacing between actions, as Flutter's does not: each action brings its own target, as an `IconButton` brings
48×48, and a bare glyph handed as an action is the developer's composition, with no target of its own. The bar's
4dp horizontal padding stays the inset of the last one.

The leading and the actions take the bar's ink and its icon size: the bar's own box states `Foreground = TitleColor
?? TextPrimary` (the title inherits it from there) and `Content = { IconSize = Md }`, as Flutter's `IconTheme` of
`foregroundColor`. An `IconButton` names its own tint (`GlyphColor ?? TextSecondary`), so every bar drawn today is
unchanged. No record member is added: `TitleColor` is the bar's ink, and an `ActionColor` waits for an app that asks.

### 5. `Leading` is already a node; it moves into the constructor

`AppBar.Leading` and `NavigationRail.Leading` are `VisualNode?` already, but `init` members, which the declarative
surface does not reach (#1580 decision 7). Both become constructor parameters: `AppBar(title, leading, actions,
style)`, Flutter's order after the required title; `NavigationRail(items, selected, onSelect, style,
destinationBuilder, leading)`, appended so #1610's positional calls keep their meaning. The factories mirror them.

### 6. A destination's icon is a node, and a glyph converts to one

`NavItem(VisualNode Icon, string Label, VisualNode? SelectedIcon = null)`. `VisualNode` gains
`implicit operator VisualNode(Icons glyph)` and `implicit operator VisualNode(IconGlyph glyph)`, each `new
Icon(glyph)` naming no size, colour or label, beside the conversion from `string`. Their twins are
`VisualNode.fromIcons` and `VisualNode.fromIconGlyph` in `vocabulary.ts`, the names eqc derives for a vocabulary
conversion (`RecordTypeEmitter.ConversionNameFor`, the rule `IconGlyph.fromIcons` and `VisualNode.fromString`
follow). eqc changes nothing.

Measured with `dotnet run` on a file-based C# program, SDK 10.0.301, mirroring the shapes (an `Icons` enum, an
`IconGlyph` record struct with its conversion from `Icons`, an abstract `VisualNode` with the three conversions):

| C# | Answer |
|---|---|
| `VisualNode a = Icons.Mail;` | compiles, `Icon(Mail)`: the operator from `Icons`, unambiguous beside the one from `IconGlyph` (C# chains no two user-defined conversions, so `Icons` is not encompassed by `IconGlyph`) |
| `IconGlyph g = Icons.Heart; VisualNode b = g;` | `Icon(Heart)` |
| `new NavItem(Icons.Mail, "Cards") { BadgeCount = 2 }` with `VisualNode Icon` | compiles unchanged |
| `IReadOnlyList<VisualNode> l = [Icons.Search, "x", g];` | `Icon(Search), Text(x), Icon(Heart)` |
| `VisualNode d = on ? Icons.Mail : new Text("t");` | compiles (target-typed conditional), `Icon(Mail)` |
| `AppBar("T", actions: [new IconButton(...), Icons.Mail, "Help"])` | compiles, three nodes |
| `Icons? n = Icons.Mail; VisualNode? e = n;` | compiles, lifted: `Icon` |
| `Icons? n = null; VisualNode? e = n;` | compiles, lifted: null, no node |

So every `NavItem` construction in the samples, the two template shells, the tests and the wiki compiles as it is,
and a pack's glyph (`new NavItem(Lucide.House, "Home")`) is a destination's icon for the first time: the `Icons`
parameter could take only the curated set.

Two designs were weighed:

- **A, chosen: the conversions.** Cost: two operators and two twin statics; a list of children now also takes a
  glyph (`Row(children: [Icons.Search, "Search"])`), and the node it becomes is the one an author would write.
- **B, rejected: Flutter's spelling, `NavItem(Icon(Icons.Mail), "Inbox")` at every site.** Dart has no user-defined
  conversion; C# has, and #1580 decision 2 already chose it for `string` on the same ground ("a value has one obvious
  node"). B rewrites every construction in the samples, the two templates, the tests and the wiki's five languages
  for nothing a developer can say that A does not.

### 7. The pill draws the node and tints it; the badge and the selection stay the chrome

The bar and the rail draw `isActive ? item.SelectedIcon ?? item.Icon : item.Icon` inside the pill box they already
draw, and state on it `Foreground = tint` (`primary.OnSubtle` selected, `InactiveColor ?? TextMuted` otherwise) and
`Content = { IconSize = BarIconSize ?? Md }` (the rail's `RailIconSize ?? Dense`). A converted glyph names nothing
and is drawn exactly as the bar's own `Icon` was, at the slot's size in the selection's tint; a node that names its
own colour keeps it, and `SelectedIcon` is how such a node changes with the selection, as Flutter's `selectedIcon`.

`BadgeCount` stays on the item, and the component keeps drawing it with `Badge.Over` around whatever node it draws,
icon or selected icon. Spec B4 makes the badge part of the destination's chrome (anchored to the icon's top-end), and
#1580 decision 5 keeps the chrome the component's: a count is data the app holds, and moving it into the node would
make the app repeat it in `Icon` and `SelectedIcon`. A developer who composes a badge of their own in the node gets
that one too; that is their content.

The selection is unchanged: the pill's fill, the pressed preview, `PressableRole.Destination`, `Selected`, and the
destination's accessible name `Label` on the `Pressable` (#1580 decision 4). A glyph converted from `Icons` carries no
label and is decorative, as the bar's own was.

### 8. Twins and realizers

- The components' TypeScript twins (`AppBar.ts`, `BottomNavigation.ts`, `NavigationRail.ts`, `UI.ts` and their maps)
  are transpiled from the C#, never edited; a `NavItem` built with a glyph in transpiled code calls
  `VisualNode.fromIcons(...)`.
- The vocabulary's twin is hand-written: `vocabulary.ts` gains the two statics, `ContentStyle.headingLevel` and its
  `merge`, and `Text`'s `headingLevel` optional with `under` answering it.
- The web draws a node glyph as it draws any `Icon`: an `svg` sized by `Icon.SizeUnder(_content)`, which the
  lowering already calls, and coloured by the inherited `color`. Photon paints it with `EmitState.Foreground` and
  measures it at `SizeUnder`, which both walks already do. Neither learns a component (principle 4,
  `ARealizer_NeverReferencesTheLibraryItRealizes`). The one realizer change is decision 3's read of the heading
  through `Under`, in every producer that reads it.

### 9. The guard: the title leaves, and the glyph was never measured

`EQ_UPDATE_CATALOG_CUSTOMIZATION=1` drops `AppBar.Title  text  #1549`; the four `kept:` lines stay, their reasons
still true (the names stay strings, and #1610's builders draw them). The guard measures text only, so a member that
takes the curated glyph or one catalog component where a node may be wanted (`NavItem.Icon`, `AppBar.Actions` before
this change; `Button.Leading`, `FormInput.Leading`, `TextInput.Leading`, `MenuItem.Icon`, `SwipeableRow.ActionIcon`,
`TreeNode.Icon`, `TreeEditRequest.Icon`, `CultureSwitcher.Icon` today) passes unseen. Teaching it a `glyph` kind
writes entries into every family's file, which the other slices own and shrink in parallel (#1580 decision 8), so it
is a follow-up of #1545, not this change; navigation's own members leave the measured set by this change, so the new
kind will find nothing in `navigation.baseline.txt`.

## Risks / Trade-offs

- [The colour class moves on the web in the variant pins] → decision 1; the pins are run first without the update
  variable, and only that move is recorded.
- [A node instance placed twice: the documented shell hands ONE static `NavItem` list to a `BottomNavigation` and a
  `NavigationRail` inside an `AdaptiveNode`, and the web mounts both arms, so each destination's icon node now sits
  at two positions, where the component used to build a fresh `Icon` per build] → by reading `ElementFrame.Index`
  (unmeasured), a position is indexed by node only for components and layer holders, and "a node placed at two
  positions keeps the first", so a leaf `Icon` placed twice is harmless and a stateful component handed as an icon
  would build the same instance at both. Tasks 4.1 and 4.2 render the template's shell pattern on both targets; the
  docs say an icon is a leaf or a stateless node. The template's comment ("a node belongs to ONE tree") is about the
  screen, which carries a `GlobalKey`.
- [Two texts in the title's role are two `h1`s] → the developer wrote two titles; a secondary text names its role.
- [A title with no text has no heading] → decision 3, open question 1.
- [`Text.HeadingLevel` read directly by a producer this change missed] → it is `int?` now, so a comparison or a tag
  built from it fails to compile or meets the null; `grep -rn HeadingLevel src` is part of task 1.4.
- [The drawer template reads `item.Icon` as a glyph (`Icon(item.Icon, IconSize.Md, tint)`)] → it puts the node in its
  row's leading inside a box that states the tint and the size, the same handing down; task 2.6.

## Migration Plan

One line per retyped or moved parameter, for the release notes and the wiki's Upgrading page (English and
Portuguese), beside the `*REMOVED*` lines of the two `PublicAPI.Unshipped` files:

1. `AppBar.Leading` and `AppBar.Actions` are constructor parameters: `new AppBar("T") { Leading = l, Actions = [a] }`
   becomes `AppBar("T", leading: l, actions: [a])`.
2. `AppBar.Actions` is `IReadOnlyList<VisualNode>?`: code that read an action as an `IconButton` casts it.
3. `AppBar.Title` is a `VisualNode`: `AppBar("Inbox")` is unchanged; code that read `bar.Title` as a `string` keeps
   the string it passed.
4. `NavItem.Icon` and `NavItem.SelectedIcon` are `VisualNode`: `new NavItem(Icons.Mail, "Inbox")` is unchanged and a
   pack glyph converts too; code that compared `item.Icon == Icons.Mail` keeps the glyph it built the item from, and
   code that drew `Icon(item.Icon, …)` draws `item.Icon` inside a box stating the tint and the icon size.
5. `NavigationRail.Leading` is a constructor parameter: `new NavigationRail(items, s) { Leading = l }` becomes
   `NavigationRail(items, s, leading: l)`.
6. `Text.HeadingLevel` is `int?`: code that read it reads `text.Under(look).HeadingLevel`; `headingLevel: 0` inside a
   heading box says "not a heading".

Rollback is the revert of the pull request; nothing persists.

## Open Questions

1. **The heading of a textless title.** Decision 3 A leaves a logo-only title without a level-1 heading. Flutter's
   answer is `Semantics(header: true)` over the title; ours would be #1935's node with a heading, and the bar would
   then wrap its title and drop `ContentStyle.HeadingLevel`. For #1935 to decide, with its pin cost.
2. **A node placed at two positions.** The shell pattern of handing one `NavItem` list to both arms of an
   `AdaptiveNode` now shares node instances across positions. Whether the element tree should refuse, copy or accept
   a stateful node placed twice is the element tree's question (`docs/ELEMENT-TREE-PLAN.md`), not this change's; the
   tests of 4.1 and 4.2 keep the leaf case honest meanwhile.
3. **The guard's `glyph` kind** (decision 9), to be filed under #1545 with the entries it would write per family.
