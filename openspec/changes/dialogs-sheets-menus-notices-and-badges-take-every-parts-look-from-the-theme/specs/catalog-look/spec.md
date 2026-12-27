## ADDED Requirements

### Requirement: The dialogs, sheets, menus, notices and badges write no look of their own

`Dialog.Build`, `BottomSheet.Build`, `Drawer.Build`, `Popover.Build`, `Menu.Build`, `MenuPanel`, `ContextMenu.Build`,
`Tooltip.Build`, `Toast.Build`, `Banner.Build`, `CookieConsent.Build`, `Badge.Build`, `Avatar.Build` and
`EmptyState.Build` SHALL read no variant's colours and no colour of the theme: each part's look is its slot's. The
census's lines for the family SHALL be `kept:` ones, each saying why the look is the component's own, and the census
SHALL draw the cells in which every member of the family's records is read.

#### Scenario: A look put back in a component

- **WHEN** `Dialog.Build` paints its scrim with `theme.Scrim` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

#### Scenario: A member the census did not reach

- **WHEN** the census is run after the consent card's four members became its container's
- **THEN** it draws the card, and no line of the family says "in no cell the census draws"
