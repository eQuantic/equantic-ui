- **2026-12-20 · Every look a component draws is planned before its code**: feature
  [#2452](https://github.com/eQuantic/equantic-ui/issues/2452) of epic
  [#1035](https://github.com/eQuantic/equantic-ui/issues/1035) gains its plan under `docs/design-systems/`. A component
  keeps its anatomy and behaviour and writes no look: every look is read from its theme slot, part by part and state
  by state, and a design language's recipe is that slot filled from its author's specification. The plan measures the
  start (20 slot records hold 368 members, none a type style, a state or a per-corner shape) and slices the feature into
  fifteen issues, the first a census that draws the catalog under two themes differing in slot values alone
  ([#2578](https://github.com/eQuantic/equantic-ui/issues/2578)).
