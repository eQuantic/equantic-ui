## ADDED Requirements

### Requirement: A panel with a motion gives its autofocus the focus each time it opens

An anchored panel with a `motion` stays mounted while it is closed. Closed, its controls and its scrim SHALL be no stops of
the keyboard's, and an `autofocus` in it SHALL ask for nothing. As it opens it SHALL be visible at once, and the `autofocus`
in it SHALL take the focus, every time it opens, on the web as on Photon.

#### Scenario: A panel opened twice

- **WHEN** an anchored panel with a motion, whose field stands in a `Focus(autofocus: true)`, is opened, closed and opened
  again by the keyboard
- **THEN** the field has the focus both times, and what is typed goes into it

#### Scenario: A panel that has not opened yet

- **WHEN** a page is drawn with such a panel closed
- **THEN** the panel's field does not have the focus
