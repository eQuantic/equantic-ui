# Tasks

The five groups after the first are the five slices of `design.md`, in the order they land. Each is taken over by
the change of its own slice. A group's C# lands with its TypeScript twin in the same commits.

## 1. Measure what the design rests on

- [ ] 1.1 Pin, before any edit: the variant matrix, the transpiled pins and the goldens of the nine components;
      what each says (role, name, state) on the web and in Photon's semantics; `ThemeBridgeTests`; the census as
      cut. Name the writer of each of the 23 `TableView` and `CustomScrollView` lines of the census.
- [ ] 1.2 What Chrome's and Safari's accessibility trees hold for a text under `text-transform: uppercase` and for
      the same text in a `columnheader`, and what VoiceOver says for "Add", "ID" and "Amount" in each; written into
      `design.md` beside D1's table.
- [ ] 1.3 `ListItem.kt`, `ListItemDefaults.kt`, `Card.kt` and `Divider.kt` read whole, and the same list and cards
      built in Compose for the goldens of groups 4 and 6.
- [ ] 1.4 The theme's JSON in bytes under `PhotonTheme` and `MaterialTheme`, before any edit.
- [ ] 1.5 Check: the pins of 1.1 are green on the branch as cut, on both targets.

## 2. A text states its case (L1) (#3123)

- [ ] 2.1 `TextCase`; `TypeStyle.Case`; `ContentStyle.Case` and its `Merge`; `PartStyle.Case` and
      `PartStyleMirrorTests`; `EffectiveTypeStyle.Resolve` lays the box's case over the style it resolved. The twins
      and the enum union.
- [ ] 2.2 The web realizer and its twin: the case in the text's class, and in a role's where the role states it.
- [ ] 2.3 Measure first: what a browser draws for "straße", "ﬁne" and a Turkish "bilgi" under
      `text-transform: uppercase`, and what .NET's `ToUpper` answers for each with the page's culture. Then Photon:
      Unicode's special casings laid over .NET's mapping, from a table written once in the vocabulary, where a
      `Text`'s style is resolved, so measure, paint and the raster cache agree; the semantics label as written.
- [ ] 2.4 What a selection, a caret and a copy over a text whose case changed its length map to, decided against
      CSS Text 3 before any code, and held by a test with a sharp s.
- [ ] 2.5 The email realizer: the property inline, after reading which mail clients draw it.
- [ ] 2.6 `PhotonTheme`'s Overline, if the owner says yes ("Open", 2), after the five apps are searched for the role.
- [ ] 2.7 `PublicAPI.Unshipped.<branch>.txt`; read the diff.
- [ ] 2.8 Proof: `StyleCoverageTests` fails without each realizer's part; a heading's width in capitals equal on
      both targets, a sharp s and a Turkish i included; the web's document and a copy hold the words as written (a
      browser test);
      Photon's semantics node; a sample screen with an Overline and a heading.

## 3. A table's header, rows and cells (L2) (#3125)

- [ ] 3.1 `TableLook`, `TableParts` and `TableTheme` with their `Merge` and `Default`; the 18 members go. The twins
      and the bridge's pin, read line by line.
- [ ] 3.2 `Table.Build` and `DataTable`: the parts from the sets, resolved once per build; `Sorted` over the sorted
      column; a heading that sorts shows `HeaderCell`'s states; `Table` draws its own rules; no string is rewritten.
- [ ] 3.3 `PhotonTheme` answers the default; `MaterialTheme` states `md.comp.data-table`.
- [ ] 3.4 The census draws a sorted, selectable table, a carried column and a resized one, so no member moves
      nothing; a source test per component; the family's lines for the two regenerated, each remaining one `kept:`.
- [ ] 3.5 Proof: the matrix's files for the two byte for byte; a golden per header cell (rest, hovered, sorted,
      sorted and hovered) on both targets with an assertion beside each; Material's table against the tokens; a
      sample screen whose theme alone draws Cura's header; a table of a thousand rows resolves its looks once (a
      count, not a time); what a table says unchanged.

