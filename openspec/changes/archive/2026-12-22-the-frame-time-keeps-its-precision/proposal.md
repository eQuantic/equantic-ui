# Proposal

Closes #2674, a sub-issue of feature #2498.

## Why

The time a Photon shell hands its host is a `float` of milliseconds counted from when the window opened. A `float` holds whole milliseconds only up to 2^24, which is 4 hours and 40 minutes, and its steps double each time the uptime does. For frames 16.667 ms apart the host is handed steps of 16 to 24 ms after 19 hours, and after 75 hours 29 frames of 60 carry the time of the frame before. Every transition, presence, loop, glide and ticker of the app draws from that time, so an app left open moves in jumps.

The shells have the precise time. They narrow it to call the host.

## What Changes

- **The frame's time is a `double` from the shell to the last clock that reads it.** An app left open for days moves as it did when it opened.
- **BREAKING: `FrameTick.TimeMs` is a `double`.** An app that keeps it in a `float` writes `double` there. `FrameTick.DeltaMs` stays a `float`.
- **BREAKING, on the experimental native track:** `PhotonHost.RenderFrame`, `WantsFrame` and `IsFrameDue`, `PhotonRealizer.Realize`, `PhotonFrameTicker.Fire`, `LayoutContext.TimeMs` and the methods of `TransitionClock`, `PresenceClock`, `ScrollClock` and `DragClock` that are handed the time of a frame take or answer a `double`. A caller that passes a `float` compiles as it was.
- Durations, deltas and velocities stay `float`: each is a difference, taken in `double` first.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `motion`: what moves on a window open for days moves as on one that has just opened.

## Impact

- **Photon:** the host, the layout and emit passes, the transition, presence, drag and scroll clocks, the live regions' quiet window, a carried item's hold and lean, and the macOS, iOS, Android and Windows shells.
- **The web:** the runtime's ticker holds the browser's own number and does not change. An app's arithmetic on `FrameTick.TimeMs` is no longer rounded to a single in its page.
- **Public surface:** the members above. **Developer surface:** none.
- **eqc, the SDKs and the templates** do not change.
