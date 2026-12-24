## ADDED Requirements

### Requirement: A panel with a motion gives its autofocus the focus each time it opens

An anchored panel with a `motion` stays mounted while it is closed. Closed, its controls and its scrim SHALL be no stops of
the keyboard's, and an `autofocus` in it SHALL ask for nothing. As it opens it SHALL be visible at once, and the `autofocus`
in it SHALL take the focus, every time it opens, on the web as on Photon.

#### Scenario: A panel opened twice

- **WHEN** an anchored panel with a motion, whose field has `autofocus` while the panel is open, is opened, closed and
  opened again by the keyboard
- **THEN** the field has the focus both times, and what is typed goes into it

#### Scenario: A panel that has not opened yet

- **WHEN** a page is drawn with such a panel closed
- **THEN** the panel's field does not have the focus

### Requirement: A panel's id is its place in the tree

The id an anchored panel with a role is named by SHALL be its place in the tree, the same in the server's page and in the
browser's, so a panel the page holds closed is taken over with no difference, and two panels of the same words have two ids. The place SHALL include which of the page's
trees the panel stands in, so two bridges of a page that hold a panel at the same place have two ids.

#### Scenario: A closed panel in the server's page

- **WHEN** the server draws a page that keeps a closed panel with a role and a motion, and the browser takes it over
- **THEN** the panel has the id the server wrote

#### Scenario: A panel in each of two bridges

- **WHEN** a page written as markup holds two bridges, each with a panel at its root
- **THEN** the two panels have two ids, the same two on the server and in the browser
