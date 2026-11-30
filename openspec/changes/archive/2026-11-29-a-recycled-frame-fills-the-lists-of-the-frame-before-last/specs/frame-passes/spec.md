## ADDED Requirements

### Requirement: A recycled frame fills the region lists of the frame before last

A host that recycles its frames SHALL hand the frame before last to the next frame, which SHALL empty that frame's region lists and fill them rather than allocate its own. The frame input reads until the next one is drawn SHALL keep its lists untouched, and a host that keeps its frames SHALL share no list between two of them.

#### Scenario: Four frames

- **WHEN** a recycling host draws four frames of a page with twelve buttons
- **THEN** the third frame's hit regions are the first frame's list and the fourth's are the second's, never the frame just before, and each holds twelve regions

#### Scenario: A press many frames in

- **WHEN** a recycling host draws thirty frames, each after a press on one of six buttons
- **THEN** each press runs the button it landed on, five on each

#### Scenario: A pressed frame

- **WHEN** the perf harness reads a steady frame after a press on the stateful dashboard
- **THEN** it allocates under 31 KiB, and a frame that rebuilds every card does not
