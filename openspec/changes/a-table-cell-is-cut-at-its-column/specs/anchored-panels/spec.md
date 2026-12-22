## ADDED Requirements

### Requirement: A box that cuts its content cuts no panel opened inside it

A panel opened inside a box with `Clip` SHALL be drawn whole, at the place its placement gives it against its anchor, on the web as on Photon: a menu, a listbox, a calendar and a tooltip alike. It SHALL follow its anchor when a scroller moves it, SHALL be cut with its anchor when a scroller hides the anchor, and SHALL be as wide as its anchor where `MatchAnchorWidth` says so. A panel that no such box cuts SHALL keep the place the stylesheet gives it, with nothing written on it. A scroller that holds a panel's anchor with no box that cuts between them SHALL cut the panel as it cuts the rest of its content.

#### Scenario: A list opened in the last row of a table

- **WHEN** a `Select` in a `DataTable`'s cell is opened in the last row
- **THEN** its list is drawn whole under its field, as wide as the field, past the cell and past the table's bottom edge

#### Scenario: The view around the table scrolls

- **WHEN** that list is open and the view the table stands in scrolls by 20
- **THEN** the list stands under its field still, and scrolled until the field leaves the view, the list leaves it too

#### Scenario: A list no box cuts

- **WHEN** a `Select` outside any box with `Clip` is opened
- **THEN** its panel has no inline style, and stands where the stylesheet puts it
