- **2026-11-29 · A Photon field whose value fails its validation says so to the platform's reader**: `TextEntry.Invalid`
  reached the web only, as `aria-invalid`, so a screen reader on macOS or Android read an invalid field as if it were
  fine. `SemanticNode` now carries `Invalid`, macOS serves it as `AXInvalid` through the attribute API and Android as the
  node's content-invalid flag. UIKit has no invalid state in its public API, so on iOS VoiceOver hears the message the
  field's live region announces. `eQuantic.UI.Testing`'s `Announcement` reads `aria-invalid`, and the parity suite
  compares the state on both targets ([#1967](https://github.com/eQuantic/equantic-ui/issues/1967)). Proposed and
  archived through OpenSpec (`openspec/specs/screen-reader-parity`).
