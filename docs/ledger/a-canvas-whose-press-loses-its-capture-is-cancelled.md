- **2026-12-17 · On the web, a canvas whose press loses its capture hears a cancel**: a Bug under #2498
  ([#2515](https://github.com/eQuantic/equantic-ui/issues/2515)), found in #2514's review. A canvas captures the pointer
  at its press, and a press can lose that capture before its up: to another capture, or to the canvas's element leaving
  the page, when the browser fires `lostpointercapture` at the document. The up then never reached it, and nothing
  listened, so a drag drawn on the canvas stayed open. The web's canvas now follows its press by pointer and ends it at
  its up, its cancel, or its capture lost first, which calls `OnPointerCancel` once, through its own listener or the
  document's. A canvas hears an up or a cancel only for a press it took and has not seen end, as on Photon, so a canvas
  inside a table, whose viewport takes the capture and releases it, hears no second cancel, and a second press of the
  same pointer ends the press still followed. Without the change a capture lost before the up, an element that leaves
  the page and a neighbour's up each fail their spec; the captures lost after an up or a cancel stay no second end.
  Proposed and archived through OpenSpec (`openspec/specs/raw-pointer`).