## 4. List rows, dividers and swipeable rows (L3) (#3126)

- [ ] 4.1 `ListItemTheme`, `ListItemParts`, `DividerTheme`, `ListRuleSpan`, `SwipeTheme` and `ListTheme` holding
      them, with their `Merge` and `Default`; the 18 members only these three components read go, and the three
      the accordion and the tree read too (`QuietFill`, `TitleColor`, `ChevronColor`) stay until group 5. The twins
      and the bridge's pin.
- [ ] 4.2 `ListItem.Build`: the set for its lines, then `Selected`; `Leading` and `Trailing` hand their look;
      `ContentInset` reads `Leading.IconSize`. `List`: the rule by `BetweenRows`. `Divider`. `SwipeableRow`: the
      action by its variant.
- [ ] 4.3 `PhotonTheme` answers the default; `MaterialTheme` states `ListTokens` and `DividerTokens`, the
      supporting text in Body medium and a selected row on `SecondaryContainer`.
- [ ] 4.4 The census: the lines regenerated; `SortableTheme`'s four given a cell that carries a row, or a `kept:`
      reason.
- [ ] 4.5 Proof: the matrix's files byte for byte; a list under `Content` and under `Padding`, left to right and
      right to left, on both targets; Material's one, two and three-line rows, selected and disabled, against the
      tokens and beside Compose's; what a row says unchanged.

## 5. Accordions and trees (L4) (#3131)

- [ ] 5.1 `AccordionTheme`, `AccordionParts`, `TreeTheme`, `TreeParts` with their `Merge` and `Default`; the last 15
      members of `ListTheme` go. The twins and the bridge's pin.
- [ ] 5.2 `Accordion.Build`: `Expanded` over an open section. `TreeView`: the sets in the record's order, the
      editor and the drop line as parts, `Busy` falling back to the theme's disabled opacity.
- [ ] 5.3 `PhotonTheme` answers the default; `MaterialTheme` keeps the anatomy with its roles and says so.
- [ ] 5.4 The census draws a carried node and a busy one; the tree's nine lines and the accordion's regenerated.
- [ ] 5.5 Proof: the matrix's files byte for byte; a tree row selected, highlighted and both, on both targets; the
      tree's keys, typeahead and rename unchanged; what each says unchanged.

## 6. A card's kinds (L5) (#3132)

- [ ] 6.1 `ThemeColor.ByMode`, its form in the theme's JSON and its twin. `CardKind` in the vocabulary;
      `CardStyles` and `CardTheme` with `Merge` and `Default`; the 5 members go; `Card.Padding` optional.
- [ ] 6.2 `Card.Build` reads its kind's look and decides nothing by its kind.
- [ ] 6.3 `PhotonTheme` answers the default; `MaterialTheme` states the three cards, the elevated one on
      `SurfaceContainerLow`.
- [ ] 6.4 Proof: the matrix's file byte for byte, but for the elevated card's border in dark at More contrast, read
      and explained; the three cards under `MaterialTheme` against the tokens and beside Compose's, in light and
      dark; a card inside a `Pressable` shows its kind's hover on both targets.

## 7. The documents, in each slice

- [ ] 7.1 The wiki's Fields and Styles and Lists and Data pages in five languages, each section under the mark of
      the release it ships in; the Upgrading entry for the lines of `design.md`.
- [ ] 7.2 The ledger entry under `docs/ledger/`, citing the slice's issue; `docs/design/tokens.json`; the served
      runtime's delta; the company site's `src/` searched for `TableTheme`, `ListTheme`, `CardTheme` and `CardKind`.
- [ ] 7.3 The plan (`docs/design-systems/2452-…`): slice 12's row and paragraph, open question 7 as settled, and
      "no data table was found in Material 3" corrected. `part-style-mirror.baseline.txt`'s two transform lines,
      whose reason names a rework no slice of #2451 holds.
- [ ] 7.4 Check: `./scripts/check-openspec.sh`.
