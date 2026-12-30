# Proposal

Closes #3265, a slice of #1669 (A pen's pressure and tilt reach the app), in the 3D epic. The vocabulary, the web and Windows. Android, iOS and macOS are #3266.

## Why

A pointer event says a pen is a pen, and nothing of how it is pressed or held. Drawing with a line that thickens, sculpting and painting a texture need both, and an app has no other way to read them.

## Prior art

- **Flutter** puts `pressure`, `tilt` and `orientation` on its `PointerEvent`, in radians. A device with no pressure answers 1.0, and one with no tilt answers 0, the same as a pen that stands upright. Its orientation counts from the top.
- **Blazor** hands the browser's pointer event as it is: a pressure that is 0.5 for a mouse, and a lean along two axes in degrees.
- **.NET MAUI**'s pointer gesture says where a pointer is, and an app reaches the platform's own event for the rest.

What this does differently:
- **A reading the device does not give is null**, not a number a pen could have read. Windows says which ones it gives. A mouse and a finger read none, a browser's made-up half pressure included.
- **One lean on every target**: how far from upright and which way, whatever the platform says it in. The angles are clockwise from the right, as a `Canvas`'s are, where Flutter's orientation counts from the top.
- **The twist**, which Flutter has none of.

## What Changes

- `PointerEvent` carries `Stylus`, a `StylusReading`: `Pressure` from 0 to 1, `Tilt`, `Azimuth` and `Twist` in radians, each null where the device does not say it.
- **BREAKING**: the constructor of `PointerEvent` takes it last. An app hears events and builds none, so only a test that builds one changes.
- The rule that turns a lean along two axes into one is written once, in C#. Windows runs it, and the browser runs its transpiled twin.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a pointer event says what a pen reads.

## Impact

- **Code:** `eQuantic.UI.Primitives` (`StylusReading`, `PointerEvent`), `eQuantic.UI.Native.Components` (`PressDown`, `PointerMove` and `PressUp` take it), `eQuantic.UI.Native.Shell.Windows`, and the runtime's listener and gesture arena.
- **Not included:** Android, iOS and macOS (#3266), whose pen reads nothing until then. The points a browser or Windows folds into one move are still one event.
