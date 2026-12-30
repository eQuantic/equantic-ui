- **2026-12-27 · A grid on Photon has the shape a browser draws**: an item of a `Grid` that stated no size was as large as its
  content on Photon and as large as its cell in a browser, so a card of the Studio's gallery was 58 wide in a column of 233
  and its picture was not drawn. It is as wide as the columns it spans and as tall as its row now, through a `Pressable` and a
  `Link`, and a grid of a known width shares what its columns leave among the automatic ones
  ([#2829](https://github.com/eQuantic/equantic-ui/issues/2829)). In a grid that centres its items, a table's row among them,
  only what fills is as tall as the row. An item is measured a second time only where its row's height changes it. The dashboard's
  `/cells` and one table hold both targets to the same places. Proposed and archived through OpenSpec (`openspec/specs/layout`).
