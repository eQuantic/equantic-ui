# Proposal

Closes #2321, a Bug under #2069, found by #2320's review (round 2) and extended by #2323's last round.

## Why

#2323 made a press inside an open anchored panel the panel's for the controls a press lands on: a pressable, a field, a
link, a code surface and a sheet. Everything else Photon arms or tells under a point still reached what the panel
stands over. The host armed the canvas, the table, the drag surfaces, the sortable items, the drop zones, the long press
and the scroll's pan before it asked about the panels, and the context request, the gesture detectors, the pointer
listeners, the tap and the hovers never asked. A finger on the formula bar's argument hint panned the grid under it, a
secondary click or a long press on a menu's padding opened the page's menu, and a drag that started on a popover's
padding carried the item under it.

Measured on main, one case per kind through `PhotonHost`: the canvas, the scroll's pan, the sortable item, the long
press, the secondary click and the hover reach the page under a filled panel and a clear one; the listener and the
detector under a clear one. A drag surface and a tap did not reach the page; their cases hold them as well.

## What Changes

- The panel's layer records, beside the cursors, fields, links, code surfaces and sheets it already counted, where the
  frame's hover regions, scrolls, drag surfaces, canvases, tables, context targets, drop regions, listeners and
  detectors, and sortable items stood when it began (`RegionMark`).
- Every lookup of a region under a point asks one question through `Covers`: a region registered before an open panel
  whose box holds the point is under the panel, and takes no part. The listeners' and detectors' hit test asks the
  same, and the tap and the hover of a shape ask the rule #2323 gave the hit regions.
- On the web the panel's element answers the pointer over its whole box (`.eq-anchor-panel` is among what answers the
  listener rule), where it answered only through its own `overflow-y: auto` before. Every other kind already went to the
  element the browser hit, which is the panel.

For a developer: nothing to write. What an open panel stands over takes nothing that starts on it, on both targets.

## Parts reached

- The native track: `PhotonHost.cs`, `PhotonHost.Listeners.cs`, `RegionMark.cs`, `InputSink.cs`.
- The runtime: `dom/pointer-listener.ts`. No public or developer surface moves.
