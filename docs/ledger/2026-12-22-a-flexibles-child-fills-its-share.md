- **2026-12-22 · A `Flexible`'s child fills its share on the web too.** The web gave the child of a `Flexible` the
  width of its share and left it as tall as its content, where Photon filled the share on both axes: a pane in a
  column's share ended where its content did, and a list in one grew past it and never scrolled. The web's item is now
  a grid of one cell, and what takes its child's size, a pressable, a link, a group or an anchor, is a cell of its own
  that fills the axes its child fills, so a press in a filled share is a press of the control and none is taken around
  a fixed one. One classifier, `DeclaredSize`, says on both targets which nodes keep a size, and a `Pinned` stays as
  tall as its content whatever holds it. A frame of an `AnimatedBuilder` now knows the page it is on, so a value inside
  another asks for the build a share needs, and a `LayoutBuilder` that a render has measured goes on answering its room
  inside one. The dashboard's `/shares` holds thirty cases to one table, read by a browser and by Photon. The one node
  stays tight, at the owner's decision, with no `Expanded` and no fit to choose
  ([#2590](https://github.com/eQuantic/equantic-ui/issues/2590)).
