# Design: tables, lists, cards and trees take every part's look from the theme

Issue #813, slice 12 of #2452's plan. Written on 2026-12-27 against the branch
`feat/tables-lists-cards-and-trees-take-every-parts-look-from-the-theme` at `fcbd8a6fb`, after #2574's and #2575's
designs, with #815, #814, #3010, #3011 and #2728 with #3012 read as designed and assumed landed. Nothing was built
and no suite was run: every claim about the tree names its file, every claim about another system names its page
under "Sources", each read on 2026-12-27, and what nobody read or measured is marked so.

## Prior art

### Flutter (read: `data_table.dart`, `data_table_theme.dart`, `list_tile.dart`, `list_tile_theme.dart`, `card.dart`, `card_theme.dart`, `divider.dart`, `divider_theme.dart`, `expansion_tile.dart`, `expansion_tile_theme.dart`)

- **One theme per component, every member nullable.** `DataTableThemeData`: `decoration`, `dataRowColor` and
  `headingRowColor` (each a `WidgetStateProperty<Color?>`), `dataRowMinHeight`, `dataRowMaxHeight`, `dataTextStyle`,
  `headingRowHeight`, `headingTextStyle` (a whole `TextStyle`), `horizontalMargin`, `columnSpacing`,
  `dividerThickness`, `checkboxHorizontalMargin`, two cursors and `headingRowAlignment`. `ListTileThemeData`:
  `shape`, `selectedColor`, `iconColor`, `textColor`, `titleTextStyle`, `subtitleTextStyle`,
  `leadingAndTrailingTextStyle`, `contentPadding`, `tileColor`, `selectedTileColor`, `horizontalTitleGap`,
  `minVerticalPadding`, `minLeadingWidth`, `minTileHeight`, `titleAlignment`. `DividerThemeData`: `color`, `space`,
  `thickness`, `indent`, `endIndent`, `radius`. `ExpansionTileThemeData`: a colour and a shape for each of expanded
  and collapsed, and `expansionAnimationStyle`. `CardThemeData`: `color`, `shadowColor`, `surfaceTintColor`,
  `elevation`, `margin`, `shape`.
- **Its `DataTable` follows Material 2**, in its own words ("Material 2", `material.io/go/design-data-tables`):
  a heading row of 56 in `titleSmall`, rows of `kMinInteractiveDimension` in `bodyMedium`, a margin of 24, a column
  spacing of 56, a divider of 1, a selected row tinted with the primary colour at 0.08, and a sort arrow that turns
  over 150 ms.
- **A list tile's Material 3 defaults are code** (`_LisTileDefaultsM3`): the title in `bodyLarge` on `onSurface`, the
  subtitle in `bodyMedium` on `onSurfaceVariant`, leading and trailing text in `labelSmall`, icons in
  `onSurfaceVariant`, 16 at the start and 24 at the end, heights of 56, 72 and 88.
- **The three cards share one theme**: "All variants share the same theme class, `CardThemeData`", and what tells the
  filled card from the outlined one is three private classes of defaults (`_CardDefaultsM3`,
  `_FilledCardDefaultsM3`, `_OutlinedCardDefaultsM3`).
- **An expansion tile's icon turns** half a turn over 200 ms on `Curves.easeIn` (`_halfTween`, `_kExpand`).
- **Capitals are the app's**: `TextStyle`'s 24 members hold no case (`painting/text_style.dart`), so a heading in
  capitals is a string someone upper-cased.

What it costs: a state is a function in one theme (`headingRowColor`) and two members in another
(`tileColor`, `selectedTileColor`), a theme cannot state the three cards apart, and a text's case is nowhere. What
this design does better: one shape for a part and its conditions in every record, a look per kind of card, and a
text's case as a member of its look that every target draws.

### Jetpack Compose's Material 3 (the author's reference; `androidx-main`, tokens `VERSION: 41.1.19`)

- A list item is `ListTokens` and the paddings of `ListItem.kt`: 16 at each side, 8 above and below (12 for three
  lines), 16 after the leading content and before the trailing. The interactive item adds a selected look
  (`SecondaryContainer`, every part on `OnSecondaryContainer`), a shape per state for the expressive lists
  (extra small at rest, medium hovered, large focused, pressed, selected and dragged), and glides its colours on
  `DefaultEffects` and its shape on `FastSpatial`.
- A card is three token files: a container colour, a shape and an elevation per state for each kind.
- A divider is two tokens: `OutlineVariant`, 1dp.
- **No file of Compose's Material 3 is a data table, a tree, an accordion or a file upload** (the component folder
  and the 132 token files, listed through GitHub's API). `ExpandedListTokens` and `RevealListTokens` exist, and
  neither `ListItem.kt` nor `ListItemDefaults.kt` reads them.
- **Google does publish a Material 3 data table as tokens**: `md.comp.data-table`, in the token set Material
  Components Web carries at v0.161 (`_md-comp-data-table.scss`, generated on 2023-06-06). The plan and the issue say
  none was found; this file is the author's and `MaterialTheme` states it (D7).

### SwiftUI, .NET MAUI and Blazor

- **Apple** publishes no value. A column heading is "nouns or short noun phrases", macOS alternates row colours
  "in a multicolumn table", and "a disclosure triangle points inward from the leading edge when its content is hidden
  and down when its content is visible" (`lists-and-tables.json`, `outline-views.json`,
  `disclosure-controls.json`). SwiftUI carries a text's case in the environment: `textCase` is "a stylistic override
  to transform the case of Text when displayed, using the environment's locale", and `Text.Case` has two cases,
  `uppercase` and `lowercase`.
