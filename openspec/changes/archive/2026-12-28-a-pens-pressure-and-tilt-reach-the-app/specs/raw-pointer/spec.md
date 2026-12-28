## ADDED Requirements

### Requirement: A pointer event says what a pen reads

A `PointerEvent` SHALL carry `Stylus`, what a pen reads of itself at that event. A listener and a gesture recognizer SHALL read the same one for the same event. It holds:
- `Pressure`, from 0 to 1, as hard as the device tells apart;
- `Tilt`, how far the pen leans from upright, in radians from 0 to π/2;
- `Azimuth`, which way it leans, in radians clockwise from the right, and 0 for a pen that stands upright;
- `Twist`, how far it is turned about itself, in radians clockwise.

Each SHALL be null where the platform says the device does not give it. A browser does not say so, and its 0 SHALL be read as it is. A lean SHALL read the same whether the platform says it as one angle or along two axes, by one rule both targets run.

A pen that does not touch SHALL have a pressure of 0, or null when its device gives none. A mouse and a finger SHALL read nothing, whatever the platform says of them. Neither SHALL a cancel, a scroll, or a secondary click that Photon's shells report whole. A target whose shell does not read its pen SHALL carry an empty reading: Android, iOS and macOS until #3266.

#### Scenario: A stroke pressed harder as it goes

- **WHEN** a pen goes down on a listener at a quarter of its pressure leaning 30 degrees to the right, moves at three quarters leaning 45 degrees toward the person, and lifts
- **THEN** the listener hears a down with a pressure of 0.25, a tilt of π/6 and an azimuth of 0, a move with 0.75, π/4 and π/2, and an up with a pressure of 0

#### Scenario: A pen whose device gives no tilt

- **WHEN** a pen whose device gives its pressure alone presses a listener in a Windows app
- **THEN** the reading holds the pressure, and its `Tilt`, `Azimuth` and `Twist` are null

#### Scenario: A mouse in a browser

- **WHEN** a mouse presses a listener in a browser, which says the press has half a pressure
- **THEN** every part of the reading is null
