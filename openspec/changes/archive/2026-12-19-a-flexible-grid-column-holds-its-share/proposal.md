# Proposal

Closes #2554, a Bug under #2498, filed from #2066's end-to-end test.

## Why

On the web, a `Grid` column of `GridTrack.Flex()` widened for an item wider than its share, and the other columns
shrank to pay for it, while Photon held every flexible column to its share. Both web lowerings wrote the track as a bare
`Nfr`, which CSS reads as `minmax(auto, Nfr)`: a column is never narrower than the items in it. Measured in Chromium, a
grid 400 px wide, gap 10, four columns and a 300 px item in the first gave 300/23/23/23 with `1fr` and 93 each with
`minmax(0, 1fr)`, Photon's answer. #2066's `SliverGrid` promises each tile is exactly its layout's extents, and its
end-to-end test asserts it in the browser.

## What Changes

- **A flexible track is `minmax(0, Nfr)` on the web**, in the C# lowering (`LowerGrid`) and its TS twin (`lowerGrid`),
  so its minimum is 0 and an item wider than its share overflows it, as on Photon.
- The auto-fill arm already sets its own minimum (`minmax(min(…, 100%), Nfr)`) and does not change.

## Capabilities

### Modified Capabilities

- `layout`: a flexible grid column holds its share on every target.
