- **2026-12-27 · Six forms of C# the browser answered otherwise**: running the cases of other issues on main's transpiler
  turned them up. `(point.Deconstruct)(out x, out y)` read its receiver off `this`, and `("b".Trim)()` was refused
  ([#2682](https://github.com/eQuantic/equantic-ui/issues/2682)). An `out` into a local named `_` was dropped, and what a
  generic method wrote in an `out` did not know its closed type, so a `Box<int>` equalled a `Box<double>`
  ([#2683](https://github.com/eQuantic/equantic-ui/issues/2683)). A record's own `base.Deconstruct` taken as a delegate threw
  when it was made ([#2684](https://github.com/eQuantic/equantic-ui/issues/2684)). A `readonly record struct`'s own
  `Deconstruct` read the value its variable held before the call's places ran
  ([#2685](https://github.com/eQuantic/equantic-ui/issues/2685)). What a `switch` or a `foreach` goes over was read inside the
  scope it opens, so a local with the name of an outer variable hid it, and the page threw
  ([#2687](https://github.com/eQuantic/equantic-ui/issues/2687)). A glyph named alone under a `using static` named a module
  nobody writes ([#2688](https://github.com/eQuantic/equantic-ui/issues/2688)). The parentheses are gone before any strategy is
  asked, in a copy of the tree whose nodes answer for the ones they stand for: the first draft of that copy told an error and a
  breakpoint at the rewritten call's place, and every place is asked of the node as it was written now.
