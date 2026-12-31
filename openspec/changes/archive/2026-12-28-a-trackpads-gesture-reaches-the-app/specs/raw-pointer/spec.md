## ADDED Requirements

### Requirement: A listener hears a trackpad's gesture

A `Listener` SHALL report two fingers on a trackpad to `OnPointerPanZoomStart`, `OnPointerPanZoomUpdate` and `OnPointerPanZoomEnd`, each with a `PointerEvent` of kind `Trackpad`, at the cursor's place in the listener's own coordinates. The event's `PanZoom` SHALL say what the gesture did since its start: `Pan`, how far it carried the content in dp, right and down positive, `Scale`, 1 at the start and larger as the fingers part, and `Rotation`, in radians, clockwise. `PanDelta` SHALL be the pan since the previous event. On every other phase `PanZoom` SHALL be `PanZoomReading.None`.

A gesture SHALL be told to the listeners it began on until its end, wherever the cursor is by then. Where the platform does not say when the fingers lift, it SHALL end once nothing came of it for 150 ms. What a flick leaves after the fingers lifted SHALL NOT be told as part of it where the platform tells the two apart.

A trackpad's movement SHALL be told once to each listener: as a pan-zoom to one that has any of the three callbacks, and to `OnPointerScroll`, with the kind `Trackpad`, to one that has none. A pinch and a turn SHALL NOT be told as a scroll. A listener SHALL still take nothing: a scroll view under the fingers scrolls while the listener hears them.

#### Scenario: A swipe over a listener that hears pan-zooms

- **WHEN** two fingers swipe over a listener with `OnPointerPanZoomUpdate` and `OnPointerScroll`, scrolling the content 30 dp toward its end and then 20 dp more
- **THEN** it hears a start, an update whose `Pan` is (0, -30), an update whose `Pan` is (0, -50) and whose `PanDelta` is (0, -20), and an end, and no scroll

#### Scenario: A swipe over a listener that hears scrolls

- **WHEN** two fingers swipe over a listener with `OnPointerScroll` alone
- **THEN** it hears each movement as a scroll of kind `Trackpad`

#### Scenario: A pinch

- **WHEN** two fingers part to twice their distance over a listener that hears pan-zooms
- **THEN** its last update has a `Scale` of 2, and a listener with `OnPointerScroll` alone hears nothing

#### Scenario: A wheel

- **WHEN** a mouse's wheel turns over a listener that hears pan-zooms and scrolls
- **THEN** it hears a scroll of kind `Mouse`, and no pan-zoom

#### Scenario: A gesture that began elsewhere

- **WHEN** a gesture begins beside a listener and the cursor is over the listener before it ends
- **THEN** the listener hears nothing of it

### Requirement: A pinch over a listener that hears it does not zoom the page

On the web, a pinch over a listener that has any of the pan-zoom callbacks SHALL NOT zoom the browser's page. A pinch anywhere else SHALL, and so SHALL a wheel turned with the Control key held, over the listener too. A pinch over a table SHALL zoom the page, and SHALL NOT scroll the table. A page with neither SHALL register no wheel handler that a scroll waits for.

#### Scenario: A pinch over a viewer

- **WHEN** a pinch is made over a listener that hears pan-zooms
- **THEN** the page's zoom does not change, and the listener hears the scale

#### Scenario: The browser's own zoom

- **WHEN** the wheel turns over that listener with the Control key held
- **THEN** the browser zooms the page, and the listener hears no pan-zoom

#### Scenario: A pinch over a table

- **WHEN** a pinch is made over a table in a browser
- **THEN** the page zooms, and the table stays where it was scrolled

### Requirement: A touchpad on Windows scrolls as a touchpad

On a Windows that tells the fingers on the touchpad (Windows 11 24H2 and later), a pinch SHALL NOT scroll what is under it, and the Control key Windows presses to make it SHALL NOT be told as held or pressed. A touchpad's movement SHALL apply as it comes, however fast, where a mouse's wheel glides. On an older Windows a pinch SHALL be heard as what Windows makes of it, a mouse's wheel with the Control key held.

#### Scenario: A pinch over a list

- **WHEN** two fingers pinch over a list on a Windows window
- **THEN** the list does not move, and no key is heard

#### Scenario: A quick swipe

- **WHEN** a quick swipe reports more than a wheel's notch at once
- **THEN** the list is where the swipe took it at the next frame
