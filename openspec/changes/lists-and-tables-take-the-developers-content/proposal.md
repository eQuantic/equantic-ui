## Why

Closes #1615, the content half of #1551 (lists and tables take the developer's own content and a style of their own),
a family slice of the feature #1545 under the epic #898 (1.0: the web SDK stable). The style and builders half is
#1614. #1580's design settled the shape: where a component draws what the developer hands it, the parameter is a
`VisualNode` named as Flutter names it, and #1577 made a string a node and hands content the look its component
resolved. #1607 took it for buttons, chips and selection controls.

Measured on main by the guard #1580 put on the tree: a list row's title and subtitle, an accordion section's header,
a swipeable row's revealed action and a list-detail's two titles are text (six `text` entries in
`lists-and-tables.baseline.txt` that name #1551). This change takes the first four. A list-detail draws its titles
through an `AppBar`, whose title is a string until #1611 makes it a node, so its two move with #2086, which starts once
#1611 is on `main`. A developer who wants a row whose title carries a badge, an
accordion header with an icon, or a revealed action drawn as their own has no way to say it.

## What Changes

- **Content is a node.** A string still converts to a node (#1577), so a call that passed a string reads as it did:
  - `ListItem`'s `title` and `subtitle` are nodes (Flutter's `ListTile.title` and `subtitle`). Its `leading` and
    `trailing` already were.
  - `AccordionItem`'s `Title` is a node (Flutter's `ExpansionTile.title`).
  - `SwipeableRow`'s `actionLabel` becomes `actionTitle`, a node: `label` is the accessible name in this vocabulary
    and never content (#1580's decision 1).
- **The content takes the component's look.** Each component states the look it hands its content
  (`BoxStyle.Content` and `Foreground`): a row's title takes its title style on one line in the title colour, its
  subtitle the caption on the lines `SubtitleLines` allows in the subtitle colour, an accordion's header the label
  role, and a revealed action's title the caption on one line in the action's on-colour. A string or a bare `Text`
  is drawn as it was.
- **A control is named by its content.** A pressable row, an accordion header and a revealed action state no
  `Label` of their own, so both targets name each by the words of its content, as they name a button (#1607): a
  child that is a component of the app's own still names it. A pressable row is then read by its title and its
  subtitle together, as Flutter's `ListTile` merges them.
- **The guard shrinks.** The four content entries leave the family's file. `ListDetail`'s two stay, naming #2086.

What a developer writes:

```csharp
ListItem(Row(gap: 4, children: [Text("Inbox"), Badge(3)]), "3 new", onPressed: Open)
new Accordion([new AccordionItem(Row(gap: 8, children: [Icon(Icons.Info), Text("Shipping")])) { Content = body }])
new SwipeableRow(row, actionTitle: "Archive", Icons.Check, onAction: Archive)
```

Parts reached: the components (`eQuantic.UI.Components`) and their transpiled twins; the web realizer and Photon
unchanged. The public surface moves: the constructors and members named above take nodes. The developer surface
(csproj, appsettings, templates) does not move.

**Breaks, preview.** A call that passed the words by position compiles unchanged, since a string converts to a
node. One that named `actionLabel:` names `actionTitle:`, and code that read `ListItem.Title`, `ListItem.Subtitle`,
`AccordionItem.Title` or `SwipeableRow.ActionLabel` as a string reads a node. A pressable row's accessible name gains
its subtitle's words.

Principles followed (`docs/PRINCIPLES.md`): 15, every component takes the developer's content, builders and style;
the preview rule, a signature widens and the old one goes. None is bent.
