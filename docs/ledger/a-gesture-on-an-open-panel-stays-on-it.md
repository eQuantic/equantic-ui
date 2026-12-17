- **2026-12-15 · What an open panel stands over takes nothing that starts on it**: #2323 made a press inside an open
  anchored panel the panel's for the controls a press lands on, and Photon still armed or told the rest under the point:
  a finger on the formula bar's hint panned the grid, a long press or a secondary click on a menu's padding opened the
  page's menu, and a drag on a popover's padding carried the item under it
  ([#2321](https://github.com/eQuantic/equantic-ui/issues/2321)). Measured on main, one case per kind under a filled
  panel and a clear one, 14 of 20 reached the page. The panel's layer now counts every region kind a pointer is asked
  about, and every lookup asks the same question through `Covers`: a canvas, a listener, a detector, a drag surface, a
  scroll, a table, a sortable item, a drop zone, a context target, a tap and a hover of the page take no part where a
  panel stands. On the web the panel's element answers the listener rule over its whole box, which it did before only
  through its own `overflow-y: auto`. Proposed and archived through OpenSpec (`openspec/specs/anchored-panels`).
