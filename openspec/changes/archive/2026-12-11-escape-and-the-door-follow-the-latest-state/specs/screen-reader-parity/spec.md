## ADDED Requirements

### Requirement: Only the latest render's reading reaches a surface's door

After a render of a code or sheet surface, the surface's assistive door SHALL be handed that render's text and caret,
and a read scheduled by an earlier render of the same surface and door SHALL write nothing once a later render has
scheduled its own.

#### Scenario: Two renders within 48 ms

- **WHEN** a surface renders twice within 48 ms, as on consecutive keystrokes
- **THEN** at every step until both renders' reads have run, the door holds either the earlier reading or the later
  one, never the earlier after the later, and it ends with the later render's text and caret
