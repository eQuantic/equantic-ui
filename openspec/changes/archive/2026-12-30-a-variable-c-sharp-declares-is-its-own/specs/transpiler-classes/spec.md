## ADDED Requirements

### Requirement: An event a type overrides starts before its base's constructor runs

The store of a field-like event a class, a record or a component overrides SHALL start, with its first value where it has one, before the
constructor of its base runs, as a field's does, so a handler that constructor adds SHALL stay in it.

#### Scenario: A handler a base's constructor adds

- **WHEN** `Bell`'s constructor runs `Rang += () => Heard++;` over a virtual event, `Loud : Bell` overrides the event and raises it, and
  `var l = new Loud(); l.Ring(); return l.Heard;` runs
- **THEN** it answers 1, as in .NET
