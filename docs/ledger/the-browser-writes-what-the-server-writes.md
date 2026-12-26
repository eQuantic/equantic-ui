- **2026-12-24 · The browser writes the markup the server writes, and presses at the keys what it writes as no `button`**: a pressable
  around a field was a `button` once the browser drew it, and in Chromium each space typed in the field pressed the row
  ([#2819](https://github.com/eQuantic/equantic-ui/issues/2819)); it is the `span` the server sends. A `span` that says it is a button
  answered neither Enter nor Space, which a browser turns into a click on a `button` alone, so a row with a link in it took the
  keyboard and could not be opened by it ([#2844](https://github.com/eQuantic/equantic-ui/issues/2844)); one listener presses it as
  the browser presses a `button`, and a drawing's shapes as well. A selected pressable around a checkbox or a switch wrote
  `aria-pressed` on it, which those roles do not have, on both sides ([#2803](https://github.com/eQuantic/equantic-ui/issues/2803)),
  and `aria-expanded` reached a radio and an option. A text with no words held an empty text node in the browser and nothing on the
  server ([#2100](https://github.com/eQuantic/equantic-ui/issues/2100)), which every field with no helper line met, and words an
  element of the escape hatch says itself (`HtmlNode.TextContent`) were written by the server and never drawn by the browser. A label with no
  words was an empty `aria-label` from the server, so an icon with one was an image nobody described; the server lent a pressable to a
  control through a group that says a name of its own; and it lost the words of a text with an empty list of runs. Seven cases of the
  parity fixture hold them, and its list of known divergences is gone. Proposed and archived through OpenSpec
  (`openspec/specs/web-lowering`).
