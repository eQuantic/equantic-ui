# Proposal

Closes #3261, a sub-issue of #307 (Desktop, Track W). On Windows, a finger and a pen reach a Photon app as a finger and a pen.

## Why

The Windows shell read no `WM_POINTER` message, so Windows turned each gesture into the mouse messages an app from before touch would understand. Measured on a real window with a synthetic finger and a synthetic pen:
- a tap's press arrived after the finger had lifted, so nothing was ever drawn pressed;
- a finger held still was a right click at its lift, and the host's own long press never ran;
- a finger hovered, and left its hover behind;
- a pen was a mouse in everything.

A `Listener` read `PointerKind.Mouse` for all of them.

## Prior art

- **Flutter** reads `WM_POINTERDOWN`, `WM_POINTERUPDATE`, `WM_POINTERUP` and `WM_POINTERLEAVE` in its Windows embedder, asks each pointer's type, and tells a touch and a stylus from the mouse's own messages (`flutter_window.cc`). This change does the same.
- **.NET MAUI** runs on WinUI, whose pointer events carry the device's type.
- **Blazor** hears the browser's pointer events, which carry it too.

## What Changes

- The Windows shell reads a finger's and a pen's messages and tells the host which one it is, down as it touches and up as it lifts. The host's rules for each are the ones the phones already use: a finger pans a list and flings it, a finger held still opens the menu while it is down, a finger never hovers and a pen does.
- A pen's barrel button asks for the menu at the lift, as a mouse's right button does.
- A pointer Windows takes away (a palm it rejects, another window taking it) is a cancel.
- One pointer owns the window at a time, as on the phones. A second finger, and the mouse while a finger touches, are heard by nobody. Every finger with its own id is #3223.

A developer writes nothing for it. No public surface moves.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a finger and a pen on Windows are heard as what they are.

## Impact

- **Code:** `eQuantic.UI.Native.Shell.Windows` (`FingerAndPen`, `PhotonWindow`, four messages and one import in `Win32`).
- **Tests:** the drives of a real window share one helper (`DrivenWindow`), and `SyntheticPointer` makes a finger or a pen on a machine that has none.
- **Not included:** pressure and tilt (#1669), and the touch keyboard for a field tapped with a finger, which was not measured.
