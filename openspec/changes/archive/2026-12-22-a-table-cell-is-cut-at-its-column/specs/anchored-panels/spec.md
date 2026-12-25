## ADDED Requirements

### Requirement: A box that cuts its content cuts no panel opened inside it

A panel opened inside a box with `Clip` SHALL be drawn whole, at the place its placement gives it against its anchor, on the web as on Photon: a menu, a listbox, a calendar and a tooltip alike. On the web that has two limits (#2806): where that box, or one between it and the panel, has a transform, a blur or a backdrop blur, the panel is still cut, since a browser places and cuts a fixed box inside the nearest box with one of them, and a box with an `Elevation` that comes after the anchor's in its container is drawn over the part of the panel that reaches it. The panel SHALL follow its anchor whatever moves it, a scroll or a change of the page's layout that renders nothing, SHALL be placed again when it changes size by itself, one that was whole in the box included, and when a render changes what a tooltip says while it shows, SHALL rest at the same place when it opens with a motion, SHALL keep how far it was scrolled when the page renders again, SHALL be cut with its anchor when a scroller hides the anchor, by a scroll or by getting shorter, a scroller outside the dialog the panel is in not being one, and SHALL be as wide as its anchor where `MatchAnchorWidth` says so. On the web, where what such a panel holds past the window's bottom edge nothing scrolls to, one placed under its anchor that would end past `ViewportInset` above that edge SHALL stand above the anchor, at the same distance from it, where it fits there, and otherwise it SHALL come up to end at that inset, or where its anchor ends when that is lower, and SHALL be no taller than the window less that inset at both ends, scrolling inside. A panel that no such box cuts SHALL keep the place the stylesheet gives it, with nothing written on it. A closed panel that stays mounted SHALL stay in its box, and inside the viewport's edges as an open one does. A scroller that holds a panel's anchor with no box that cuts between them SHALL cut the panel as it cuts the rest of its content, and a `TableView` is a scroller here, its pinned rows and columns standing over a panel whose anchor goes under them.

#### Scenario: A list opened in the last row of a table

- **WHEN** a `Select` in a `DataTable`'s cell is opened in the last row
- **THEN** its list is drawn whole under its field, as wide as the field, past the cell and past the table's bottom edge

#### Scenario: The view around the table scrolls

- **WHEN** that list is open and the view the table stands in scrolls by 20
- **THEN** the list stands under its field still, and scrolled until the field leaves the view, the list leaves it too

#### Scenario: The page moves the table

- **WHEN** that list is open and something above the table grows by 37, with no scroll and no render
- **THEN** the list stands under its field still

#### Scenario: A list opened near the bottom of the window

- **WHEN** the field of that list ends 40 above the window's bottom edge
- **THEN** the list is drawn whole above its field, 4 from it
- **AND WHEN** the field stands near the top of the window as well, with no room above it
- **THEN** the list is drawn whole, and ends 8 above the window's bottom edge

#### Scenario: A list in a table of a dialog

- **WHEN** a row of a scroller 200 wide shows a layer over the page, and a `Select` in a table of that layer, which stands outside the scroller, is opened
- **THEN** the list is drawn whole at its field

#### Scenario: A tooltip that grows

- **WHEN** a tooltip shown in a cell, whose end is at its anchor's end, gets wider with no render
- **THEN** its end is at its anchor's end still

#### Scenario: A tooltip with no room under its control

- **WHEN** a `Tooltip` placed under a control in a cell is shown, and the window ends 20 under the control
- **THEN** what it says stands 4 above the control

#### Scenario: Two tooltips the keyboard shows at once

- **WHEN** a `Tooltip` holds another over a button in a cell, and the keyboard reaches the button
- **THEN** both are drawn whole, and so are they when Escape hides them with the pointer on the button and the keyboard leaves it

#### Scenario: A tooltip under Reduce Motion

- **WHEN** a person who asked for less motion, for whom nothing fades, rests the pointer on a tooltip's control in a cell
- **THEN** the tooltip is drawn whole

#### Scenario: A tooltip that says more while it shows

- **WHEN** a tooltip near the window's end shows "Copy", and the press it is on renders a sentence longer than the room left
- **THEN** it ends `ViewportInset` inside the window, with the pointer still on its control

#### Scenario: A panel that glides open

- **WHEN** an `Anchored` with a `Motion` opens in a cell, and the window ends 40 under its anchor
- **THEN** once its motion is over the panel stands above its anchor, at its gap from it

#### Scenario: A panel that grows past the box

- **WHEN** a panel is whole inside a box with `Clip`, and grows past the box's edge with no render
- **THEN** it is drawn whole at its anchor

#### Scenario: A list in a table view

- **WHEN** a `Select` in a `TableView`'s cell with `Clip` is opened, and the view scrolls until the field is under its pinned header
- **THEN** the list is under the header too
- **AND** in every frame of a wheel's glide on the way the list stands at its field

#### Scenario: A panel opened in a table view that was scrolled across

- **WHEN** a `TableView` was scrolled across with nothing built again, and the pass that opens an `Anchored` in it writes its cells at the new offset
- **THEN** the panel is placed by where its anchor stands once the view has moved its cells, inside the window

#### Scenario: A list no box cuts

- **WHEN** a `Select` outside any box with `Clip` is opened
- **THEN** its panel has no inline style, and stands where the stylesheet puts it
