- **2026-12-24 · The browser writes the markup the server writes, in four cases it did not**: a pressable around a field was a
  `button` once the browser drew it, and in Chromium each space typed in the field pressed the row
  ([#2819](https://github.com/eQuantic/equantic-ui/issues/2819)); it is the `span` the server sends. A selected pressable around a
  checkbox or a switch wrote `aria-pressed` on it, which those roles do not have, on both sides
  ([#2803](https://github.com/eQuantic/equantic-ui/issues/2803)). A text with no words held an empty text node in the browser and
  nothing on the server ([#2100](https://github.com/eQuantic/equantic-ui/issues/2100)), which every field with no helper line
  met. And a label with no words was an empty `aria-label` from the server, so an icon with one was an image nobody described. Four
  cases of the parity fixture hold them, and its list of known divergences is gone. Proposed and archived through OpenSpec
  (`openspec/specs/web-lowering`).
