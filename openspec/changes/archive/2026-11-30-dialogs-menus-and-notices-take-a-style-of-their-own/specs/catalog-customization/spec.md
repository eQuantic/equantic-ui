## ADDED Requirements

### Requirement: Dialogs, menus and notices take their family's style

`Avatar`, `Badge`, `EmptyState`, `Banner`, `Toast`, `CookieConsent`, `Dialog`, `BottomSheet`, `Drawer`, `Menu`,
`ContextMenu`, `Popover` and `Tooltip` SHALL each take a constructor parameter `style` and a property `Style` of
their family's slot record (`BadgeTheme` for the first three, `NoticeTheme` for the next three, `ModalTheme` for
the three surfaces, `MenuTheme` for the last four), and their factories SHALL mirror it. Each SHALL resolve its
slot as the record's `Merge` of the theme's slot under its own `Style`, on the web, in the browser's twin and on
Photon alike: a member the instance names wins, and a member it leaves null is the slot's. A `Menu` or a
`ContextMenu` retained across its parent's builds SHALL adopt the style its parent hands it.

#### Scenario: The instance's member wins over the slot's

- **WHEN** a theme's `Modal` slot names a dialog of at most 301 and a `Dialog` is built with
  `style: new ModalTheme { DialogMaxWidth = 333 }`
- **THEN** the dialog's card is 333 wide on the web and on Photon, and nothing of it is 301

#### Scenario: A member the instance leaves null is the slot's

- **WHEN** a theme's `Badge` slot names an empty state's glyph of 31 and an `EmptyState` is built with a style that
  names only its well, 79
- **THEN** the empty state draws a well of 79 and a glyph of 31

#### Scenario: An open menu's panel takes the menu's own width

- **WHEN** a theme's `Menu` slot names a minimum width of 211 and a `Menu`, or a `ContextMenu`, built with
  `style: new MenuTheme { MenuMinWidth = 233 }` is opened
- **THEN** its panel is 233 wide

#### Scenario: A retained menu adopts a new style

- **WHEN** an open menu, kept across its parent's rebuild, is handed a configuration whose style names a minimum
  width of 233 where the slot names 211
- **THEN** its panel is 233 wide after the rebuild

### Requirement: A menu's items take a builder

`Menu` and `ContextMenu` SHALL take `itemBuilder`, a `Func<int, VisualNode>` over an item's index, which draws what
the item shows in place of its glyph and its label. The menu SHALL keep the row: its height, the keyboard's
highlight, the press and the menu item's role, and each item's `Label` as that item's accessible name. A content
that names no colour SHALL take the item's colour, the destructive one for a destructive item and the primary
text otherwise. With no builder, the menu SHALL draw each item's glyph and label, as before.

#### Scenario: The builder draws, the label stays the item's name

- **WHEN** a menu of the items "Rename" and "Delete", built with `itemBuilder: i => new Text(shown[i])`, is opened
- **THEN** the drawn texts are the builder's and not the labels, and the menu items a reader meets are named
  "Rename" and "Delete", on the web, in the browser and on Photon

#### Scenario: The content takes the item's colour

- **WHEN** the item the builder draws is destructive
- **THEN** the builder's text, which names no colour, is drawn in the theme's destructive colour, and an ordinary
  item's is not
