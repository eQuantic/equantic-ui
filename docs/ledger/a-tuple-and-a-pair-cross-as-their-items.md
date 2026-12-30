- **2026-12-27 · A tuple and a pair cross as the array of their items**: a Bug under #2901
  ([#3110](https://github.com/eQuantic/equantic-ui/issues/3110)). A value tuple's items are fields, which
  System.Text.Json leaves out, so a tuple crossed as `{}`: a page whose prefetch filled one drew it empty in the
  browser, and a Server Action that answered one gave the page nothing. A `KeyValuePair` crossed as an object, where the
  browser holds an array. Both cross as the array of their items now, both ways, each item as a value of its own type,
  and a pair is rebuilt as the one a dictionary yields. A Server Action may take one, and what it holds is validated as
  what a list holds (`Item1.Name`). Found by the review of #3027, whose diagnostic says to answer a tuple
  (`hydration-contract`, `server-actions`, `server-action-validation`).
