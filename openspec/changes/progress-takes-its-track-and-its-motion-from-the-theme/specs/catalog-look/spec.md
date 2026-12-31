## ADDED Requirements

### Requirement: A progress bar, a pull to refresh and a skeleton write no look of their own

The census's baseline for the family SHALL hold, for `ProgressBar`, `PullToRefresh` and `Skeleton`, `kept:` entries
alone, each saying why the look is the component's own.

#### Scenario: A look put back in a component

- **WHEN** `ProgressBar.Build` paints its indicator with `theme.Colors(Variant).Base` again
- **THEN** the census fails naming `ProgressBar`, the indicator's fill and the role

#### Scenario: A sweep's travel

- **WHEN** the census reads where the sweep starts and ends
- **THEN** the baseline's line for it says `kept:` and that the travel follows from the segment it moves
