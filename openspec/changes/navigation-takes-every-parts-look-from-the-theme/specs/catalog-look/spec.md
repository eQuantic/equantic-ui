## ADDED Requirements

### Requirement: The navigation components write no look of their own

`Tabs.Build`, `BottomNavigation.Build`, `NavigationRail.Build`, `AppBar.Build`, `SliverAppBar.Build`,
`NavigationToolbar`, `Breadcrumb.Build`, `Pagination.Build` and `PageIndicator.Build` SHALL read no variant's colours
and no colour of the theme: each part's look is its slot's. The census's lines for the family SHALL be `kept:` ones,
each saying why the look is the component's own, and the census SHALL draw the cells in which every member of the
family's records is read.

#### Scenario: A look put back in a component

- **WHEN** `Tabs.Build` paints the selected tab's indicator with `theme.Colors(Variant.Primary).Base` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

#### Scenario: A member the census did not reach

- **WHEN** the census is run after the page indicator's readout became a part
- **THEN** it draws a page indicator past its eight dots, and no line of the family says "in no cell the census draws"
