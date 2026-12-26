## ADDED Requirements

### Requirement: A link takes the pointer wherever it stands

A `Link`, and a run of text whose destination is written, SHALL take the pointer on their own element, whatever is
around them: a row, a column or a box that paints nothing takes none, and what is inside it inherits that. A run that
links nowhere, or whose destination no `href` carries, SHALL take none of its own.

#### Scenario: A sentence in a column

- **WHEN** a `Column` with no background holds a `Text` one of whose runs links to `/terms`, and the reader clicks it
- **THEN** `/terms` opens, on the page the server drew and after hydration alike

### Requirement: On Photon, a release follows the link its press began on

On Photon a release SHALL follow a link only when the press began on that same link, with no control inside it taking the
press, and is on it still. A press that left the link and came back SHALL follow it. A press that began elsewhere, on
another link included, SHALL follow none.

#### Scenario: From one link to another

- **WHEN** a press goes down on a link to `/orders` and lifts on a link to `/invoices`
- **THEN** neither is followed, as in a browser

#### Scenario: There and back

- **WHEN** a press goes down on a link, leaves it and lifts on it again
- **THEN** the link is followed
