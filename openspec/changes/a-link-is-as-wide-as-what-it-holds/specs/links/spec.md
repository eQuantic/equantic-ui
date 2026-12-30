## ADDED Requirements

### Requirement: A link is as wide as what it holds

A `Link` SHALL be as wide as what it holds and no wider than its room, on both targets, and SHALL take the pointer over that
alone, wherever what holds it gives it no width. Where a stretching column, a share of a line or a scroller its content fills
holds it, itself or through a component, an adaptive node or a wrapper that is laid out as what it holds, the link SHALL take the
width it is given, unless what it holds states its own. On the web a grid and a table's cell give it theirs too. A link around what
fills the width SHALL fill it, up to the greatest width of what it holds.

#### Scenario: A link in a box

- **WHEN** a box 240 wide holds a link around a drawing 60 wide
- **THEN** the link is 60 wide, and a press at 62 follows nothing

#### Scenario: A link in a column

- **WHEN** a column 240 wide that stretches its items holds a link around a row of a drawing 60 wide, or a wrapper around that link
- **THEN** the link is 240 wide

#### Scenario: A link in a column around a size of its own

- **WHEN** the column's link holds a box that states a width of 60
- **THEN** the link is 60 wide

#### Scenario: A line longer than the room

- **WHEN** the box of 240 holds a link around one line of text longer than that
- **THEN** the link is no wider than the box, and the line ends in its ellipsis

#### Scenario: A component that fills

- **WHEN** the box of 240 holds a link around a component that builds a box filling the width
- **THEN** the link is 240 wide
