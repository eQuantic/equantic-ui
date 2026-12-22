- **2026-12-16 · A pressable around one control is that control, and the dashboard is read by axe**: an axe pass over
  every route of the dashboard sample found 178 problems, and two of the SDK's on every page or grid
  ([#2319](https://github.com/eQuantic/equantic-ui/issues/2319)). A `Menu` wraps the icon button it opens from in a
  `Pressable`, and the web made that wrapper a button around the `<button>`, two controls nested on every page, while
  Photon and the web harness read one button with no name. A pressable whose content is one other pressable now lends it
  its name and its state on both producers and on Photon, and on the web a tooltip's description too, and keeps only
  the press, which the inner pressable's click reaches. A link or a drawing's input shape, whose keyboard would not, is
  lent nothing. The corner
  between a table's header bands, a header with nothing in it, is a cell that keeps its place. The pass runs as an e2e
  suite that holds each route to exactly the rules it still fails, each citing the issue that removes it: the rows axe
  does not see through `aria-owns` ([#2431](https://github.com/eQuantic/equantic-ui/issues/2431)), the landmarks the
  vocabulary lacks ([#2436](https://github.com/eQuantic/equantic-ui/issues/2436)), four of the SDK's rules (#2432 to
  #2435) and the sample's own ([#2437](https://github.com/eQuantic/equantic-ui/issues/2437)). Proposed and archived
  through OpenSpec (`openspec/specs/screen-reader-parity`).
