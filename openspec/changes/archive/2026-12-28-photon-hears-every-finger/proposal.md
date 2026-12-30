# Proposal

Closes #3223 (Photon hears every finger, and each one holds its own control), part of #3208, in the 3D epic.

## Why

Photon's host followed one pointer, and each shell handed it the first finger and dropped the rest. A game held with two thumbs, a piano, or two people at one screen cannot be built on it, and neither can two fingers that scale a picture (#1663). The gesture arena and the web already tell pointers apart by their ids.

## Prior art

- **Flutter** keeps what each pointer hit in a map by its id, from its down to its up, and gives every recognizer the ids it accepts. A button's tap follows one primary pointer. A scroll view follows the last finger that landed and goes back to the one before (`MultitouchDragStrategy.latestPointer`), except on iOS and macOS, where it follows the average of all of them.
- **Blazor** hands the browser's event with its `PointerId` and says which one is primary, and the page does the rest.
- **.NET MAUI**'s pointer gesture names no pointer, and an app reaches the platform's own touch event for it.

What this does differently:
- **What only one finger may have says which one has it**, in one list, on every target Photon draws: the first one's for a button, a drag surface, a table and an item being carried, and the last one's for a list and for the caret. In Flutter each widget decides it, by the recognizer it uses.
- **A finger that takes a list from another takes it from where it stands**, and the other goes on from where it is left, so the list never jumps between two hands. iOS's average is left out: one rule on every platform is easier to test and to explain.

## What Changes

- The iOS, Android and Windows shells hand the host every touch with an id of its own, from its down to its up or its cancel.
- The host keeps what each pointer pressed apart. Five buttons held by five fingers are five pressed buttons, and lifting one presses that one.
- On Windows the mouse goes on beside the fingers and the pen, where one of them owned the window until it lifted.
- **BREAKING**: `PhotonHost.Pressed` is the list of the controls held, where it was one, and `PressDown`, `PointerMove`, `PressUp`, `PointerCancel` and `ContextRequest` take the pointer's id last. Only what drives a host itself, a shell or a test, meets it.

## Capabilities

### Modified Capabilities

- `raw-pointer`: Photon's host follows each pointer on its own, and Windows tells it of all of them.

## Impact

- **Code:** `eQuantic.UI.Native.Components` (what a press holds is one object for each pointer, `PointerPress`) and the three shells that have a touch screen.
- **Windows 11 keeps three and more fingers for itself** while "Three- and four-finger touch gestures" is on, as it comes. No app hears them until the person turns it off ([Microsoft's page](https://learn.microsoft.com/en-us/troubleshoot/windows/win32/finger3or4-touch-interaction-no-longer-works)).
- **Not included:** a gesture of two fingers of the SDK's own (#1663), and buttons under several fingers in a browser, which clicks nothing while two touch (#3268).
