- **2026-12-24 · A layer that opens with a motion takes the focus**: a Bug
  ([#2913](https://github.com/eQuantic/equantic-ui/issues/2913)). On the web, an `Overlay` with a `motion` opened with the
  focus still behind it, and what the person typed was lost. Its transition held `visibility` in both directions, so the
  layer was still hidden in the frame its field and its first control were asked for the focus in, and the browser refused
  both without a word. `visibility` is in the transition on the way out alone now, for an anchored panel too, whose closed
  panel is also inert, so an `autofocus` in it asks each time it opens. A modal layer takes the focus in a tab that draws
  no frame as well. A panel with a role has one id in the server's page and in the browser's, which named it differently,
  and what is named by its place, a table's cells included, is told from the same place of another bridge of the page. The
  dashboard's `/focus/layers` runs on both targets, and the browser spec holds it in Chromium and in Firefox. Proposed and archived through OpenSpec (`openspec/specs/modal-focus`, `openspec/specs/anchored-panels`).
