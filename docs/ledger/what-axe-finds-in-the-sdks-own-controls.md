- **2026-12-16 · What axe finds in the SDK's own controls**: four rules the dashboard's axe pass held against the SDK's
  own controls are gone, on the web and on Photon. A table's selection column named none of its checkboxes, which draw
  no words beside them: each is now named for what it selects, in the culture's words, and a `Checkbox` takes a `Label`
  as a `Switch` does ([#2432](https://github.com/eQuantic/equantic-ui/issues/2432)). A scroll view holding nothing that
  takes the keyboard could not be reached without a pointer: it is now a Tab stop that scrolls by the keys a focused
  scroller takes ([#2433](https://github.com/eQuantic/equantic-ui/issues/2433)). A fold drawn in a code diff's text was
  a Tab stop inside what a reader is told is not there: what a code surface draws now takes a press and no stop
  ([#2434](https://github.com/eQuantic/equantic-ui/issues/2434)). A word a code diff marks as changed kept its syntax
  colour on its wash, and read at 3.63:1: it is now drawn in the theme's primary text, on a wash weak enough that it
  reads at 4.5:1 in every theme ([#2435](https://github.com/eQuantic/equantic-ui/issues/2435)). Proposed and archived through OpenSpec
  (`openspec/specs/data-table`, `openspec/specs/scrolling`, `openspec/specs/code-diff`).
