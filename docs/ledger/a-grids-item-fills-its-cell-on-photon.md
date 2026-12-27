- **2026-12-27 · A grid on Photon has the shape a browser draws**: an item of a `Grid` that stated no size was as large as its
  content on Photon and as large as its cell in a browser, so a card of the Studio's gallery was 58 wide in a column of 233
  and its picture was not drawn. It is as wide as the columns it spans and as tall as its row now, through a `Pressable` and a
  `Link`, and a grid of a known size shares what its tracks leave among its rows and its automatic columns
  ([#2829](https://github.com/eQuantic/equantic-ui/issues/2829)). An item is measured a second time only where its row's height
  changes it. The dashboard's `/cells` and one table hold both targets to the same places. Proposed and archived through
  OpenSpec (`openspec/specs/layout`).
