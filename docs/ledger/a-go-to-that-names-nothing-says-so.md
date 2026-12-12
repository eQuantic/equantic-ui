- **2026-12-10 · A code surface says it is invalid, and a Go To that names nothing says so**: a sub-issue of the
  spreadsheet's epic #981 ([#1078](https://github.com/eQuantic/equantic-ui/issues/1078)). A `CodeSurface` carries
  `Invalid` and `Description` with a text entry's meaning: on the web its door takes `aria-invalid` and an
  `aria-describedby` to a hidden twin of the description, there from the first paint, on the server's first pass
  and in the runtime alike, and on Photon its code field carries both, which every shell already says (AppKit's
  `AXInvalid` and help, Android's content-invalid flag, UIKit's hint, UI Automation's validity and help text). When
  Enter in the name box names nothing, the box is invalid, described by the page's words for it
  (`SdkStrings.InvalidReference`, in English, Portuguese and Spanish), and shows them in a balloon under itself,
  over the grid: an anchored panel open always, whose polite live region exists before its words, so they are
  announced once on both targets. The text a code surface holds reached both targets with #1333; where the caret
  stands in it on Photon is [#2180](https://github.com/eQuantic/equantic-ui/issues/2180). Proposed and archived
  through OpenSpec (`openspec/specs/screen-reader-parity`, `spreadsheet`).
