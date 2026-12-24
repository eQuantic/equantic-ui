- **2026-12-24 · A carried item lands on what a press there would reach**: a drop zone and a sortable list were found under the
  pointer by their boxes alone, so an item let go over a dialog, a bar or a panel fell into the zone behind it, on the web and on
  Photon, and so did a file carried over a Photon window. The holder is found on the path of a press now, as Flutter finds a
  `DragTarget`, by the hit test the listeners already had: what stands over a holder and draws or answers keeps the item from it,
  and what the holder itself holds does not, nor the scrim of an open panel, which an item is carried out of, nor a tooltip, which
  is put away while a pointer carries ([#2834](https://github.com/eQuantic/equantic-ui/issues/2834)). And a zone went on
  being asked past its edge: a place was told from the next by the corner kept inside the zone, which stands still while a pointer
  carries the item on, so a week in one zone that reads the day by `Pointer` was not asked about its last one. The corner is
  compared before it is kept inside, and the app is handed the kept one
  ([#2832](https://github.com/eQuantic/equantic-ui/issues/2832)). In a browser an empty layer of a `Stack` still takes a dropped
  file, as it takes a press ([#2865](https://github.com/eQuantic/equantic-ui/issues/2865)), and words drawn over a zone with
  nothing painted around them cover it on Photon alone ([#2871](https://github.com/eQuantic/equantic-ui/issues/2871)). Proposed
  and archived through OpenSpec (`openspec/specs/drop-zones`, `openspec/specs/sortable-lists`, `openspec/specs/file-picking`).
