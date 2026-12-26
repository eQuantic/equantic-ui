# Proposal

Closes #2341, a sub-issue of #2194 (a page downloads only what it uses).

## Why

A page with no table downloads the table's viewport. The core runs a step after each write of the page, and that step
imported by name the module of every node kind that finishes its drawing against the document: a table's window, a canvas
that fills its room, a builder's room, a custom layout, a web frame's channel. The lowering of each of those kinds already
travels with its node (#2205), and its after-write half stayed behind in every page.

## What Changes

- Each of those modules registers what it does after a write when it loads, and the core asks the ones the page loaded.
- What only such a node names leaves the core with it: `CanvasPointer`, which a canvas hands its handlers, and the two bases
  an app's layout delegate extends.

A developer writes nothing, and nothing of their code changes: eqc imports each name from the module that holds it.

## Impact

- The runtime (`shared/surfaces.ts`, new; `settle-after-write.ts`, `dom/renderer.ts`, the six surfaces), and the list of the
  set's modules (`modules.generated.json`), which the twins' test writes.
- No public API and no setting moves.
- `openspec/specs/served-runtime`, `openspec/specs/web-lowering`.
- It follows `docs/PRINCIPLES.md` where it says a page pays for what it uses, and an instrument that fails is preferred to one
  that warns: the test finds a surface by what its module does, not by a list.
