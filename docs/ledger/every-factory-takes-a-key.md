- **2026-12-20 · Every factory takes a key, and a keyed element the reconciler moves keeps its focus**: no factory took
  a node's key, so an app could keep a node's identity across a rebuild only with `new X(...) { Key = id }`, which the
  authoring rules forbid. Every factory that builds a node, the SDK's and the ones the generator writes for an app's
  components, now takes `string? key = null` as its last tail, before a container's `children`, and sets
  `VisualNode.Key`; the generator and the server-value analysis place it by one rule (`FactorySurface.KeyAt`). Both
  targets already matched a list's children by key, and measuring the web's whole path found that the reconciler
  moved a kept element with `insertBefore`, which drops its focus (Chromium and happy-dom): it now moves it with
  `moveBefore` where the browser has it, and gives the focus back otherwise. A keyed list rotated by a rebuild keeps
  each item's element on both targets and the focus on the web (`keyed-factories.spec.ts`,
  `KeyedPositionTests.AListKeyedThroughItsFactories_KeepsEachItemsElement_WhenItReorders`). A preview break: a
  `children` passed positionally now reaches `key`, which the compiler refuses.
  [#2500](https://github.com/eQuantic/equantic-ui/issues/2500)
