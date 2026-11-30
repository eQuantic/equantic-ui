- **2026-11-30 · The browser's vocabulary carries the custom layouts**: #2046 reached main with main's side of five
  generated files that had conflicted when main was merged into it (`UI.ts`, `ChildSlots.ts`, their maps, and
  `node-kinds.generated.ts`), so the browser's vocabulary missed `CustomMultiChildLayout`, `CustomSingleChildLayout`
  and `LayoutId` while carrying #2042's opacity mask. The five are written again by their writers over main, and the
  pins that compare them with those writers pass again. The browser's `layerCore`, which decides whether a stack's
  layer takes presses, now sees through `LabelPart`, `DescriptionPart` (#2041) and `LayoutId` as the C# one does,
  which `TheBrowsersLayerCore_SeesThroughEveryTransparentWrapper_AndNothingElse` compares
  ([#2056](https://github.com/eQuantic/equantic-ui/issues/2056), under
  [#191](https://github.com/eQuantic/equantic-ui/issues/191)).
