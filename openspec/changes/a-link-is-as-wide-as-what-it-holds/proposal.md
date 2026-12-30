## Why

Closes #3252, a sub-issue of #3142, found while a table's cells were given their middle (#3108).

A `Link` in a box was as wide as the box on the web, and as wide as what it holds on Photon. In a box 240 wide, a link around a
drawing 60 wide took the pointer over all 240 in Chromium and in Firefox: a press in the empty part followed it, and the hand
showed there. A `Pressable` in the same box is 60 on both targets.

An anchor is a block, and a block is as wide as whatever holds it. A button is not, which is why a pressable never had this.

## What Changes

- On the web, a link says how wide it is: as wide as what it holds, and never wider than its room, so a line longer than the room
  still ends in its ellipsis.
- What gives its items a width gives it to a link: a column that stretches, a row's share, a grid, a table's cell and a scroller its
  content fills, also through a component, an adaptive node, a theme or a wrapper between the two. A link says no width there.
- What fills a link still fills it, and a component that builds one that fills does too.
- A box whose least height a link shares needs no exception for it any more (`KeepItsOwnSize`).

Both producers, `eQuantic.UI.Web` and the runtime. Photon does not change. No public member changes. An app that counted on a link
around a short text being as wide as the box says so on what the link holds: `Width = SizeValue.Fill`.
