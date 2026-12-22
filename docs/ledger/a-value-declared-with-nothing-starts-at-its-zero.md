- **2026-12-22 · A value with no value, and a write that went nowhere**: `Cell c; c.Value = 3;` over a mutable struct or a
  tuple threw in the browser, which wrote the local `null` and copies a value before its first write. It starts as its
  type's zero, and so does an `out` parameter inside its method ([#2652](https://github.com/eQuantic/equantic-ui/issues/2652)).
  A deconstruction that gives a variable a value and then writes a member of it, `(cell, cell.Value) = (put.At, 5)`, wrote
  the value the variable held before, and the write was lost. The report had it as a write that reached the source's
  value, and the run corrected it: that happens to a tuple, whose value is not taken ahead of the writes
  ([#2653](https://github.com/eQuantic/equantic-ui/issues/2653)). The first version of the fix copied a constructor's
  `ref` parameter as it copies a method's, which the call takes back, and a constructor hands nothing back: the review
  found the write lost, and the second reading found the same through a method the constructor hands the parameter on
  to. And `GetValueOrDefault()` on an empty date, `Guid`, `char` or struct answered null from a table of its own, the
  last of the four sites of [#408](https://github.com/eQuantic/equantic-ui/issues/408): the other three had been mended
  one by one.
