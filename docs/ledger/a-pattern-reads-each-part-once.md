- **2026-12-27 · A pattern reads each part once, and a list pattern asks the list it is given**: two shapes of ordinary C#
  answered another value in the browser, with a green build. A list pattern was asked of a JavaScript array alone, so
  `rack is [1, .., 3]` over a class that counts and has an indexer never matched, nor through an `IList<int>`
  ([#3062](https://github.com/eQuantic/equantic-ui/issues/3062)). And a field, an automatic property or an element was read
  again at each test, so an arm after a `when` that wrote it tested what the guard had written, where .NET tests what the
  first arm read ([#3063](https://github.com/eQuantic/equantic-ui/issues/3063)). An operation asks its bound tree now what
  it runs may write, and holds each part where something may (`MatchEffects`, `Effects`), so one that writes nothing is
  written as it was. Measured against .NET on the way: the pattern after a `..` was asked nothing, and `is var (a, b)` gave
  its names nothing (`transpiler-expressions`).
