## ADDED Requirements

### Requirement: Lists take the developer's content as nodes

`ListItem` SHALL take its `title` and `subtitle` as nodes, `AccordionItem` its `Title`, `SwipeableRow` its
`actionTitle` (in place of `actionLabel`) and `ListDetail` its `Title` and `ListTitle`, and the factories that mirror
their constructors SHALL take them too. Each component SHALL state the look it hands that content on the box around
it, so a string or a `Text` that names no look SHALL be drawn as it was drawn when the content was a string, and a
node of the developer's own SHALL keep its own look.

#### Scenario: A row's title that is a node of the developer's own

- **WHEN** a `ListItem` is given `title: Row(children: [Text("Inbox"), Badge(3)])`
- **THEN** the row draws the text and the badge where its title was, on the web and on Photon

#### Scenario: A string draws as it did

- **WHEN** a `ListItem`, an `AccordionItem` and a `SwipeableRow` are given strings
- **THEN** their title, subtitle, header and action are drawn in the type, the colour and the number of lines they
  were drawn in when those were strings, on Photon and on the web

### Requirement: A list's controls are named by their content

A pressable `ListItem`, an `Accordion`'s header and a `SwipeableRow`'s revealed action SHALL state no `Label`, and SHALL
be named on both targets by the words of their content. A pressable row SHALL be read by its title's and its
subtitle's words, in that order.

#### Scenario: A row whose title is a component

- **WHEN** a pressable `ListItem`'s title is an app's own component that draws the words "Inbox", and its subtitle is
  "3 new"
- **THEN** a screen reader on the row hears "Inbox 3 new", on the web and on Photon

#### Scenario: An accordion header and a revealed action

- **WHEN** an `Accordion`'s item is titled by a component drawing "Shipping", and a `SwipeableRow`'s `actionTitle` is
  "Archive"
- **THEN** the header is named "Shipping" and the action "Archive", on the web and on Photon