- **MAUI**: a `CollectionView` item's selected look is a `VisualState` named `Selected` whose setters set a
  background (`collectionview/selection.md`). Whether it has a table or a tree was not read.
- **Blazor's QuickGrid** is a `<table theme="default">` over a short stylesheet: a bold title, a sort
  indicator at half opacity, and a grey wash at 0.2 and 0.5 for a hovered and a pressed heading. Nothing an app
  states in C#.

### The design systems, for which parts each has and what a state changes

| System | A table | A list and a divider | A card | An accordion and a tree | Read in |
|---|---|---|---|---|---|
| Material 3 | header (container, headline, a hovered headline and sort button), row (container, label, outline, a selected container, a hover layer at 0.08 selected or not, a label disabled at 0.38), footer | container; label, supporting text, overline, leading and trailing icon, each at rest, hovered, focused, pressed, dragged, selected and disabled (0.38 per part, a layer of 0.1); a divider inset 16 at each end | three kinds, each with a container colour, a shape, and an elevation per state; disabled at 0.38 (0.12 for the outline) | none | the token files |
| Fluent 2 | row (hover, pressed, selected as `brand` or `neutral`), header cell (weight regular; a hover and a pressed fill and ink when it sorts), cell; three sizes (44, 34, 24) | a list item with a focus ring and no fill of its own; a divider in four appearances with a label inside | four appearances, three sizes, hover, pressed and selected | an accordion header in four sizes whose chevron turns over `durationNormal`; a tree row with a hover and a pressed fill, and a chevron that turns | each `use…Styles.styles.ts` |
| Carbon | header in `heading-compact-01` on `layer-accent`; a heading that sorts hovers to `data-table-column-hover`, keeps that fill while it is the sorted one, and turns its arrow; row hover, selected, selected and hovered; zebra; five sizes; a header that stays | a structured list, a tile (not read past their names) | a tile | an accordion whose arrow turns and whose panel grows; a tree row with hover, selected and disabled, and a toggle that turns | `_data-table.scss`, `_data-table-sort.scss`, `_accordion.scss`, `_treeview.scss` |
| Ant Design | 37 tokens: `headerBg`, `headerSortActiveBg`, `headerSortHoverBg`, `bodySortBg` (the sorted column's cells), `rowHoverBg`, `rowSelectedBg`, `rowSelectedHoverBg`, a padding and a font size at three sizes | not read | not read | a tree (file fetched, not read through) | `table/style/index.ts` |
| Polaris | a first column that stays while the table is scrolled sideways and takes an edge while it is; a row by tone, selected, hovered, and selected and hovered as a fill of its own; zebra stripes | a resource item (not read through) | a card (not read through) | none | `IndexTable.module.css` |
| Apple | no values | no values | none | no values | the HIG's data |

What the table shows, and what decides the records: a header cell is a control with its own hover when it sorts,
and "sorted" is a condition laid over it; "selected and hovered" is the hover of the selected look in every system
that states it; a card's kind is a recipe; and three authors turn a chevron where the catalog swaps a glyph.

## The start, measured

- **56 loose members in three records**: `TableTheme` 18, `ListTheme` 33, `CardTheme` 5
  (`src/eQuantic.UI.Primitives/Theme`). The census lists 76 lines for the family and 9 for the tree
  (`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/lists-and-tables.baseline.txt`, `tree.baseline.txt`),
  five of them `TableTheme` members and three `ListTheme` members that move nothing because no cell draws their
  condition (a sorted column, a selectable table, a carried node).
- **#813's first ask is still open.** `TypeRole.Caption` is written twice in `DataTable.cs` (`Heading`), and
  `Table.cs` writes `TypeRole.Label` and `TypeRole.BodyM` twice each.
- **Capitals are a string the component rewrites**: `column.Header.ToUpperInvariant()` under
  `TableTheme.HeaderUppercase` (`DataTable.cs`). A heading a builder draws is not in capitals ("the upper case is the
  column's string's"), the capitals are what a copy takes and what a reader is handed, and the invariant mapping is
  no language's (a Turkish heading is the case task 2.8 measures). Nothing in the vocabulary states a text's case: `TypeStyle`, `ContentStyle` and `Text`
  have no member for it, and the handoff's Overline role is "the tracked, uppercase eyebrow"
  (`docs/design/tokens.json`) that no realizer draws in capitals.
- **A header cell has no state.** A heading that sorts is a `Pressable` around a cell with no `Hover`
  (`DataTable.Heading`); the sorted column changes its ink and shows a chevron.
- **A selected row is `theme.Colors(Variant.Primary).Subtle`**, written in `DataTable.Body`, `ListItem.Build` and
  `TreeView`. A `ListItem` takes no hover while selected, by a rule written in the component; a `DataTable` row
  does.
- **A card's kind is a switch** (`Card.Build`): every kind but the filled one is on `theme.Surface`, so
  `MaterialTheme` draws the elevated card on `Surface` where the token states `SurfaceContainerLow`. The elevated
  card's border is `new ColorToken(Color.Transparent, theme.Border.Dark)`, a half token as #1383's are: it drops the
  border's contrast legs. `Card.Padding` is a property that defaults to 16.
- **A rule between rows already starts after the leading part**: `List` hands each `Divider` the row's
  `ContentInset` (its padding, its leading slot's width and the gap), on both targets, and the width is read from an
  `Icon` or an `Avatar` and asked for (`leadingWidth:`) of anything else (`ListItem.cs`). Material's list rule is
  another: 16 from each end, whatever leads the row.
- **A header that stays, and changes as the rows pass under it, is already in the vocabulary**: `Pinned` and
  `BoxStyle.Scrolled` (#1769), drawn by both realizers. `DataTable` builds its header in the column with its rows
  and pins nothing; `Table`'s own summary lists it as a fence.
- **A chevron that turns is already in the vocabulary**: `BoxStyle.Transform` with a rotation, glided by
  `TransitionSpec` on `StyleChannels.Transform` on the web and on Photon (`EmitVisitor.cs`, `GlideTransform`).
  `Accordion` and `TreeView` swap a glyph instead, and `PartStyle` has no `Transform`: the mirror's baseline says
  "later #2451: the transform vocabulary's reshape", which no slice of #2451's plan contains.
- **An accordion's panel appears at once** ("v1 fences: height animation"), and so does a tree's branch.
- **`Table` draws its rules with `Divider`**, so `ListTheme.DividerColor` moves a table's rules today.
- **`DataTable` merges its slot once per row** (`Slot(theme)` in `Body` and `Pending`).
- **The census's `TableView` and `CustomScrollView` lines** (23 of the 76) are sizes and borders no source line of
  `TableView.cs` writes: they come from what the census builds inside each. Task 1.1 names the writer of each.
- **The plan and the issue against the tree.** "No data table was found in Material 3": Google's token set has one
  (above). The plan gives the family 8 points and depends on slice 2 alone: it is 23, and needs a text's case.
- No app states a member of these slots: the five apps were searched for the three records, and only Auth names
  them, to forward a theme's own. Cura draws seven `DataTable`s.

## Decisions

### D1. A text states its case

The gap: nothing can say "set these words in capitals" but a component that rewrites the string.

```csharp
public enum TextCase : byte { AsWritten = 0, Uppercase = 1, Lowercase = 2 }

public readonly record struct TypeStyle(…) { public TextCase Case { get; init; } }   // what a realizer reads
public sealed record ContentStyle { public TextCase? Case { get; init; } }           // laid over the role's style
public sealed record PartStyle    { public TextCase? Case { get; init; } }           // the mirror
```

- **It is a member of the type style**, beside `Mono` and `Italic` and for their reason, written in `Typography.cs`:
  a case changes the glyphs and their advances, "the measurer, the rasterizer and the raster cache all key on the
  style", and a case that lived anywhere else would be "a layout that disagrees with its own pixels". A role of a
  theme's scale can state it, which is what the handoff's Overline does.
- **A box states it for what it holds** (`ContentStyle.Case`), as it states the role: `EffectiveTypeStyle.Resolve`,
  the one function, lays it over the style it resolved. So a slot says "the theme's Caption, in capitals" without
  knowing the theme's Caption (`new PartStyle { Role = TypeRole.Caption, Case = TextCase.Uppercase }`), and a heading
  a builder draws takes the case as it takes the ink and the type.
- **The tree holds the words as written.** A realizer draws the case; no component rewrites a string.
- **Two cases and no more**: SwiftUI's `Text.Case` has the same two, applied "when displayed, using the
  environment's locale". A capital on each word (`capitalize` in CSS) is left out: CSS Text 3 itself notes that
  "authors cannot depend on capitalize to follow language-specific titlecasing conventions".

Open question 7 of the plan is settled by it: a case of the content look, and never a `bool` of a slot.

**What is heard, and what is copied.**

| | Before | After |
|---|---|---|
| The web's document | the capitals | the words as written, drawn in capitals (`text-transform`) |
| A copy, and a search of the page | the capitals | the words as written: CSS Text 3, 2.1, "must not affect the content of a plain text copy & paste operation" |
| What a browser hands a screen reader | the capitals, in every browser | the browser's choice. CSS Text 3 says "accessibility interfaces may wish to convey the apparent casing of the rendered text", and the CSS Working Group's issue 3775 (2019) says browsers "expose the transformed text, universally". Not measured here: task 1.2 reads Chrome's and Safari's accessibility trees |
| Photon's semantics node | the capitals | the words as written, by construction: the node's label is the `Text`'s content |
| A heading that sorts | "Sort by Amount", the control's `Label` | the same |
| The mapping | invariant (`ToUpperInvariant`) | Unicode's full mapping with the content language's rules, on both targets: the browser's own on the web (CSS Text 3: "the full case mappings for Unicode characters, including any conditional casing rules"), and the same on Photon, which .NET's own mapping is not (below) |

So the change never hands a reader more capitals than today, and hands fewer wherever the platform lets it.

**Each target.** The web writes `text-transform` in the text's class, or in the role's where the role states it. Its
TypeScript twin writes the same. Photon maps the string before it shapes it, in the one place that resolves a `Text`'s style, so measure, paint and
the raster cache agree. **The mapping must be the browser's, and .NET's is not**: CSS requires "the full case
mappings for Unicode characters", and the tree's own `transpiler-bcl` spec records that `"straße".ToUpper()` answers
`STRAßE` in .NET where JavaScript answered `STRASSE`. So Photon lays Unicode's special casings (the letters whose
capital is more than one letter) over .NET's mapping for the page's culture, from a table written once in the
vocabulary, or the two targets draw two widths. Task 2.4 measures a browser against it, sharp s and Turkish i
included, and settles what a selection over a text whose case changed its length maps to, before any code. An email writes
the property inline (which mail clients draw it was not read: task 2.5). The guard: `TypeStyle.Case` and
`ContentStyle.Case` join the style surface `StyleCoverageTests` enumerates, so a realizer that does not draw them
fails; `PartStyleMirrorTests` holds the mirror.

### D2. The slots: a record per component, parts at rest and sets laid over

The three slots stay, since they are what a `style:` takes and what `IAppTheme` answers. Each holds a record per
component, and each `Default` states what the components draw today, in roles.

```csharp
public sealed record TableTheme
{
    public TableLook? Table { get; init; }        // Table
    public TableLook? DataTable { get; init; }    // DataTable
    public static TableTheme Default { get; }
}
public sealed record TableLook
{
    public TableParts? Rest { get; init; }
    public TableParts? Selected { get; init; }    // laid over a selected row: Row, Cell
    public TableParts? Sorted { get; init; }      // laid over the sorted column: HeaderCell, SortIcon, Cell
    public float? HeaderMinHeight { get; init; }
    public float? RowMinHeight { get; init; }
    public float? ColumnGap { get; init; }
    public float? SelectionColumnWidth { get; init; }
    public float? SortIconGap { get; init; }
}
public sealed record TableParts
{
    public PartStyle? Header, HeaderCell, SortIcon, Row, Cell, Divider, DropLine, ResizeHandle;   // each { get; init; }
}

public sealed record ListTheme
{
    public ListItemTheme? Item { get; init; }     // ListItem, and a List's rows
    public DividerTheme? Divider { get; init; }   // Divider, and a List's and an Accordion's rules
    public AccordionTheme? Accordion { get; init; }
    public SwipeTheme? Swipe { get; init; }       // SwipeableRow
    public TreeTheme? Tree { get; init; }         // TreeView
    public static ListTheme Default { get; }
}
public sealed record ListItemTheme
{
    public ListItemParts? Rest, TwoLine, ThreeLine, Selected;   // TwoLine and ThreeLine: laid over by the row's lines
    public float? Gap { get; init; }              // between the leading slot, the text and the trailing slot
    public float? TextGap { get; init; }          // between the title and the subtitle
}
public sealed record ListItemParts { PartStyle? Container, Leading, Title, Subtitle, Trailing; }

public sealed record DividerTheme
{
    public PartStyle? Line { get; init; }         // its fill, its corners
    public float? Thickness { get; init; }
    public float? Inset { get; init; }            // a leading or a middle divider's
    public ListRuleSpan? BetweenRows { get; init; }   // Content, Padding, Full
}

public sealed record AccordionTheme
{
    public AccordionParts? Rest, Expanded;        // Expanded: laid over an open section
    public float? Gap { get; init; }              // between the title and the chevron
}
public sealed record AccordionParts { PartStyle? Header, Title, Chevron, Content; }

public sealed record SwipeTheme
{
    public PartStyle? Surface { get; init; }      // the row that slides
    public VariantStyles? Action { get; init; }   // the revealed action, by its variant
    public PartStyle? ActionIcon, ActionLabel;
    public float? ActionWidth, ActionGap;
}

public sealed record TreeTheme
{
    public TreeParts? Rest, Compact, Selected, Highlighted, DropInto, Busy;
    public PartStyle? DropLine { get; init; }
    public PartStyle? Editor { get; init; }       // the box a node's name is edited in
    public float? Indent, Gap;
}
public sealed record TreeParts { PartStyle? Row, Chevron, Icon, Label; }

public sealed record CardTheme
{
    public CardStyles? Container { get; init; }   // a look per kind
    public static CardTheme Default { get; }
}
public sealed record CardStyles { PartStyle? All, Elevated, Outlined, Filled; PartStyle Of(CardKind kind); }
```

- **The order**, the family's one line as navigation's is: layer by layer (the SDK's `Default`, the theme's slot, the
  nearest `Theme`'s, the instance's `style:`) the set at rest, then each condition the part is in, in the order its
  record declares them, each across the layers. Hover, focus, pressed and disabled are the part's own diffs, so
  "selected and hovered" is `Selected.Row.Hover`, as Ant Design's `rowSelectedHoverBg` and Material's
  `row-item-selected-hover-state-layer` name it, and "sorted and hovered" is `Sorted.HeaderCell.Hover`.
- **A colour that follows a variant is a role**: a selected row is `ThemeColor.Of(ColorRole.Subtle,
  Variant.Primary)` in `Default`, and a swipe action's fill and ink are `ColorRole.Base` and `ColorRole.OnBase`,
  resolved for the instance's `ActionVariant`, so one recipe draws seven variants.
- **A minimum height is a number of the record** (`RowMinHeight`, and a list row's in `Container.Height` of the set
  for its lines), since `PartStyle` states a size and a table's row grows with its content.
- **`ListItem`'s rule that a selected row takes no hover becomes data**: `Default.Item.Selected.Container` restates
  its fill in `Hover` and `Pressed`. `DataTable`'s `Default` restates nothing, which is what it draws today.
- **`Leading` and `Trailing`** hand the slot's content an ink, a type and an icon size, as a button's `Icon` part
  does. `Default` states none, so a row is drawn as it was; Material states both. A leading `Icon` that names no size
  is as wide as `Leading.IconSize` where the rule under the row is measured (`ContentInset`).
- **The instance's `style:` stays the family's record**: nine signatures do not move, and
  `TableTheme.Merge(theme.Table, Style)` stays the one line. `List` goes on handing its style to its rows as a theme
  for the subtree.
- **`CardKind` moves to the vocabulary** (`eQuantic.UI.Primitives`), where the table that is keyed by it lives, as
  `IconButtonKind` and `ChipKind` do. `Card.Padding` becomes `EdgeInsets?`, and a card that states none takes its
  kind's.
- **A kind beyond the catalog's is a named style** (C4): Fluent's subtle card and Carbon's zebra table are slot
  records of their packages, handed as `style:`.

### D3. A table: what each part is, and a header cell with two states at once

| Part | Drawn by | What it states |
|---|---|---|
| `Header` | the header row's box | its fill, its border, its padding |
| `HeaderCell` | the cell around a heading; the `Pressable`'s surface when the column sorts | padding; the heading's ink, type and case; `Hover`, `Focus` and `Pressed`, which a column that does not sort never shows |
| `SortIcon` | the chevron | its ink and size |
| `Row` | a body row's box, a pending row's included | fill, border, `Hover`, `Pressed`, the transition |
| `Cell` | the box around a cell's content | padding; the ink and type handed to what the cell holds |
| `Divider` | a rule under the header and between rows | its height and fill; not built where no layer states one |
| `DropLine`, `ResizeHandle` | the marks of a carried column and of a column's edge | fill; the handle's hover |

- `Table` and `DataTable` read the same record type through two members, as the bar and the rail read
  `DestinationsTheme`. `Table` draws its rules from its own `Divider` part and no longer from `ListTheme`'s.
- `Sorted` is laid over the sorted column's `HeaderCell`, `SortIcon` and `Cell` (Ant Design tints the sorted column's
  cells; `Default` states none).
- A pending row takes `Row` at rest and no state; the `Empty` node is the app's and takes no look.
- `DataTable` resolves its looks once per build and hands them to every row.
- What sorts, what a press reports, the checkbox's three states, a column's move and its resize are behaviour and do
  not change.

### D4. Lists, dividers, accordions, swipeable rows and trees

- **A list row's lines pick a set.** `TwoLine` and `ThreeLine` are laid over `Rest` for a row with a subtitle of one
  line and of two: Material states a height for each (56, 72, 88) and 12 above and below the three-line row where the
  others have 8.
- **`BetweenRows`** says where a `List`'s rule runs. `Content`, today's: from where the row above starts
  its text to the end. `Padding`, Material's: inside the row's own padding at each end (`DividerLeadingSpace` and
  `DividerTrailingSpace`, 16). `Full`: edge to edge.
- **A divider** keeps its `inset:` and its `axis:`; `Thickness` and `Inset` are numbers because one is a width or a
  height by the axis.
- **An accordion**: `Header` is the `Pressable`'s surface (its height, padding, `Hover`); `Title` and `Chevron` hand
  an ink, a type and an icon size; `Content` is the open section's padding. `Expanded` is laid over the four while a
  section is open. Its rules are `Divider`s, as today.
- **A swipeable row**: `Surface`, and an `Action` by variant with its icon and its label.
- **A tree**: `Row` (height, padding, corners, `Hover`), `Chevron`, `Icon`, `Label`; `Compact` for a pointer target,
  whose row is shorter today; `Selected`; `Highlighted`, the row the keys stand on, whose ring is a border of the
  row since the focus is on the tree (the menu's word, #2575); `DropInto`, the row a carried node would land in;
  `Busy`, a node at work, which falls back to `IAppTheme.DisabledOpacity` where no layer states an opacity.
  `DropLine` and `Editor` are parts.
- Which glyph says "open" stays the component's (`ChevronUp` and `ChevronDown`, `ChevronRight` and `ChevronDown`,
  each mirrored right to left by the glyph's own flag). A chevron that turns is weighed under "Open".

### D5. Cards, and a colour that names a role per mode

- `Container` is a table per `CardKind`, `All` beneath each. A look's `Hover`, `Focus` and `Pressed` are shown by a
  card inside a `Pressable`, since a box inside an enabled control takes its states (#1391): the capability is the
  node around the card, never a flag on it.
- **The gap**: a recipe cannot say "the border role, in dark only". `ThemeColor` gains

  ```csharp
  public static ThemeColor ByMode(ThemeColor light, ThemeColor dark);
  ```

  which resolves to a token whose light legs are `light`'s and whose dark legs are `dark`'s, every contrast leg
  included. `Default`'s elevated card states `Border = new ThemeBorder(1, ThemeColor.ByMode(new ColorToken(Color.Transparent),
  ColorRole.Border))`, which is the rule `Card.cs` quotes from the handoff (§05) with the contrast legs the half
  token drops today. It
  crosses in the theme's JSON as the other forms of a `ThemeColor` do.

### D6. Right to left, long content, many rows, the first paint, what is heard

| Question | Answer |
|---|---|
| Right to left | paddings and insets are start and end; a heading's sort chevron follows its label; the resize handle is at the cell's end edge; a list's rule starts from the reading's start; a directional chevron is drawn mirrored |
| A cell too long | a `DataTable` cell is cut at its column's edge (#2681) and a `Table` cell after one line, as today; a heading in capitals is measured and cut as drawn |
| A thousand rows | `DataTable` builds every row, as today, and its looks are resolved once per build; on the web the rows share their classes. A table that builds only what is in view is `TableView` |
| An empty table | the header and the app's `Empty` node; no part is drawn for the body |
| The server's first paint | every look is data lowered to classes: the first paint is complete, a hover and a case included, and no script is needed for any of it |
| What a screen reader hears, and the keys | unchanged: a heading's "Sort by …", the row and select-all checkboxes' names, an accordion header's expanded state, a list row named by its title and subtitle, a destination's selected state, the tree's roles, arrows, typeahead and rename. D1 is the one change: fewer capitals handed to a reader |

### D7. What each language states

**`PhotonTheme`** answers each record's `Default`: today's looks, so no pin of the variant matrix and no golden
moves. `docs/design/tokens.json` gains the recipes.

**`MaterialTheme`**, from the token files named, each at 41.1.19 unless marked:

| Part | Value |
|---|---|
| Data table (`md.comp.data-table`, v0.161) | header on `Surface`, 56 tall, the headline in `TitleSmall` on `OnSurfaceVariant`, as written; a heading that sorts hovers to `OnSurface`, its sort icon too; a row on `Surface`, 52 tall, its label in `BodyMedium` on `OnSurface`, a 1dp `OutlineVariant` rule; selected on `SurfaceVariant`; a hover layer of `OnSurface` at 0.08, selected or not; a disabled label at 0.38; the container's corners extra small with a 1dp `OutlineVariant` outline |
| `Table` | the same record, without the selected and sorted sets |
| List item (`ListTokens`, `ListItem.kt`) | container on `Surface`; 56, 72 and 88 tall; 16 at each side, 8 above and below, 12 for three lines; 16 after the leading slot and before the trailing one; label `BodyLarge` on `OnSurface`; supporting text `BodyMedium` on `OnSurfaceVariant`; leading and trailing icons 24 on `OnSurfaceVariant`; trailing text `LabelSmall`; selected on `SecondaryContainer` with every part on `OnSecondaryContainer`; disabled, each part at 0.38 |
| Divider (`DividerTokens`, `ListTokens`) | 1dp, `OutlineVariant`; between a list's rows, 16 from each end |
| Elevated card | `SurfaceContainerLow`, medium corners, level 1; level 2 hovered; no outline in either mode |
| Filled card | `SurfaceContainerHighest`, level 0; level 1 hovered |
| Outlined card | `Surface`, a 1dp `OutlineVariant` outline, level 0; level 1 hovered; the outline `OnSurface` focused |
| A disabled card | the container at 0.38, an outline at 0.12 |

Three values `MaterialTheme` holds today are not Material's, and are corrected: the elevated card on `Surface`
(`SurfaceContainerLow`), the list's supporting text in the Caption role (`BodyMedium`), and a selected row on the
primary variant's subtle fill (`SecondaryContainer`).

**What Material has no component for**, said plainly: a tree, an accordion and a swipe's revealed action have no
token file and no Compose component. `ExpandedListTokens` and `RevealListTokens` name an expandable list item and
icon buttons revealed behind a row, an anatomy the catalog does not have, and neither `ListItem.kt` nor
`ListItemDefaults.kt` reads them. For
those three, `MaterialTheme` keeps `Default`'s anatomy with Material's roles, type and the list item's measures,
and says so beside each. Google's own answer where it has one is Flutter's `ExpansionTile` (an icon that turns half
a turn in 200 ms), which "Open" weighs.

Not stated, because not read: Material's guidance for any of these (`m3.material.io`), and the expressive lists
(segmented items whose shape changes with a state), a kind the catalog's `List` does not have.

### D8. Where this meets spacing as a theme token (#2448)

#2448 makes a spacing a `Space` (a step of the theme's scale, or a number of dp) and retypes "every spacing member
of the component theme slots"; its design lists `TableTheme`'s and `ListTheme`'s by name, and says "sizes stay
`float`". Whichever lands second writes these, so the records here are stated in both:

| A spacing: `Space?` once #2448 is on `main` | A size: `float?` either way |
|---|---|
| `TableLook.ColumnGap`, `.SortIconGap` | `TableLook.HeaderMinHeight`, `.RowMinHeight`, `.SelectionColumnWidth` |
| `ListItemTheme.Gap`, `.TextGap` | |
| `DividerTheme.Inset` | `DividerTheme.Thickness` |
| `AccordionTheme.Gap` | |
| `SwipeTheme.ActionGap` | `SwipeTheme.ActionWidth` |
| `TreeTheme.Indent`, `.Gap` | |
| every `PartStyle.Padding`, an `EdgeInsets` whose sides become `Space`; `Card.Padding` | every `PartStyle.Width` and `.Height` |

Each `Default` states a spacing as the step the component writes today (`Space.S3`, `Space.S4`), never its number,
so a theme on another grid moves it. Two places add spacings to a size and resolve them against the theme's scale
first, as #2448 requires ("two spacings do not add: a sum is resolved first"): `ListItem.ContentInset` (a padding,
the leading slot's width and a gap) and `TreeView`'s indent by level. The members this design folds into a part's
`Padding` (`CellPaddingX`, `ItemPaddingX`, `SectionPaddingX`, `TreePaddingX` and their like) leave #2448's list
with them.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts and conditions | a part look becomes a `BoxStyle` | read directly | read directly; an email draws no state | the census: the family's two files hold only `kept:`; `ThemeSlotsTests`; a source test per component |
| A text's case | `text-transform` in the text's class | the string mapped as a browser maps it (Unicode's full mapping, the page's culture) where the style is resolved; the semantics label as written | the property inline | `StyleCoverageTests`; a cross-pin of a heading's width in capitals on both targets, a sharp s and a Turkish i included; Photon's semantics node |
| `ThemeColor.ByMode` | `light-dark()` of the two legs, the contrast pair included | the token's legs | the light leg | `ThemeBridgeTests`; the elevated card in dark at Standard and at More on both targets |
| A header cell's two states | the sorted look's classes and its hover rule | the control's states over the sorted look | none | a golden per cell (rest, hovered, sorted, sorted and hovered) on both targets, an assertion beside each |
| Material's table, list and cards | | | | one golden both targets are compared with per component, an assertion beside each (the header's 56, the selected row's fill, the elevated card's container), and the same screens in Compose beside the list and the cards |
| Cura's header | | | | a sample screen whose theme states 11.5 over 14, weight 800, tracking 0.6, in capitals, and nothing else |
| Focus, roles, keys | | | | the accessibility tree and the keys of each component, equal on both targets and to today's, pinned before the first edit |

**What a target itself cannot do.** An email draws no state. Nothing else.

## The slices

The plan gave the family 8 points. It is 23, in five slices that each hold something a person can use.

| # | What holds | Type | Points | Breaks or adds | Issue | Depends on |
|---|---|---|---|---|---|---|
| L1 | A text states its case, and every target draws it | User Story | 5 | adds | new, under #2451 | none |
| L2 | A table's header, rows and cells take their look from the theme | User Story | 5 | breaks | new, under #813 | L1 |
| L3 | List rows, dividers and swipeable rows take every part's look from the theme | User Story | 5 | breaks | new, under #813 | none |
| L4 | Accordions and trees take every part's look from the theme | User Story | 5 | breaks | new, under #813 | L3 (the same record) |
| L5 | A card's kinds are recipes of the theme | User Story | 3 | breaks | new, under #813 | none |

**Breaks, so before the tag: 18** (L2 to L5: the 56 members go, `CardKind` moves, `Card.Padding` widens).
**Adds: 5** (L1). L1 adds a vocabulary and removes nothing, but L2 cannot land without it: once
`HeaderUppercase` goes, a heading's capitals have nowhere else to live. So all 23 are before the tag.

#813 stays as the parent and closes with the last. L3 and L5 wait for nothing; L2 waits for L1. L3 leaves the
three members the accordion and the tree read too (`QuietFill`, `TitleColor`, `ChevronColor`) for L4, so `main` is
whole between the two.

## The surface that moves

Arrive: `TextCase`, `TypeStyle.Case`, `ContentStyle.Case`, `PartStyle.Case`, `ThemeColor.ByMode`, `TableLook`,
`TableParts`, `ListItemTheme`, `ListItemParts`, `DividerTheme`, `ListRuleSpan`, `AccordionTheme`, `AccordionParts`,
`SwipeTheme`, `TreeTheme`, `TreeParts`, `CardStyles`, each slot's `Default`, `eQuantic.UI.Primitives.CardKind`.
Go: the 18 members of `TableTheme`, the 33 of `ListTheme`, the 5 of `CardTheme`,
`eQuantic.UI.Components.CardKind`. `Card.Padding` becomes `EdgeInsets?`. The lines an app meets:

- `new TableTheme { HeaderFill = c }` is `new TableTheme { DataTable = new() { Rest = new() { Header = new() {
  Background = c } } } }`.
- `HeaderUppercase = false` is `HeaderCell = new() { Case = TextCase.AsWritten }`.
- `new ListTheme { TitleColor = c }` is `new ListTheme { Item = new() { Rest = new() { Title = new() { Foreground =
  c } } } }`; `DividerColor = c` is `Divider = new() { Line = new() { Background = c } }`, and no longer moves a
  `Table`'s rules, which are `Table.Rest.Divider`.
- `new CardTheme { Shape = ShapeScale.Medium }` is `new CardTheme { Container = new() { All = new() { Shape =
  ShapeScale.Medium } } }`.
- A file that names `CardKind` needs `using eQuantic.UI.Primitives;`.

Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`, `shared/nodes.ts`, `shared/css-values.ts`, the
generated design system and enum unions, `EnumValueAbiTests`' baseline (`TextCase` and `ListRuleSpan` arrive,
`CardKind` changes its name), the bridge's pinned JSON, `docs/design/tokens.json`, the wiki's Fields and Styles and
Lists and Data pages in five languages under each release's mark, the Upgrading entry for the lines above, and the
served runtime's delta. The company site's `Card(` and `Table(` calls are read in each slice; none states a slot.

## Open, the owner's

Each recommendation first. The ones with points only add, and are in no slice.

1. **The split and its 23 points**, and L1 under #2451. Recommended: as tabled.
2. **Photon's Overline role in capitals.** The handoff says "uppercase" and no realizer draws it. Recommended: yes,
   in L1, `PhotonTheme`'s Overline states `Case = Uppercase`, after a search of the five apps for texts in that role
   (not made for this design). The alternative leaves the handoff's own role unfaithful.
3. **What a browser hands a screen reader for a text drawn in capitals.** Recommended: ship D1 as written, since it
   is never worse than today; if task 1.2 finds a browser that hands the capitals and a reader that spells them,
   file it as a story of its own (a heading named apart from what it draws) and not as a reason to keep the string
   rewritten.
4. **A chevron that turns** (Flutter, Fluent, Carbon): `PartStyle.Transform` and `PartDiff.Transform`, which the
   realizers already draw and glide, and one glyph where the components swap two. Adds, 2 points. Recommended: after
   the tag, as #2454's first Fluent slice needs it; the mirror's two lines then go, and their reason ("later #2451")
   is corrected now, since no slice of #2451 reshapes the transform.
5. **A header that stays, and a look while the table is scrolled** (Carbon's and Material Components Web's headers
   stay; Polaris's first column takes an edge while the table is scrolled): `TableLook.PinnedHeader` and
   `TableLook.Scrolled`, a `PartDiff`, over `Pinned` and `BoxStyle.Scrolled`, which exist. Adds, 3 points.
   Recommended: after the tag, with the first app that asks.
6. **A panel that grows** (an accordion's content and a tree's branch; Carbon's accordion transitions its panel's
   height): a member of #2575's `PresenceLook` for a part that enters by growing along an axis and takes its
   siblings with it, which no member says. Adds, 5 points, under #2451 after O1. Recommended: after the tag.
7. **A table's sizes and its stripes** (Fluent's three, Carbon's five, Ant Design's three; Carbon's and Apple's
   alternate rows): a `size:` with a `SizeStyles`, and a set laid over every other row. Adds, 3 points. Recommended:
   #2454, with the language that needs each.
8. **A card that is pressed, selected or disabled as a parameter of `Card`.** The looks are in the record now; a
   card inside a `Pressable` shows hover and press. A disabled card needs the card to know, since
   `PartStyle.Disabled` is laid at build. Adds, 2 points. Recommended: after the tag.
9. **A list row's overline, its top alignment at three lines, and Material's expressive and reorder looks**
   (`ListTokens`' overline and the shapes a state changes, `ReorderListTokens`, which is the dragged look #2481
   brings). Adds, 5 points. Recommended: #2454's Material slice.
10. **A rule the row draws itself**, so a leading slot the app built needs no `leadingWidth:`. Adds, 3 points.
    Recommended: not now; no author's look needs it, and the arithmetic is the same on both targets.
11. **`SortableTheme`** keeps its four numbers: they are read by the realizers for a carried copy, and the census
    line of each gets a cell that carries a row or a `kept:` reason in L3. Recommended: as written.
12. **The names**: `TextCase` and `AsWritten`, `TableLook`, `ListRuleSpan` and its `Content`, `Padding` and `Full`,
    `BetweenRows`, `Highlighted`, `DropInto`, `Busy`, `SwipeTheme`, `ByMode`.

## Sources, each read on 2026-12-27

- Compose Material 3 at `androidx-main` (the token folder's last commit `3dba9d2e`, 2026-12-14), under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `tokens/ListTokens.kt`, `ExpandedListTokens.kt`, `ReorderListTokens.kt`, `RevealListTokens.kt`,
  `ElevatedCardTokens.kt`, `FilledCardTokens.kt`, `OutlinedCardTokens.kt`, `DividerTokens.kt`,
  `MeasurementTokens.kt` (each `VERSION: 41.1.19`), `ListItem.kt`, `ListItemDefaults.kt`; the folder's and the token
  folder's listings through GitHub's API
- Material Components Web at `master`:
  <https://raw.githubusercontent.com/material-components/material-components-web/master/packages/mdc-tokens/v0_161/_md-comp-data-table.scss>
  ("Design system version: v0.161"), the listing of `packages/mdc-tokens/v0_161`, and
  `packages/mdc-data-table/_data-table-theme.scss` (Material 2's: a row of 52, 16 at each side of a cell, a selected
  row at the primary colour's 0.04)
- Flutter at `master`, under <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>:
  the ten files named above
- Fluent UI React v9, under <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/>:
  the `use…Styles.styles.ts` of `TableRow`, `TableHeaderCell`, `TableCell`, `ListItem`, `Card`, `Divider`,
  `AccordionHeader` and `TreeItemLayout`, `useAccordionHeader.tsx` and `TreeItemChevron.tsx`
- Carbon at `main`, under <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/>:
  `data-table/_data-table.scss`, `data-table/sort/_data-table-sort.scss`, `accordion/_accordion.scss`,
  `treeview/_treeview.scss`
- Ant Design: <https://raw.githubusercontent.com/ant-design/ant-design/master/components/table/style/index.ts>
- Polaris: <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-react/src/components/IndexTable/IndexTable.module.css>
- Apple, from each page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/lists-and-tables.json>,
  `disclosure-controls.json` and `outline-views.json` beside it
- .NET MAUI: <https://raw.githubusercontent.com/dotnet/docs-maui/main/docs/user-interface/controls/collectionview/selection.md>
- Blazor: <https://raw.githubusercontent.com/dotnet/aspnetcore/main/src/Components/QuickGrid/Microsoft.AspNetCore.Components.QuickGrid/src/Themes/Default.css>
  and `QuickGrid.razor` beside its folder
- CSS Text Module Level 3, 2.1 (Candidate Recommendation Draft, 14 August 2026): <https://www.w3.org/TR/css-text-3/>
- The CSS Working Group's issue 3775, "text-transform's design, intent and reality resolution" (opened 2019-03-28,
  closed), its first post, through GitHub's API: <https://github.com/w3c/csswg-drafts/issues/3775>
- SwiftUI, from each page's data: <https://developer.apple.com/tutorials/data/documentation/swiftui/text/case.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/environmentvalues/textcase.json>
- Compose's `tokens/StateLayerTokens.kt` (41.1.19), for the hover layer's 0.08
- The tree's own `openspec/changes/spacing-is-a-theme-token` (#2448's design), for D8, and
  `openspec/specs/transpiler-bcl/spec.md` ("A letter whose full upper case lengthens"), for what .NET's `ToUpper`
  answers
- Flutter's `painting/text_style.dart`, beside the ten files above

Not read: <https://m3.material.io>; the handoff's §05 itself (it is quoted from `Card.cs`); what a speech engine
does with a short word in capitals, and what any screen reader says of a text a browser draws in capitals (a search
returned reports, none read as a page); whether a browser has changed since the 2019 issue; whether MAUI has a table
or a tree; how Flutter's expansion tile and Fluent's accordion panel reveal their content (Fluent's style names a
`collapseMotion` slot); Fluent's `DataGrid` and `TableHeader` styles; Carbon's structured list and tile, Polaris's
resource item and card, Ant Design's tree, past their names; a mail client's support for `text-transform`; how many
`Table`s the apps draw; where Apple's lists start the rule between rows; what .NET's `ToUpper` answers for a
Turkish culture (the sharp s is the tree's own spec's); a device or a simulator. Not measured: anything. Group 1 of the tasks is what this rests
on.
