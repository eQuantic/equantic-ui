# scrolling

## ADDED Requirements

### Requirement: A pinned node is as tall as its content

A `Pinned` in flow SHALL be as tall as its child, whatever holds it, on every target: a `Flexible`'s slot, a row that
stretches its children, a column. It travels inside what holds it, so one stretched to that height would have nowhere to
go. It SHALL fill the width it is given, as any other child does.

#### Scenario: A rail in a share of a stretched row

- **WHEN** a row 160 tall that stretches its children holds `Flexible(Pinned(a rail 24 tall by its content))`
- **THEN** the rail is 24 tall and as wide as the share, and stays pinned while the row scrolls past, on the web and on
  Photon

#### Scenario: A rail that is the row's own child

- **WHEN** the row holds the `Pinned` itself, with no share
- **THEN** the rail is 24 tall
