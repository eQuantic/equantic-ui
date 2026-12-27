## ADDED Requirements

### Requirement: A collapse's blend takes a curve

A box that states `BoxStyle.CollapseCurve` SHALL blend each member of its `Collapsed` diff at the curve's value of
the collapse's fraction, and a box that states none SHALL blend in proportion to the fraction, as before. At a fraction
of 0 the box SHALL be drawn at rest and at 1 at the diff's values, whatever the curve, in the server's first paint as
after it.

#### Scenario: A title that appears late

- **WHEN** a box with an opacity of 0, `Collapsed = new StyleDiff { Opacity = 1 }` and a curve of (0.8, 0, 0.8, 0.15)
  stands in a header that has collapsed by half
- **THEN** its opacity is the curve's value at one half, well under one half, on the web and on Photon

#### Scenario: No curve

- **WHEN** the same box states no curve
- **THEN** its opacity is one half

### Requirement: A bar that cross-fades its titles is one heading

A `SliverAppBar` drawn under `TitleCollapse.Crossfade` SHALL draw its title twice, in its toolbar and in its expanded
space, and SHALL be ONE heading at every fraction of its collapse: the toolbar's title, at the level the bar states.
The expanded title SHALL be out of the accessibility tree.

#### Scenario: Expanded

- **WHEN** a large bar titled "Inbox" is drawn expanded under `MaterialTheme`
- **THEN** the expanded title is drawn, the toolbar's title is clear, and the accessibility tree holds one heading of
  level 1 named "Inbox", on the web and on Photon

#### Scenario: Collapsed

- **WHEN** the same bar has collapsed
- **THEN** the toolbar's title is drawn, and the accessibility tree holds the same one heading
