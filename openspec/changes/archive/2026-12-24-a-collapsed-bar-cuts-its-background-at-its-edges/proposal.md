# Proposal

Closes #2774, a Bug.

## Why

The background of a `FlexibleSpaceBar` moves down inside the bar while the bar goes up, by three quarters of the collapse
under `Parallax` and by all of it under `None`, and nothing cut it at the bar's end. In the browser a bar of 200 points
over a toolbar of 56 drew its background over the 108 points of rows under it, half transparent halfway through the
collapse. Once collapsed the background is transparent, and it still took every press there: the rows just under the
bar answered nothing, in chromium and in firefox. Photon drew it over the rows as well, and gave it the presses there
when the background itself takes them.

## What Changes

- **The background is cut at the bar's edges**, at every offset and under the three modes, on the web and on Photon, as
  Flutter's `FlexibleSpaceBar` cuts its own with a `ClipRect`.
- Nothing else of the bar moves: the background's place and its opacity, the title, the toolbar and the shadow are what
  they were.

## Impact

- `src/eQuantic.UI.Components/SliverAppBar.cs` and its twin in the runtime
- `openspec/specs/scrolling`
- An app with a collapsing bar gets its rows back and writes nothing.
