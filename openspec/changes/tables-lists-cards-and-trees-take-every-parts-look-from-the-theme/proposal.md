# Tables, lists, cards and trees take every part's look from the theme

Designs #813 (slice 12 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue of
feature #2452 of epic #1035. It is the whole family's design, as #2574's and #2575's are for theirs: measured against
what fidelity to the authors needs, the family is 23 points and not the plan's 8, so it is delivered in five slices
(`design.md`, "The slices"), each with a change of its own that takes over its task group and its requirements.

## Why

Nine components read 56 loose members of three records (`TableTheme` 18, `ListTheme` 33, `CardTheme` 5, in
`src/eQuantic.UI.Primitives/Theme`) and write the rest themselves: 76 lines of the family's census and 9 of the
tree's (`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look`). A table's heading is `TypeRole.Caption`,
written twice in `DataTable.cs`; a selected row is `theme.Colors(Variant.Primary).Subtle` in three components; a
card's kind is a switch in `Card.Build`; and a heading is set in capitals by rewriting its string
(`column.Header.ToUpperInvariant()`).

So a design language cannot say its own. Read in Google's sources on 2026-12-27, Material 3's data table has a
header of 56 in Title small on `OnSurfaceVariant`, as written, and a selected row on `SurfaceVariant`; its list
item's supporting text is Body medium and its selected item stands on `SecondaryContainer`; its elevated card
stands on `SurfaceContainerLow`. `MaterialTheme` draws the elevated card on `Surface`, the supporting text in the
Caption role and a selected row on the primary variant's subtle fill. Cura's header (11.5 over 14, weight 800,
tracking 0.6, in capitals), which #813 first asked for, is no role of the scale. And one of those looks the SDK
cannot say at all: nothing in the vocabulary states a text's case, so the capitals are in the string, which is what
a copy takes, what a screen reader is handed, and wrong for a Turkish heading.

## What Changes

- **A text states its case.** `TextCase` (`AsWritten`, `Uppercase`, `Lowercase`) is a member of `TypeStyle`, which
  every realizer draws, and of the content look (`ContentStyle.Case`, `PartStyle.Case`), which lays it over a role.
  The tree holds the words as written; no component rewrites a string. It settles the plan's open question 7.
- **Each of the three slots is a record per component, and a part is a `PartStyle`**: a table's header, header cell,
  sort icon, row, cell and rule; a list row's container, leading slot, title, subtitle and trailing slot; a divider's
  line; an accordion's header, title, chevron and content; a swipe's surface and action; a tree's row, chevron, icon
  and label; a card's container by kind. Selected, sorted, expanded, highlighted and the rest are sets laid over, and
  hover, focus, pressed and disabled are each part's own. The 56 loose members go, and each record's `Default` states
  what the components draw today, in roles.
- **A header cell that sorts has its own hover and press**, and "sorted" is laid over it, so a sorted heading under
  the pointer is the hover of the sorted look.
- **A list says where the rule between its rows runs**: from the row's text (today's), inside the row's padding
  (Material's), or edge to edge.
- **A recipe names a role per mode**: `ThemeColor.ByMode(light, dark)`, which the elevated card's dark border is
  written with, keeping the contrast legs the half token drops today.
- **`MaterialTheme` states Material 3's data table, list item, divider and three cards** from Google's token files,
  and three of its values that are not Material's are corrected.

## For an app

An app that states none of the three slots writes nothing, and under `PhotonTheme` is drawn as it was. One that
states a member writes the part: `new TableTheme { HeaderFill = c }` is `new TableTheme { DataTable = new() { Rest =
new() { Header = new() { Background = c } } } }`. A file that names `CardKind` needs `using eQuantic.UI.Primitives;`.
Cura's header is a theme and nothing else: `HeaderCell = new() { Type = new TypeStyle(11.5f, 14, FontWeight.ExtraBold,
0.6f, …), Case = TextCase.Uppercase }`. None of the five apps measured states a member of these slots (searched on
2026-12-27; Auth forwards a theme's own).

## Capabilities

### Modified Capabilities

- `typography`: a text states its case, and every target draws it.
- `theme-slots`: the three slots' records, parts and conditions; a role per mode; the slots' defaults; Material's
  table, list, divider and cards.
- `catalog-look`: the nine components write no look.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `TextCase`, `TypeStyle.Case`, `ContentStyle.Case`, `PartStyle.Case`,
  `ThemeColor.ByMode`, `CardKind` (from `eQuantic.UI.Components`), `TableTheme`, `ListTheme`, `CardTheme` and their
  records, `PhotonTheme`.
- **Components**: `Table`, `DataTable`, `ListItem`, `List`, `Divider`, `Accordion`, `SwipeableRow`, `Card`,
  `TreeView`; `Card.Padding` becomes optional. The roles, the keys and what a screen reader hears do not change,
  except that a heading in capitals is handed to a reader as written wherever the platform allows it.
- **Material**: the three slots, from `ListTokens`, `DividerTokens`, the three card token files and
  `md.comp.data-table`.
- **Realizers**: the web realizer and its TypeScript twin (a text's case, a colour by mode), Photon's text path (the
  string mapped with the page's culture where a style is resolved, the semantics label as written), the email
  realizer (the case inline).
- **Public surface**: moves in `eQuantic.UI.Primitives`, `eQuantic.UI.Components`, `eQuantic.UI.Material` and
  `eQuantic.UI.Web`. **Developer surface outside C#**: does not move.
- **Principles** (`docs/PRINCIPLES.md`): 4 and 5 (a case is "as written", a rule runs from the "content"), 6
  (Flutter read first, and where it has no answer, a text's case, said so), 7 (the handoff's Overline is in
  capitals, and now can be), 13 (the 56 members go, none kept), 14 (a gap closed in the vocabulary, never a string
  rewritten in a component) and 15 (a component writes no look). It bends none.
