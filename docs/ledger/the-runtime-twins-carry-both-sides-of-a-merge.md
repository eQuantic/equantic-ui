- **2026-11-30 · The runtime's twins carry both sides of a merge**: #2042 reached main with main's side of five
  generated files that had conflicted when main was merged into it (`UI.ts`, `ChildSlots.ts`, their maps, and
  `node-kinds.generated.ts`), so the browser's vocabulary missed the opacity mask while carrying #2041's parts. The five
  are written again by their writers, never merged by hand, and the pins that compare them with those writers pass on
  main again ([#2053](https://github.com/eQuantic/equantic-ui/issues/2053), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
