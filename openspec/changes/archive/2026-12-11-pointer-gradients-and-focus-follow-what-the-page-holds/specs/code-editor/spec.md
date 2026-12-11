## ADDED Requirements

### Requirement: A finger's press reaches a code surface once

A code surface SHALL hand its model one press for a touch or a pen, read from the `pointerdown`, across the render that
press causes. The compatibility `mousedown` the browser sends after the touch ends SHALL press nothing. A mouse's press
SHALL be read from its `mousedown`, which carries the click count, after a finger's as before it.

#### Scenario: A finger's press and the render it causes

- **WHEN** a finger presses the code, the surface renders again, and the browser then sends its compatibility `mousedown`
- **THEN** the model has heard one press

#### Scenario: A mouse after a finger

- **WHEN** a finger has pressed the code, and a mouse then presses it
- **THEN** the mouse's press is read from its `mousedown`, with its click count

### Requirement: A release over what is drawn on the code is not the code's

A release over a note, the completion list or a pressable drawn inside a code surface SHALL reach neither the model nor
the pointer at rest, as the press there does not. The surface SHALL still release a capture it took, and a drag that began
on the code SHALL end where it is released, whatever is drawn there.

#### Scenario: A release over the list

- **WHEN** a press and its release land on the completion list
- **THEN** the model hears no release, and the pointer rests on nothing of the code

#### Scenario: A drag from the code to the list

- **WHEN** a drag begins on the code and is released over the list
- **THEN** the model hears its press and its release
