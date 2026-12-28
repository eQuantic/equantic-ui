## ADDED Requirements

### Requirement: Two fingers scale, turn and carry a node

A `Scalable` SHALL report two or more fingers over its child, on a screen or on a trackpad, as one gesture: `OnStart`, `OnUpdate` for each movement, and `OnEnd`, each with a `ScaleReading` in the node's own coordinates. `Focal` SHALL be the fingers' middle, or the cursor on a trackpad. `Pan` SHALL be how far the gesture carried the content since its start, in dp, `Scale` how many times larger it made it, 1 at the start, and `Rotation` how far it turned it, in radians, clockwise. The recognizer SHALL be written once and run by both targets.

The gesture SHALL begin once two fingers are down and one of them went past `Touch.PressCancelSlop`, and SHALL end when fewer than two are left. A finger that lands or lifts while two remain SHALL change no part of the reading and SHALL neither end the gesture nor begin another.

#### Scenario: Two fingers part

- **WHEN** two fingers 100 dp apart over a `Scalable` move to 200 dp apart, and lift
- **THEN** it hears one start, updates whose last has a `Scale` of 2 less the slop at the start, and one end with the same reading

#### Scenario: A third finger lands

- **WHEN** a third finger lands during a gesture, and lifts
- **THEN** the reading is the same before and after each, and no end is heard

#### Scenario: A turn

- **WHEN** two fingers turn a quarter of the way around their middle, clockwise
- **THEN** the last `Rotation` is a quarter turn less the slop at the start, and the `Scale` is 1

### Requirement: One finger is not the gesture's

A `Scalable` SHALL take nothing from one finger: a press inside it presses, and a scroll view, a `Draggable` or a page around it follows the finger as if the `Scalable` were not there. Two fingers that do not move past the slop SHALL press what each one is on. Two fingers that do SHALL press nothing and scroll nothing. A finger a scroll view already follows SHALL stay the scroll view's.

#### Scenario: One finger over a map in a list

- **WHEN** one finger swipes up over a `Scalable` inside a scroll view
- **THEN** the scroll view scrolls, and the `Scalable` hears nothing

#### Scenario: Two fingers over a map in a list

- **WHEN** two fingers land over the same `Scalable` and move apart
- **THEN** it hears the gesture, and the scroll view stays where it was, on the web and on Photon

#### Scenario: Two taps

- **WHEN** two fingers tap two buttons inside a `Scalable`
- **THEN** both are pressed, and the `Scalable` hears nothing

### Requirement: A trackpad's swipe scrolls before it carries

On a trackpad, a pinch and a turn over a `Scalable` SHALL be its gesture. A swipe SHALL scroll the scroll view the cursor is in where there is one, and the `Scalable` SHALL then hear nothing of that gesture. Where there is none, the swipe SHALL be the `Scalable`'s, as its `Pan`.

#### Scenario: A pinch in a list

- **WHEN** two fingers pinch on a trackpad over a `Scalable` inside a scroll view
- **THEN** the `Scalable` hears the scale, and the scroll view does not move

#### Scenario: A swipe in a list

- **WHEN** two fingers swipe there
- **THEN** the scroll view scrolls, and the `Scalable` hears nothing

#### Scenario: A swipe with no list

- **WHEN** two fingers swipe over a `Scalable` with no scroll view around it
- **THEN** it hears a `Pan` as far as the system scrolls

### Requirement: Two fingers over a scalable do not zoom the page

On the web, two fingers over a `Scalable`, on a screen or a trackpad, SHALL NOT zoom the browser's page, and one finger over it SHALL still scroll the page. A wheel turned with the Control key held SHALL zoom the page over it too.

#### Scenario: A pinch over it on a phone

- **WHEN** two fingers pinch over a `Scalable` in a touch browser
- **THEN** the page's scale stays 1, and the `Scalable` hears the gesture

### Requirement: A node that scales can be zoomed without fingers

A `Scalable` SHALL be a stop of the keyboard's, on which plus zooms in and minus zooms out, and SHALL offer an assistive technology the platform's own zoom actions, named in the person's language where the platform asks for a name. Each step SHALL reach the app as a gesture of its own, `OnStart`, `OnUpdate` and `OnEnd`, about the middle of the node: a scale of 1.25 to zoom in and of 0.8 to zoom out. What it holds SHALL stay reachable, by the keyboard and by a reader.

#### Scenario: Plus on the focused node

- **WHEN** a `Scalable` has the focus and plus is pressed
- **THEN** it hears a start, an update with a `Scale` of 1.25 and a `Focal` at its middle, and an end

#### Scenario: A screen reader's zoom on Windows

- **WHEN** a screen reader calls `ZoomByUnit` with a small increment on its element
- **THEN** the app hears the same three calls

#### Scenario: A button inside it

- **WHEN** a person tabs through a `Scalable` that holds a button
- **THEN** both the `Scalable` and the button take the focus
