# Proposal

Closes #1967, a Bug under #1587.

## Why

On Photon a field marked invalid told assistive technology nothing. `TextEntry.Invalid` reached the web only, as `aria-invalid`, and `SemanticNode` had no invalid state, so no shell could hand one to its platform. A screen reader on macOS or Android read a field whose value fails its validation as if it were fine. The component announces its message when the error appears, but a reader who comes back to the field later heard no state at all.

## What Changes

- **`SemanticNode` carries `Invalid`**, appended like every parameter before it, and the semantics walk sets it from `TextEntry.Invalid`.
- **Each shell hands it to its platform**:
  - macOS: the `AXInvalid` attribute (`kAXInvalidAttribute`, HIServices' `AXWebConstants.h`), which WebKit reports for `aria-invalid`, as "true" or "false". The NSAccessibility protocol has no property for it, so the element serves it through the attribute API and hands every other attribute to the stock implementation, as Chromium's elements do;
  - Android: the node's content-invalid flag;
  - iOS: none. UIKit's public API has no invalid state (read in the iPhoneOS 27.2 SDK's headers), so VoiceOver hears the message the component announces, as it hears no third state of a check;
  - Windows has no accessibility bridge yet (#310). When it does, the state is UIA's `IsDataValidForForm`.
- **`eQuantic.UI.Testing`'s `Announcement` carries `Invalid`**, read from `aria-invalid`, so a test reads it on the web as the parity suite reads it on both targets.

The surface changes in two places: `SemanticNode`'s constructor and `Deconstruct` gain a last parameter, `Invalid`, and `Announcement` gains `Invalid`. A call that compiled before still compiles.

## Impact

- `eQuantic.UI.Primitives`: `SemanticNode`, and `TextEntry.Invalid`'s documentation.
- `eQuantic.UI.Native.Components`: the semantics walk of a text entry.
- The macOS, Android and iOS shells' accessibility bridges.
- `eQuantic.UI.Testing`: `Announcement` and the web's reading.
- `openspec/specs/screen-reader-parity`.
- The wiki's Components page, in five languages, says what each platform hears.
