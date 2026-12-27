## ADDED Requirements

### Requirement: A slot's spacing is a spacing, resolved in the component's subtree

Every member of a component theme slot that states a spacing (a gap, a padding, an inset, an indent, a margin or a
gutter) SHALL take a spacing value, a step or a literal, and the component SHALL resolve it against the theme of
its own subtree. A default that is a step of the scale today SHALL be that step; a default that is a number off the
scale SHALL stay that number. A slot member that states a spacing as a bare number type SHALL fail the build's test
of the slots.

#### Scenario: A chip's padding follows the grid

- **WHEN** a `Chip` is drawn under the SDK's theme and under a theme on a grid of 6, with no chip slot set
- **THEN** its horizontal padding is 12dp under the first and 18dp under the second, on the web and on Photon

#### Scenario: A slot's literal stays put

- **WHEN** a theme's table slot sets `CellPaddingX = 14` and the table is drawn under a grid of 6
- **THEN** its cells' horizontal padding is 14dp

#### Scenario: A spacing slot member typed as a number is refused

- **WHEN** a slot record declares a member named `…Gap`, `…Padding…`, `…Inset`, `…Indent`, `…Margin`, `…Gutter`,
  `…Spacing` or `…Space` typed `float?`
- **THEN** the slots' test fails, naming the record and the member
