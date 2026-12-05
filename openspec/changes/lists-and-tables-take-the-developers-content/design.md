## Context

#1607 set the content pattern this family follows: the component's box states the look (`BoxStyle.Content`,
`Foreground`) for whatever the developer's node is, and the `Pressable` the component returns states no `Label`, so
both targets name it by the words inside it (the web's `<button>` by its text, Photon's semantics by `TextWithin`).

## Decisions

### 1. A row is named by its title and its subtitle

A pressable `ListItem` was named by its `Title` string. With the title a node, the row states no `Label`, and the
words inside it name it: the title's, then the subtitle's. Flutter's `ListTile` does the same, its semantics merging
the title and the subtitle into one label. The alternative, a naming part around the title alone, does not apply: a
row is a button or a destination, and #1916's parts name the fields, the checkboxes, the radios, the switches and the
groups, not a button.

A trailing that carries words of its own (a meta caption, a count) joins the name as well, as it does in Flutter. A
trailing control (a `Switch`) is a control of its own inside the row, as it was.

### 2. The title look is the row's, for any title

The row's title was a `Text` with the slot's title size, line height, weight and colour on one line. It is now a box
around the developer's title stating that type (`ContentStyle.Type`, the `TypeStyle` the slot builds), the `BodyM`
role, one line and the title colour. The subtitle's box states the caption role, the lines `SubtitleLines` allows and
the subtitle colour. A string, or a bare `Text`, is drawn as it was, which the variant matrix's unchanged Photon
boxes and the parity fixture hold.

### 3. `actionLabel` is `actionTitle`

`SwipeableRow`'s revealed action showed its icon and its words, and the action was named by the words through
`Label`. Its words become a node, which #1580's decision 1 does not let be called a label: `label` is the accessible
name here. Flutter's `SlidableAction` (a package) calls them `label`, and #1580 renames that word everywhere it meant
content, so the parameter is `actionTitle`. The icon stays an `Icons`, as a destination's glyph does.

### 4. `ListDetail` moves to its own task

`ListDetail` draws its titles through an `AppBar` in each pane, and the bar takes its title as a string until #1611
makes it a node. Drawing a node title here around the bar would draw what the bar should, so the two titles move to
#2086, which starts once #1611 is on `main` and hands them straight to the bar's title.
