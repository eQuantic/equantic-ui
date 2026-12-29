- **2026-12-27 · A render lowers only what changed**: [#2288](https://github.com/eQuantic/equantic-ui/issues/2288), under
  #2329. A component nothing built in since it was lowered takes the markup it had, and the reconciler passes over it. A
  page's own `SetState` builds its own position. `Memo(value, () => …)` keeps a part of a screen while what it is drawn from
  says the same, and a `Table` told `rowKey` and `rowValue` moves its rows in a sort and draws one in an edit. The code
  editor keeps its rows the same way, so a key draws the line it was typed in. Its colours were cleared and filled again in
  the list a row had been given, which a row that is kept would never have seen: a line coloured again has a list of its own.
  Measured with the benchmark's harness on one GitHub runner, before and after, medians of 180: the edit of a cell went
  from 145 ms to 59, and the sort of a thousand rows from 214 to 191.
