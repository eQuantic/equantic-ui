- **2026-12-22 · Seven forms of C# the browser answered otherwise**: running the cases of #2561 and #2652 on main's
  transpiler turned up seven more. `(point.Deconstruct)(out x, out y)` read its receiver off `this`, and
  `("b".Trim)()` was refused ([#2682](https://github.com/eQuantic/equantic-ui/issues/2682)). An out into a local named `_`
  was dropped, and a generic method with an `out` closed the wrapper of its outs and not its record
  ([#2683](https://github.com/eQuantic/equantic-ui/issues/2683)). `base.Total` over an automatic property was undefined
  ([#2684](https://github.com/eQuantic/equantic-ui/issues/2684)). A record struct's own `Deconstruct` read the value its
  variable held before the call's places ran ([#2685](https://github.com/eQuantic/equantic-ui/issues/2685)). A write
  through a `ref` parameter changed every name that held the value, and the copy a write takes came before the value it
  writes ran, so `cell.Value = Keep(cell)` changed what `Keep` stored
  ([#2686](https://github.com/eQuantic/equantic-ui/issues/2686)). A local of one `switch` section threw in another
  ([#2687](https://github.com/eQuantic/equantic-ui/issues/2687)), and a glyph named alone under a `using static` named a
  module nobody writes ([#2688](https://github.com/eQuantic/equantic-ui/issues/2688)). A `ref` parameter is the caller's
  variable now: the first repair, a copy inside the method handed back at the end, was wrong for a lambda that reads the
  variable meanwhile and for an extension over `this ref`, which hands nothing back. The review of the change found the same
  variable shared where a constructor, an extension block, a generic method or the value's own indexer takes it. Those write
  it in place too, and what cannot travel back, a number a constructor or a block assigns, fails the build (EQ2004, EQ2008).
