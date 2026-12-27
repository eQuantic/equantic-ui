- **2026-12-26 · A call hands the argument C# hands**: a Bug under #2901
  ([#3059](https://github.com/eQuantic/equantic-ui/issues/3059)). An argument a call left out was filled by the method
  that ran, with its own default, where C# fills it at the call, with the default of the member the call is bound to: an
  `IStep` answered by a `Go(int by = 2)` ran with 2 where .NET hands the interface's 1, a method with no default ran with
  nothing, and the build said nothing. The issue was filed for an explicit implementation that hands on to a method of
  another default; an implicit one, an override, a delegate, a partial method and a caller-info parameter were the same
  call. Each writes the default now, read from the bound tree, and a call of the method it names is written as it was.
  An array handed from a `params` parameter to a plain one of another interface counts as a hand-off since both are the
  array they are in C# (#1159), so it builds instead of failing with EQ1007. Interface-qualified names (#1154) would end
  the hand-offs altogether, and wait: no client code of our own apps implements an interface explicitly
  (`transpiler-expressions`, `transpiler-interfaces`).
