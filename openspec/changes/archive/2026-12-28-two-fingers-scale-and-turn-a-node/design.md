# Design

## Prior art

- **Flutter** has `ScaleGestureRecognizer`, behind `GestureDetector.onScaleStart`, `onScaleUpdate` and `onScaleEnd`, and `InteractiveViewer` over it.
  - It counts one finger as a scale gesture that only pans, so a detector with both a pan and a scale is refused: the scale takes everything.
  - The scale is how far the fingers are from their middle, over how far they were. The turn is the angle of the line between the first two.
  - A finger that lands or lifts ends the gesture and starts another, from a scale of 1. An app has to keep what each one did.
  - A trackpad's gesture enters the arena as a pointer (`addPointerPanZoom`), and each recognizer says whether it wants it.
  - It gives a screen reader nothing: `InteractiveViewer` has no semantics, and an app adds its own.
- **Blazor** has no gesture. A page follows the DOM's pointer events, or a library does.
- **.NET MAUI** has `PinchGestureRecognizer`, which says a scale since the last event and its origin as a fraction of the view, and no turn. It hands the work to each platform's own recognizer, so what wins against a scroll view differs between them.

What this does differently:

- **One finger stays what it was.** A list with a map in it scrolls with one finger over the map, and a button on the map is pressed.
- **A finger that lands or lifts while two remain changes nothing.** The gesture goes on from where it is, with no jump, and the app hears one start and one end.
- **Zoom without fingers comes with the node.** Every platform has a word for it, and an app that forgets it has shut people out.

## Decisions

### Two fingers, once either moves past the slop

Two fingers may also be two taps on two buttons, so the second finger's landing decides nothing. The gesture asks for its pointers once two are down and one of them went past `Touch.PressCancelSlop`, the slop of every other gesture here. A recognizer hears a move before the host's own gestures do, so it takes both fingers before the list under them pans.

### A finger counts from the movement that took it past the slop, whole

A gesture has to leave out the slop, or the content jumps as it starts. The first version did it for all the fingers at once: it counted everything from where they were as the first one went past, the way Flutter does with `DragStartBehavior.start`. A system tells one finger and then the other, so the second was still where it had been one movement before. Two fingers that only carried a plan left it turned by five degrees in Chrome and by eleven on Android. On a slow emulator, which hands a whole gesture as one movement, a plan the fingers made three times larger was 1.5 times larger.

Each finger has a slop of its own instead. What it does within it counts for nothing, and the movement that takes it past counts whole. The start has no jump beyond that one movement, two fingers that go the same way turn nothing, and the same gesture gives the same numbers however many movements the system tells: 3.00, 90 degrees and 50 dp on that emulator, which is what the fingers did.

A list that already pans under the first finger keeps it: that finger's arena is decided, and the second one is alone. The gesture needs two fingers it can have.

In a browser the page's own pan starts at a slop of its own and cannot be taken back, so the runtime holds it off from the moment two fingers are down on a `Scalable` and until the arena decides. With one finger nothing is held.

### What a third finger does

The scale is the mean distance of the fingers from their middle, against what it was. When a finger joins or leaves, the middle and the distance move though nothing was done, so the reading is kept and counted on from the new ones. The gesture ends when fewer than two are left. The turn is the first two fingers', and is counted on in the same way when one of them leaves.

### A trackpad's gesture has an arena

It opens at `PanZoomStart` with the recognizers under the cursor that want it and, after them, what scrolls there.

- A swipe is the scroll view's, by the first movement, as two fingers on a trackpad are how a person scrolls. The scroll view that takes it is one that can scroll along the swipe, at its end too: a list a person has scrolled to the end does not start carrying the map in it.
- A pinch or a turn is the recognizer's, past a twentieth of its size or three degrees. The scroll view then hears nothing more of the gesture.
- With no scroll view along the swipe, it is the recognizer's, and it pans.
- Until one of them has it, nothing scrolls: the little a sideways swipe goes down would move the list from under the fingers.
- A recognizer with nothing to compete with has the gesture as it begins, and hears its first movement.

A `Listener` hears the gesture as it always did: it only listens.

### Where the zoom comes from without fingers

| | How a person asks |
|---|---|
| Keyboard, on the web and on a desktop | plus and minus on the focused node |
| iOS | VoiceOver's zoom, which UIKit offers from iOS 17 for an element with the `SupportsZoom` trait. Before it, a swipe up or down, as on a slider |
| Windows | UI Automation's `TransformPattern2`, whose `ZoomByUnit` a reader calls. The node does not know how large the app draws, so it answers that its level is unknown, and offers no `Zoom` to a level |
| Android, macOS | an action with a name in the person's language, "Zoom in" and "Zoom out" |
| A screen reader in a browser | the same two keys: ARIA has no action for it |

A step makes it a quarter larger, or as much smaller, about the middle of the node. It reaches the app as a start, an update and an end, so one piece of code answers fingers and keys.

### A node, and not a component

What it adds beside a `RawGestureDetector` is what no composition here can say: a stop of the keyboard that is no button and no slider, and the zoom actions. So it is a node around a `RawGestureDetector` of its own, which both realizers already run, and what they learn is the stop and the zoom.

### The app gets the transform, and keeps it

A reading says where the content's own point is, how much larger it is and how far it turned. To draw it, each app would write the same rotation about a point, and get it wrong around a box that is already turned. `ScaleReading.ApplyTo(transform, box)` answers the `Transform2D` a `BoxStyle` takes. The state stays the app's, who may hold the scale within limits first (`reading with { Scale = … }`) and the content still stays under the fingers.

## Risks

- No device runs here: iOS and macOS are compiled, and Android runs on an emulator, whose fingers a script moves.
- A browser's assistive technology may take plus and minus for itself while it reads. The page's own buttons remain the answer there, and the wiki says so.
