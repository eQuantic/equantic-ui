## ADDED Requirements

### Requirement: An open layer costs a frame what it adds

What the host says of the person's input for a frame (the press it holds, the focus, the pointer, the field under edit with its caret, its selection and its composition, the density and the window) SHALL be held once for the frame and read by every layer of it. A layer SHALL hold of its own only what its walk pushes and restores, so nothing one layer leaves there reaches the next.

#### Scenario: Eight more layers

- **WHEN** the perf harness reads a steady frame of the dense scene with 24 layers open, and one with 32
- **THEN** each of the eight adds less than 352 bytes, and one that carries its own copy of the frame's input does not

#### Scenario: The input on one of three buttons

- **WHEN** a page and two layers over it each hold a button, and the pointer, a press and then the focus are on one of them
- **THEN** that button alone is drawn hovered, pressed and then focused, whichever of the three it is
