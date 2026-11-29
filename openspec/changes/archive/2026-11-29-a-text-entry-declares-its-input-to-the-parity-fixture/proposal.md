# Proposal

Closes #1985, a Bug under #1587.

## Why

The web realizer's C# lowering of a `TextEntry` declared no `input` handler, while its TypeScript twin installs one. The component parity fixture is generated from the C# tree, and its vitest replay left `input` out of an entry's events as a handler only the client attaches. So a twin that stopped wiring `input`, or wired it to the wrong element, still passed the fixture: the hole the grid's `keydown` had before #12. The comment that said so called the gap "Filed", and no issue existed.

## What Changes

- **The server declares the entry's `input`** with nothing to run, the way it declares every event only the browser dispatches (`ClientDispatches`), on an entry that takes text: not disabled, with a change callback, which is when the twin binds it.
- **The parity spec no longer filters `input`** out of an entry's events, so the fixture compares it.
- **The fixture holds a field that takes text**, `text-input-typed`: the cases before it had no change callback, so neither side had anything to wire.

The served HTML does not change: the server writes no handlers into the markup.

## Impact

- `eQuantic.UI.Web`: the lowering of a text entry.
- `eQuantic.UI.Runtime`: the component parity spec and fixture (tests only; the served runtime does not change).
- `eQuantic.UI.Testing`: a comment of `ComponentTester.EnterText`.
- `openspec/specs/element-tree`.
