## MODIFIED Requirements

### Requirement: Every layout-transparent wrapper passes its child's fill through

Every reader that decides whether a node fills (`Fills` on the web, its TypeScript twin and `FillsOf` on Photon) SHALL look through every wrapper `IsLayoutTransparent` names, and through no other.
On the web the reader SHALL answer for every node that states a width of its own, a `Canvas`, a `WebFrame` and a `Grid` among them.
Around one of those three it SHALL pass the width on and not the height, so that a line still stretches the control to its own.

#### Scenario: Every wrapper the vocabulary declares

- **WHEN** each layout-transparent wrapper, around a box that fills its height, is positioned at `top: 30` in a stack 90dp tall
- **THEN** Photon measures it 60dp tall

#### Scenario: The browser's list

- **WHEN** the vocabulary declares a layout-transparent wrapper
- **THEN** the TypeScript `fills` has a case for its node kind, or a test fails naming it

#### Scenario: A control around a canvas

- **WHEN** a `Pressable` holds a `Canvas` that states no width, on the web
- **THEN** the control is as wide as the place it stands in, as on Photon

#### Scenario: A control around a canvas, in a line that stretches it

- **WHEN** a `Row` 400 wide that stretches its children and states no height holds a box 50 by 200 and a `Pressable` around a `Canvas`
- **THEN** the control is 350 by 200, on the web and on Photon

#### Scenario: A node that states a width

- **WHEN** the vocabulary declares a node with a `Width` of its own
- **THEN** a test fails until a control around one that fills is as wide as the place it stands in
