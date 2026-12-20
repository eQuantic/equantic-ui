# Proposal

Closes #2500, under #2498 ("part seven"). Found while fixing #2123, which worked around it inside the drag-and-drop zone.

## Why

An app could not give a node a key through the declarative surface. No factory took one, and `VisualNode.Key` is
init-only, so the only way to key a node was `new Positioned(...) { Key = e.Id }`, which the authoring rules forbid.
Without a key, a rebuild that inserts or removes a sibling before an element shifts its index, and the element is
handed to another item: the app loses its focus, its scroll position and the state the element held.

Both targets already match a list's children by key (the DOM reconciler's keyed pass, and the element engine
Photon drives, `NodeElement.UpdateKeyed`), so the gap was the authoring surface alone. Measuring the web's whole path
found one more: the reconciler moved a kept element with `insertBefore`, which drops the focus of what it moves
(measured in Chromium and in happy-dom), so even a keyed list lost the person's focus when its focused item moved.

## What Changes

- **Every factory takes the node's key as its last tail** (`string? key = null`), before a container's trailing
  `children`, and sets `VisualNode.Key` through its initializer: every factory of `UI`, `ChartsUI` and
  `SpreadsheetsUI` that builds a node. `Gap` and `DotBadge` pass it to `Spacer.Fixed` and `Badge.AsDot`, which take it
  too. A table cell keeps the key its constructor gives it when none is handed in.
- **The generator writes the same tail** for an app's own components (`FactorySurface.KeyAt`, one rule for where the
  key sits): after the elected constructor's parameters, before a trailing `children` with a default or a `params`
  array, and none where the constructor takes a `key` of its own. The server-value analysis maps a call's arguments
  by the same rule, and a value handed to `key:` is read whole, as the node's key.
- **The reconciler keeps the focus of an element it moves**: `moveBefore` where the browser has it, and otherwise
  `insertBefore` with the focus given back to the element that held it, without scrolling.

This is a preview break: a factory call that passed a container's `children` positionally now hands that argument to
`key`, which the compiler refuses (a collection is no string), so the call is written with `children:` named, as every
documented one is.

## Parts reached

- Components, Charts, Spreadsheets, Primitives (`Spacer.Fixed`): the factory signatures, declared in this branch's
  public API files.
- Generators: `FactorySurface.KeyAt`, `AppFactorySurfaceGenerator`, `ServerValueAnalysis`.
- Runtime: the factory twins (`UI$*`), `Spacer.fixed`, the reconciler's `moveKept`, `ui-factories.spec.ts`.
