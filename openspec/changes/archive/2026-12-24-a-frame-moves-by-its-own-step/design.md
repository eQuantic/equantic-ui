# Design

## Prior art

- **Flutter.** A `Ticker` started between two frames takes its start time from the first tick it is given, so that frame's elapsed time is zero and a pause before it is never counted (`ticker.dart`). A mouse wheel does not glide there: `pointerScroll` puts the view at its new place at once (`scroll_position_with_single_context.dart`). Dart has one floating type, so it has no seam between a single and a double.
- **.NET MAUI.** `AnimationManager` keeps the time of its last update, and takes it anew when it starts its ticker, so a pause is not counted there either (`AnimationManager.cs`). A pointer's place is a `Point` of doubles on every platform.
- **Blazor.** It has no frame clock, and hands the browser's measures to C# as the doubles its event arguments declare (`MouseEventArgs.cs`).

Here a value typed `float` is a single on Photon, so the browser must hand the same one, or the same component computes two answers.

## Decisions

### 1. A clock at rest remembers no frame

`ScrollClock` forgets its last frame when nothing glides, and the next glide's first frame is its beginning, drawn where the view stands. That is what `TableScroll.Advance` does, so a list and a table answer the same wheel alike. The clock says it is still moving on that frame, since the host asks for the next one from its answer.

Rejected: **capping the elapsed time at one frame's worth**. It needs a number for a frame, which a display of 120 Hz and one of 30 Hz do not share.

### 2. The type rounds, and the model's door names the type

`Point`, `Size`, `Rect` and `MotionVector` round in their constructors. The models' methods in the runtime took `{ x, y }`, and now take the vocabulary's types, so a value written by hand does not compile: naming them refused four more places in the table's press and pan than the search for the seams had found.

Rejected: **rounding in the models**. They are C# written once, and Photon hands them singles already.

### 3. The seams are derived from the interfaces

A callback of a node was the only seam the test derived beside the types the runtime constructs. It now reads each interface of the vocabulary: a method that takes a delegate hands its subscriber what the delegate takes, and a method of an interface the shared C# implements, called by the runtime's own sources, is told what its parameters say. A type counts by the floats inside it, its parts included.

## Risks

- **A glide's first frame does not move.** It is one frame, 16.7 ms at 60 Hz, and it is what a table already did.
