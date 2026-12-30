# Proposal

Closes #2697, a Bug under #2069.

## Why

A `ScrollView` that states no height is as tall as its parent on the web and as its content on Photon. Over short content
a border or a press handler around it covers another area on each target, and what follows it in a column stands in
another place. Measured in a frame of 160, over content of 20:

| Where the view is | Web | Photon |
|---|---|---|
| In a column, before a box of 20 | 140 tall | 20 |
| In a row that centres | 160 | 20 |
| As a layer of a stack | 160 | 20 |
| Between `top: 12` and `bottom: 18` of a stack | 130 | 20 |

Over tall content one place is wrong on the web alone: in a share of a row that does not stretch, the view is as tall as
its content, 300 in a room of 160, and scrolls nothing.

## What Changes

One rule on both targets, the one Flutter's `SingleChildScrollView` follows, which takes its child's size within the
constraints it is given: the size its parent decides, where the parent decides one, and otherwise its content's, never past
the room it has.

- **BREAKING, on the web: an item of a line and a layer of a stack are as tall as their content**, up to the line or the
  stack. A column of a header, a view and a footer that counted on the view taking what is left says so with a `Flexible`,
  as it already had to on Photon.
- **On the web a share stops at a row that does not stretch it** while it holds such a view, so the view scrolls.
- **On Photon a view between a top and a bottom of a stack takes the room between them.**

`ListView`, `GridView` and `CustomScrollView` follow, being one such view each: a short list is as tall as its rows, and a
long one stops at its room and builds its window alone. No public surface moves.

## Impact

- `eQuantic.UI.Web` and its twin in the runtime: where a lowered node stands (`Standing`), and the share of a row.
- `eQuantic.UI.Native.Framework`: `MeasureStack`.
- The sample's `/view-heights`, one table of numbers for chromium, firefox and Photon.
- `openspec/specs/scrolling`, `openspec/specs/layout`, the wiki's lists page and Upgrading.
- Follows `docs/PRINCIPLES.md`: one behaviour on every target, and Flutter's answer where one is missing.
