## ADDED Requirements

### Requirement: An icon button and a chip write no look of their own

`IconButton.Build` and `Chip.Build` SHALL read no variant's colours and no colour of the theme, and decide no part of a
look by their kind: the census's lines for the two SHALL be `kept:` ones, each saying why a member of a record the
family shares moves nothing of it.

#### Scenario: A look put back in a component

- **WHEN** `Chip.Build` paints a selected chip with `theme.Colors(Variant.Primary).Subtle` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

#### Scenario: A rung an icon button has no use for

- **WHEN** the census moves `IconButtonTheme.Controls.Gap.Medium`
- **THEN** no icon button changes, and the baseline's line for it says `kept:` and that an icon button holds one glyph
