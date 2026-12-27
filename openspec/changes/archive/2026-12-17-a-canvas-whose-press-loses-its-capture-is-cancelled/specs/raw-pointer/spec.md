## MODIFIED Requirements

### Requirement: A canvas hears a press that ends without its up as a cancel

A `Canvas` SHALL take an `OnPointerCancel` handler, as Flutter's `Listener` takes `onPointerCancel`, and SHALL call it
once, in place of the up, whenever a press the canvas took ends without one: on Photon when a shell cancels the press,
which is how both desktop shells report a capture another window took, or when another press goes down while it is
followed; on the web when the browser fires `pointercancel`, a touch it turned into a scroll among them, or when the
press loses the pointer's capture before its up, to another capture or to the canvas's element leaving the page, or
when the same pointer goes down again while the press is followed (#2515). The canvas SHALL never hear an up for a
press it was told was cancelled, nor for a press it did not take, nor a cancel for a press that had its up, for a press
it did not take, or a second time for one press. A canvas that listens for the cancel alone SHALL take the press it may cancel, on
both targets.

#### Scenario: A shell cancels a canvas press

- **WHEN** a press goes down on a canvas, a shell cancels it, and the pointer then lifts
- **THEN** the canvas hears the down, then one cancel, and no up

#### Scenario: The browser cancels a canvas press

- **WHEN** a press goes down on a canvas on the web and the browser fires `pointercancel`
- **THEN** the canvas hears the down, then one cancel

#### Scenario: A press that ends with its up

- **WHEN** a press goes down on a canvas and lifts, and a shell cancel comes after it
- **THEN** the canvas hears the down and the up, and no cancel

#### Scenario: A canvas loses its capture before the up

- **WHEN** a press goes down on a canvas on the web, its capture is lost before any up, and the pointer then lifts
- **THEN** the canvas hears the down, then one cancel, and no up

#### Scenario: A canvas's element leaves the page during a press

- **WHEN** a press goes down on a canvas on the web and its element leaves the page, so the document loses the capture
- **THEN** the canvas hears the down, then one cancel

#### Scenario: The capture goes after the up

- **WHEN** a press goes down on a canvas on the web and lifts, and the browser then fires `lostpointercapture`
- **THEN** the canvas hears the down and the up, and no cancel

#### Scenario: The browser cancels a press whose capture the canvas lost

- **WHEN** a canvas on the web loses its press's capture to another element, which releases it, and the browser then
  cancels the press with the pointer over the canvas
- **THEN** the canvas hears the down, then one cancel

#### Scenario: The same pointer goes down again during a press

- **WHEN** a press of a pointer is followed on a canvas on the web and the same pointer goes down on another canvas
  before any up
- **THEN** the first canvas hears its cancel, and the second hears its own press
