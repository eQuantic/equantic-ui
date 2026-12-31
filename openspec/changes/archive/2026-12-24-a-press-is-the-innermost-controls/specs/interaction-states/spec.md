## MODIFIED Requirements

### Requirement: A control's press shows on every box inside it

While a `Pressable` is pressed, every box inside it that declares a `Pressed` diff SHALL apply it, on
the web and on Photon, with every member applying as a hover's do and the lists it shares with the
base composed as a hover's are, up to a control nested in it: the boxes of a nested control SHALL
apply their `Pressed` diff only while that control is the one pressed, and a pressed nested control, a
pressable, a link, a field or an input shape of a drawing, SHALL leave the control around it unpressed. So
SHALL a press that a surface of code or of cells, or a panel or an overlay open inside the control, keeps
from it. A disabled control SHALL show no press.

#### Scenario: A button that presses in

- **WHEN** a `Pressable` over a box with `Pressed = new StyleDiff { Transform = Transform2D.Scale(0.985f) }`
  is pressed with the pointer
- **THEN** the web writes `transform: scale(0.985)` under the pressed family's selector for the box's
  class, and Photon draws the box scaled to 0.985 about its centre

#### Scenario: A simulated press

- **WHEN** the same control is drawn inside `Simulated(SimulatedState.Pressed, …)`
- **THEN** both targets draw the box pressed with nothing held

#### Scenario: A disabled control, pictured or inside a pressed control

- **WHEN** a disabled `Pressable` whose box declares a `Pressed` diff is drawn inside
  `Simulated(SimulatedState.Pressed, …)`, or inside an enabled `Pressable` that is pressed
- **THEN** neither target draws the box pressed, and the web writes it no press rule

#### Scenario: A row pressed around a control

- **WHEN** a pressable row holds a pressable control, each of their boxes declaring a `Pressed` fill,
  and the row is pressed outside the control
- **THEN** both targets draw the row's box pressed and the control's box unpressed, the web through a
  pressed family that leaves out a box under a control that is not active

#### Scenario: A control pressed inside a row

- **WHEN** the control in that row is pressed
- **THEN** both targets draw the control's box pressed and the row's box unpressed, the web through a
  pressed family that selects the active control holding no active control

#### Scenario: A picture of a row around a control

- **WHEN** that row, with a text beside the control, is drawn inside
  `Simulated(SimulatedState.Pressed | SimulatedState.Focused, …)`
- **THEN** both targets picture the row pressed and focused, ring included, and the control in it
  neither pressed nor focused, keeping its real press and focus rules on the web

#### Scenario: A link or a field pressed inside a row

- **WHEN** a pressable row whose box declares a `Pressed` fill holds a link or a field, and that one is pressed
- **THEN** neither target draws the row's box pressed

#### Scenario: A code editor or an open panel pressed inside a row

- **WHEN** the same row holds a code editor, or a panel that is open, and a pointer goes down on it
- **THEN** neither target draws the row's box pressed while it is down
