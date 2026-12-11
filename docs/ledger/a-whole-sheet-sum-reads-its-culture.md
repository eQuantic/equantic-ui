- **2026-12-11 · Main green again after #2206.** `SheetSummaryTests`' whole-sheet test wrote `1,5` into 100 000 cells
  in the culture the test host ran in, and since a cell's value is read when it is written (#987), CI's invariant
  culture read it as text; it had passed on a Mac whose culture reads a comma as the decimal point. The cells are
  now written in pt-BR, proved both ways with the host's culture set to the invariant one
  ([#2220](https://github.com/eQuantic/equantic-ui/issues/2220)).
