## ADDED Requirements

### Requirement: A press on Windows ends whatever takes the mouse from it

The Windows shell SHALL end a press whose mouse capture something else takes before the button is released, or whose
mode the system cancels, by telling the host a cancel, so that the listeners, the pressed control, the drag and the
recognizers following it hear it end, as a touch the platform takes away ends on iOS and Android. A release in the
window SHALL end its press with an up and never with a cancel, though giving up the capture itself tells the window the
capture changed.

#### Scenario: Another window takes the capture mid-press

- **WHEN** the left button goes down over a listener, and another window takes the mouse capture before it is released
- **THEN** the listener hears the down, then a cancel

#### Scenario: The system cancels the mode

- **WHEN** the left button goes down over a listener, and the window is sent `WM_CANCELMODE` before it is released
- **THEN** the listener hears the down, then a cancel

#### Scenario: A release in the window

- **WHEN** the left button goes down over a listener and is released in the window
- **THEN** the listener hears the down, then an up, and no cancel
