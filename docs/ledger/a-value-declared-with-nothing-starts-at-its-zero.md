- **2026-12-22 · A value with no value, and a write that went nowhere**: `Cell c; c.Value = 3;` over a mutable struct
  or a tuple threw in the browser, which wrote the local `null` and copies a value before its first write. It starts
  as its type's zero, and so does an `out` parameter inside its method
  ([#2652](https://github.com/eQuantic/equantic-ui/issues/2652)). A deconstruction that gives a variable a value and
  then writes a member of it, `(cell, cell.Value) = (put.At, 5)`, wrote the value the variable held before, and the
  write was lost. The report had it as a write that reached the source's value, and the run corrected it: that happens
  to a tuple, whose value is not taken ahead of the writes
  ([#2653](https://github.com/eQuantic/equantic-ui/issues/2653)). The first version of the fix copied a constructor's
  `ref` parameter as it copies a method's, which the call takes back, and a constructor hands nothing back. The second
  wrote it into the object the caller's variable held, which every other name of the value held too. The third handed
  a constructor a reference and left a method its copy, and the review found what a copy handed back at the end can
  never answer: one variable by two names, a static the body also reads by its own name, a body that throws after it
  wrote. What was missing each time was the variable. Every `ref` and `out` parameter is a reference to it now, a
  method's, a lambda's, a delegate's and an extension's receiver included, and the object a method handed its answer
  and its outs back in is gone, with four build errors that existed only because of it. The same rows found four more
  that no issue named: a delegate's `ref` under another name, a property read through `base`, a parameter a `:
  this(…)` writes, and a local two sections of a `switch` share. And `GetValueOrDefault()` on an empty date, `Guid`,
  `char` or struct answered null from a table of its own, the last of the four sites of
  [#408](https://github.com/eQuantic/equantic-ui/issues/408): the other three had been mended one by one. An `in`
  parameter came last, written as the value it was handed, so a method that wrote its variable by a `ref` of the same
  call read the old one: it is a reference that only reads
  ([#2960](https://github.com/eQuantic/equantic-ui/issues/2960)). A write to a member through a `ref` changes the caller's
  variable alone, where every name that shared the value saw it, and what a right side stores is no longer the copy
  written next ([#2686](https://github.com/eQuantic/equantic-ui/issues/2686), the order by
  [#3017](https://github.com/eQuantic/equantic-ui/pull/3017)).
