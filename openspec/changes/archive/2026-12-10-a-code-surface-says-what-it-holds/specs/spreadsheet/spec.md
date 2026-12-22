## ADDED Requirements

### Requirement: A Go To that names nothing says so

When Enter in the name box names nothing in the grid, the name box SHALL be invalid and SHALL show, under
itself and over what is below it, a message saying the reference is not valid, in the page's culture
(`Reference isn't valid` in English, `A referência não é válida` in Portuguese, `La referencia no es válida`
in Spanish). The name box SHALL be described by the same words, and they SHALL be announced once, politely,
on every target. The name box SHALL stop being invalid, and the message SHALL go, when its text changes, on
Escape, and when Enter goes to a reference.

#### Scenario: A name that names nothing, in Portuguese

- **WHEN** the page's culture is pt-BR, `B0` is typed into the name box and Enter is pressed
- **THEN** the selection is as it was, the name box still holds `B0`, is invalid, is described by `A
  referência não é válida`, the message is drawn under it, and it is announced once

#### Scenario: Typing again

- **WHEN** the name box is invalid after `B0` and `7` is typed
- **THEN** the name box is not invalid, has no description, and no message is drawn

#### Scenario: Escape

- **WHEN** the name box is invalid after `B0` and Escape is pressed
- **THEN** the name box shows the active cell's address, is not invalid, and no message is drawn
