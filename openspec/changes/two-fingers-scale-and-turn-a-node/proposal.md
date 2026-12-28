# Proposal

Closes #1663 (`Scalable`: a node hears two fingers scale, rotate and pan it, from touch and from a trackpad), part of #1660, in the 3D epic #1624.

## Why

A map, a picture, a board and a 3D view are all moved with two fingers. Today an app has to build that itself: follow each finger of a `Listener`, work out the distance and the angle between them, do it again for a trackpad, keep the list around it from scrolling away, and find some way for a person who uses a keyboard or a screen reader.

## What Changes

- **`Scalable`** wraps any child and hears two or more fingers, on a screen or on a trackpad, as one gesture. `OnStart`, `OnUpdate` and `OnEnd` each hear a `ScaleReading`: where the fingers' middle is, how far it carried the content, how many times larger the fingers made it and how far they turned it, all since the gesture began.
- **`ScaleReading.ApplyTo`** answers the transform that keeps the content under the fingers, from the one it had as the gesture began, so an app writes no trigonometry.
- **One finger is never its own.** It presses, scrolls and drags what it always did, inside a `Scalable` and around it. Two fingers on a screen are the `Scalable`'s once they move. On a trackpad, a pinch and a turn are its own, and a swipe is a scroll view's where there is one around it.
- **It can be zoomed without fingers.** It takes the keyboard's focus, where plus and minus zoom in and out, and a screen reader offers a zoom, named by `ZoomActions` where the platform asks for a name. Each step reaches the app as a gesture of its own, through the same three callbacks, so the app writes nothing for it.
- **`ScaleGestureRecognizer`** is the recognizer it uses, for an app that wants it beside others in a `RawGestureDetector`.
- **A recognizer hears a trackpad.** `GestureRecognizer.IsPanZoomAllowed` says whether it wants a trackpad's gesture, which then has an arena as a pointer does. None does by default.
- On the web, two fingers over a `Scalable` do not zoom the browser's page. One finger scrolls it.
- **A defect goes with it:** a component that held a `RawGestureDetector` in the content it hands another was read as handing other content at each build, so a loader given one lost its data. The factories of a detector are told by what they hold now.

## Capabilities

### New Capabilities

- `two-finger-scaling`: what `Scalable` hears, from which device, and what it leaves to what is around it.

### Modified Capabilities

- `gesture-recognizers`: a trackpad's gesture has an arena.

## Impact

- **Public surface:** the contract gains `Scalable`, `ScaleGestureRecognizer`, `ScaleReading`, `ZoomActions`, `GestureRecognizer.IsPanZoomAllowed` and `SemanticNode.Zoom`. Nothing breaks.
- **Code:** the vocabulary, both realizers, the runtime's gesture controller, the Photon host, and the accessibility bridge of each shell. eqc, the SDKs and the templates do not change.
- **Principles followed** (`docs/PRINCIPLES.md`): a capability is a node around any child, the recognizer is written once and transpiled, and what the SDK can derive (the accessible zoom, the page's zoom held back) it derives. None is bent.
- **Not included:** a viewer that keeps the transform itself, as Flutter's `InteractiveViewer` does, and what a gesture leaves once the fingers lift (a fling).
