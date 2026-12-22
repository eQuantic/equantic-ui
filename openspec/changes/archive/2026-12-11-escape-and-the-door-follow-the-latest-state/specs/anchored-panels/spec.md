## ADDED Requirements

### Requirement: An anchored panel holds Escape only while it is open

An anchored panel with an `onDismiss` SHALL declare Escape as a shortcut only while it is open, on the web as on
Photon. A panel with `motion` stays mounted while closed, for its transitions, and SHALL hold no binding then.

#### Scenario: A closed panel with motion

- **WHEN** an anchored panel with `motion` and an `onDismiss` is closed
- **THEN** its panel and scrim are still lowered, and it holds no Escape binding

#### Scenario: An open panel beside a closed one

- **WHEN** an open anchored panel comes earlier in the tree than a closed panel with `motion`, and Escape is pressed
- **THEN** the open panel's `onDismiss` runs, and the closed panel's does not
