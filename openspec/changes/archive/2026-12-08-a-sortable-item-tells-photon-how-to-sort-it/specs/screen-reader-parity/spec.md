## ADDED Requirements

### Requirement: A stop's description is heard after its name on every shell

A shell with an accessibility bridge SHALL hand a `SemanticNode`'s `Description` to its platform, so a screen reader
reads it after the node's name and state, as a browser reads `aria-describedby`: macOS as the element's
`accessibilityHelp`, iOS as its `accessibilityHint`, and Android as a text field's hint text, after the label the hint
already carries, and as any other node's tooltip text from API 28. A node nothing describes SHALL carry none, and an
element whose node is no longer described SHALL lose what it carried.

#### Scenario: AppKit hears the description

- **WHEN** the semantics tree holds a button named `Card` described as "Press Space to pick it up."
- **THEN** its AppKit element answers `accessibilityHelp` with "Press Space to pick it up."

#### Scenario: A description that goes is taken away

- **WHEN** the same node is read again with no description
- **THEN** the same AppKit element answers `accessibilityHelp` with nothing
