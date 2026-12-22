## ADDED Requirements

### Requirement: A pictured focus rings the control a focus reaches

A focus pictured by `Simulated(SimulatedState.Focused, …)` SHALL ring the control a real focus lands on. For a pressable whose content is one control, and which lends itself to it, that is the control. For every other pressable it is the pressable itself, one that holds a control among other things included. The server and the browser SHALL write the same tree.

#### Scenario: A menu around the button that opens it

- **WHEN** a `Menu` around an `IconButton` is drawn inside `Simulated(SimulatedState.Focused, …)`
- **THEN** the ring is the button's, on the web and on Photon, and the element around it has none

#### Scenario: A pressable row that holds a button

- **WHEN** a pressable row of a text and a button is drawn inside the same picture
- **THEN** the ring is the row's
