- **2026-12-19 · On the web a flexible grid column holds its share, as on Photon**: a Bug under #2498
  ([#2554](https://github.com/eQuantic/equantic-ui/issues/2554)), filed from #2066's end-to-end test. Both web
  lowerings wrote `GridTrack.Flex()` as a bare `Nfr`, which CSS reads as `minmax(auto, Nfr)`, so an item wider than its
  share widened its column and shrank the others, where Photon holds every flexible column to its share. The track is
  now `minmax(0, Nfr)` in `LowerGrid` and its TS twin. `grid-tracks.spec.ts` puts an item as wide as the grid in the
  first of the dashboard's four equal flexible columns, in a browser, as the server wrote the page and hydrated: on
  main the columns went to 1016/34/34/34, and with the fix they hold 245 each. Proposed and archived through OpenSpec
  (`openspec/specs/layout`).
