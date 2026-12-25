## ADDED Requirements

### Requirement: What moves does not depend on how long the window has been open

On Photon the frame's time SHALL keep its precision however long the window has been open: a transition, a presence, a
loop, a scroll that glides and a frame ticker SHALL draw the same values on a window open for days as on one that has
just opened. `FrameTick.TimeMs` SHALL be a `double` of milliseconds, and `FrameTick.DeltaMs` the time since the
subscriber's last frame.

#### Scenario: A window open for 200 hours

- **WHEN** a bar's weight changes from 300 to 800 on a window open for 200 hours, and its frames are drawn 16.667 ms apart
- **THEN** each frame draws the width that the same frame draws on a window that has just opened, within 0.001 dp

#### Scenario: A ticker after 200 hours

- **WHEN** a component subscribed to `IFrameTicker` hears 12 frames 16.667 ms apart on a window open for 200 hours
- **THEN** each `DeltaMs` after the first is 16.667, within 0.001
