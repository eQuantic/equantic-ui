## MODIFIED Requirements

### Requirement: A factory reaches every knob its type takes at construction

Every init-only property a factory's type declares, its own bases included and the knobs every node carries left
out, SHALL be reachable through the factory: as a constructor parameter the factory mirrors, or as an optional tail
parameter named like the property. A screen SHALL never need an object initializer to set a knob of a type that has a
factory. The knobs no factory reached when this requirement arrived SHALL be listed in a baseline that may only
shrink, each with its reason, and a knob not on it SHALL fail the factory contract's test.

#### Scenario: A focus-scoped shortcut

- **WHEN** a screen wants a chord that answers only while the focus is inside its subtree, and live only while a panel
  is open
- **THEN** it writes `Shortcut(child, chord, onPressed, focusScoped: true, enabled: open)`, and an initializer that sets
  `FocusScoped` or `Enabled` does not compile

#### Scenario: A new knob no factory reaches

- **WHEN** a type with a factory gains an init-only property and no parameter of its factory carries it
- **THEN** the factory contract's test fails naming it, and regenerating the baseline does not add it

#### Scenario: A knob the drain reaches

- **WHEN** a factory gains a parameter for a knob the baseline lists
- **THEN** the test fails until the baseline is regenerated, which removes that knob's line

#### Scenario: A text, an image and a status component

- **WHEN** a screen sets a paragraph in italic, frames a portrait at a focal point, or shows a dot badge or an empty
  state with its actions
- **THEN** it writes `Text(content, italic: true)`, `Image(src, w, h, focalPoint: new Point(0.3f, 0.7f))`,
  `Badge(dot: true)` and `EmptyState(icon, title, action: retry)`, and so for every knob of `Text`, `Image`, `Avatar`,
  `Badge`, `EmptyState`, `Markdown` and `PageIndicator`, and an initializer that sets one does not compile
