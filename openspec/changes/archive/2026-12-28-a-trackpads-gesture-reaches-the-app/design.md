# Design

## Prior art

- **Flutter** has `PointerPanZoomStart`, `Update` and `End` events, which carry the pan, the scale and the rotation since the start, and a `trackpad` device kind.
  - On macOS it reads the system's phased scroll, magnify and rotate events. The movement a flick leaves after the fingers lift is not part of the gesture.
  - On Windows it lays a DirectManipulation viewport over the window. That gives a pan and a scale, and its rotation is always 0.
  - On the web it sends none of the three. A swipe is a scroll of kind `trackpad`, told from a wheel by the browser's `wheelDelta`, and a pinch is a scale signal of `exp(-deltaY / 200)`. In Firefox every scroll is a mouse's.
- **Blazor** hands the browser's `WheelEventArgs`, and the page tells a pinch by its `CtrlKey`.
- **.NET MAUI**'s `PinchGestureRecognizer` says a scale and its origin, read on Windows from XAML's manipulation events, and no turn. A wheel is an event of its pointer gesture.

What this does differently:

- **The same three events on every target**, the browser included, so a viewer is written once.
- **Windows tells the turn of the hand**, because the fingers are read and not a viewport's transform.
- **A pinch in a browser reads its real scale.** Chromium writes `deltaY = -100 * ln(scale)`, and says `exp(-deltaY / 100)` is the way back. Dividing by 200 answers the square root.
- **Firefox tells a trackpad too**: its wheel answers in lines and its trackpad in pixels, when the unit is read before the distance.

## What Windows says, measured

On Windows 11 26300, with a touchpad Windows makes itself (`CreateSyntheticPointerDevice2`), over a plain window:

| Two fingers | A window that asks for nothing | One registered with `RegisterTouchpadCapableWindow` |
|---|---|---|
| swipe | wheel messages of 5 to 18 | the same, and each finger's place on the touchpad |
| flick | wheel messages of up to 490, and 270 ms of them after the lift | the same, and each finger's place until the lift |
| pinch | the Control key pressed, wheel messages of 120, and the key released | the same, and each finger's place |
| turn | nothing | each finger's place |

- The wheel messages say they come from a mouse in every case (`GetCurrentInputMessageSource`), so the fingers are what tells a touchpad.
- A window that keeps the finger messages from Windows gets no wheel at all.
- One finger is the mouse's pointer, and no finger is told.
- The Control key of a pinch is a key like a person's: `WM_KEYDOWN` reaches the window in front, and `GetKeyState` and `GetAsyncKeyState` both say it is down.

## What a browser says, measured

A browser sends one event, `wheel`, for a wheel, a swipe and a pinch, and never says which. In Chrome 159 on Windows 11, with the same touchpad, at four zooms of the page:

| | `deltaY` at 100% | `wheelDeltaY` at 100% | At 200% |
|---|---|---|---|
| a wheel's notch | 100 | -120 | 50 and -60 |
| a fine wheel | 12.5 | -15 | 6.25 and -7 |
| a swipe | 4 | -4 | 4.5 and -4 |
| a pinch | -7.276, with `ctrlKey` | 120 | -3.638 and 60 |

- **`wheelDelta` over the delta tells a trackpad**, and neither number alone does, because the page's zoom divides both. The ratio is 1 on Windows and Linux, and 3 on a Mac and in Firefox. A wheel's is 1.2, or whatever a Mac's acceleration makes of 120. Flutter asks for 3 alone, so it hears a Windows touchpad as a mouse.
- **A pinch presses no Control key**: `ctrlKey` is on the event, and no `keydown` comes. A person who holds the key has sent one.
- **A pinch's scale is `exp(-deltaY * zoom / 100)`**, and its `wheelDeltaY` of 120 says the zoom. While a page is busy Chromium adds up the pinches that wait, and both numbers add: 120, then 240, 960. The smallest one seen is one pinch's.
- **A flick leaves about 1.3 s of events**, which nothing tells from the fingers'.

Firefox and Safari are read from their sources and documentation, and were not run: Firefox writes how much the whole gesture's scale grew, in hundredths, and on a Mac the logarithm to the base 2 AppKit gives it.

## Decisions

### One reading, accumulated once

`PanZoomReading(Pan, PanDelta, Scale, Rotation)` is what a gesture did since its start, and `Next` answers the next one from a step. It is written in C# and transpiled, so the host and the browser accumulate the same way. `Pan` follows the fingers' content, right and down positive, the opposite of `ScrollDelta`, which points at the content's end: it is the way Flutter reads it, and it keeps the direction the person chose for scrolling. `Rotation` is in radians, clockwise, as a `Canvas`'s angles are.

It is a member of `PointerEvent`, as `Stylus` is, and `PanZoomReading.None` on every other phase: scale 1, and nothing moved or turned.

### Told once to each listener

A listener with any of the three callbacks hears the trackpad as a pan-zoom, and one with none hears it as a scroll of kind `Trackpad`. Telling both would move a viewer twice, and telling only the pan-zoom would silence a trackpad for every app that listens to a scroll today. A pinch and a turn are told only as a pan-zoom: neither is a scroll.

A listener still takes nothing: a scroll view under the fingers scrolls while the listener hears them. What competes for the gesture is #1663's.

### The pan is the system's own scroll

On every target the pan is how far the system says the content scrolls, with the person's speed and direction in it. The fingers' distance on the glass would be about a fifth of it, and would ignore both.

### Where the gesture ends

- **macOS and Windows 11 24H2**: when the fingers lift. What a flick leaves scrolls the lists, and is told to a listener without the callbacks.
- **A browser**, and Windows before 24H2, do not say when fingers lift. There the gesture ends once nothing came of it for 150 ms, a flick's tail included. Safari says it for a pinch and a turn.

### The Control key Windows presses

Nothing in the key itself says whose it is, so the fingers do. One that was down as the gesture began is the person's, and one that goes down during it is Windows's: it is told to no one, and its wheel scrolls nothing. A Windows that tells no fingers has no such answer. Its pinch is the same messages as a mouse's wheel with Control held, and it is heard as that, as every program there hears it.

### The fingers' tremor

Two fingers that swipe never keep their distance. On Windows the scale starts once each finger took 2 mm of the pinch, and the turn once each took 2 mm of the arc, both counted from there, so neither starts with a jump. macOS and the browsers hold this back themselves.

### The page's zoom

A browser zooms the page on a pinch, and only a wheel listener that is not passive can stop it. One on the document would make every scroll of every page wait for the script, so it is put on the listener's own element, and only on one that hears pan-zooms. A wheel turned with the real Control key stays the browser's zoom, which people with low vision use.

A table's viewport has such a listener of its own, to scroll its grid, and took a pinch over it for a scroll: the grid moved and the page did not zoom. It leaves both to the page now. It also asks the same rule what is a wheel's notch, where it guessed from the size of the delta.

## Risks

- `RegisterTouchpadCapableWindow` has no page in Microsoft's documentation, only its declaration in the SDK's header. It is looked up by name when the window opens, and a Windows without it takes the path of the older ones.
- A turn can be told in a browser only by Safari.
- A swipe whose first event is exactly a notch's numbers on Linux, 120 and -120, is heard as a wheel's until the next one.
