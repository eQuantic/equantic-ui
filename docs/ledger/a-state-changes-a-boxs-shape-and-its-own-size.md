- **2026-12-24 · A state changes a box's corners and its own size**: a `StyleDiff` changed neither, so Material 3's
  button could not morph under a press and its switch's handle could not grow. It states `CornerRadius`, `Width` and
  `Height`; a part's look mirrors them (`PartDiff`) and states the size they replace (`PartStyle.Width`, `.Height`).
  The size is the box's rectangle about its centre, with what it holds laid out in it and nothing around it moved, on
  a box that states both its sides as numbers, and every other box is refused. Both glide on `StyleChannels.Size`,
  which now covers the corners, a corner held to half the box's shorter side first. On the web a sized box stands in a
  slot of its resting size; on Photon the control's states reach layout through one type both walks ask.
  `MaterialTheme`'s buttons take the small step of its shape scale while pressed. Proposed through OpenSpec
  (`a-state-changes-a-boxs-shape-and-its-own-size`), under
  [#2569](https://github.com/eQuantic/equantic-ui/issues/2569).
