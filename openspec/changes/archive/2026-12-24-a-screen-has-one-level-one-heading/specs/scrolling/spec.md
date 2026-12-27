## MODIFIED Requirements

### Requirement: The app bar's title is one heading

A `SliverAppBar`'s title SHALL be one heading at every stage of the collapse, on both targets, of the level its
`headingLevel` says: 1 by default, the screen's own, and 2 to 6 for a bar over a part of the screen, any other number
refused by the constructor. The reading order SHALL be the bar, then each section's header before its rows.

#### Scenario: Collapsed and expanded

- **WHEN** the field guide's bar is read at rest and collapsed, on the web and on Photon
- **THEN** each reading finds one level-1 heading, the title, and the first section's header before its first row

#### Scenario: A bar over a part of the screen

- **WHEN** a pinned `SliverAppBar("Field guide", …, headingLevel: 2)` is read at rest and collapsed
- **THEN** each reading finds one heading of the bar, "Field guide", at level 2
