- **2026-12-22 · On Photon a child between two anchors stops at the far one, whatever it is**: a Bug under #2498
  ([#2595](https://github.com/eQuantic/equantic-ui/issues/2595)). A child anchored at both edges of an axis of a
  `Stack` was given the room between them only when it read as filling where it is written, which a box does and a
  component that builds one, a scroller, a canvas, a theme, an animated builder and an adaptive node do not: each took
  the whole stack's height from its top anchor and ran past the bottom, 721 tall where a box was 637, and was 0 tall
  in a stack that sizes from its content. The room is now the anchors' to decide, as the web's absolute box is: what
  fills stops at the far anchor, a hugging scroller is capped there, and what hugs or has a size of its own keeps it.
  What the child is comes from what was built, before anything is measured, so it is measured once and a `LayoutBuilder`
  inside a component there is told that room and no other.
  A theme or a direction around a child takes the size the child declares, in a line that stretches too.
  Measured in Chrome beside Photon for a box, a component, a scroller, a canvas and a theme. Proposed and archived
  through OpenSpec (`openspec/specs/layout`).
