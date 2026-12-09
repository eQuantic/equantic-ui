## ADDED Requirements

### Requirement: A pinned header is above the content it pins over

A pinned header SHALL be painted above its parent's other children, and SHALL take the presses on it over the
content scrolled under it, on Photon as on the web, where it is sticky on a plane above the content. A floating
header SHALL be a band above a pinned one. Its focus stops and its shortcuts SHALL keep their place in the document:
Tab SHALL reach the header where it stands among its siblings, and of two bindings of one chord the later in the
document SHALL answer.

#### Scenario: Rows scrolled under a header

- **WHEN** a list scrolls 100 under a 40-tall pinned header, so that a row lies under it
- **THEN** the header is what is drawn at its point and a press there is the header's, and below it the row is pressed

#### Scenario: Tab and a chord

- **WHEN** the header holds a control and binds Escape, and a row after it binds Escape too
- **THEN** Tab reaches the header before the rows, and Escape is the row's

#### Scenario: A floating header over a pinned one

- **WHEN** a floating header and a pinned one lie at one place, the floating one first among its siblings
- **THEN** the floating one is drawn on top and takes the press
