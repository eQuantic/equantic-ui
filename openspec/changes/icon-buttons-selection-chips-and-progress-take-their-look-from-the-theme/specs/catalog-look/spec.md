## ADDED Requirements

### Requirement: The family of buttons, selection and progress writes no look of its own

The census's baseline for the family of `Button`, `IconButton`, `Checkbox`, `RadioGroup`, `Switch`, `Slider`,
`Chip`, `ProgressBar`, `PullToRefresh` and `Skeleton` SHALL hold `kept:` entries alone, each saying why the look is
the component's own or why a member of a record the family shares moves nothing of it. A source test per component
of the family SHALL fail when its `Build` reads a variant's colours or names a kind.

#### Scenario: A look put back in a component

- **WHEN** `Checkbox.Build` paints a checked box with `theme.Colors(Variant.Primary).Base` again
- **THEN** the census fails naming `Checkbox`, the box's fill and the role, and the source test fails naming the
  line

#### Scenario: A rung an icon button has no use for

- **WHEN** the census moves `IconButtonTheme.Controls.Gap.Medium`
- **THEN** no icon button changes, and the baseline's line for it says `kept:` and that an icon button holds one
  glyph and has nothing to space
