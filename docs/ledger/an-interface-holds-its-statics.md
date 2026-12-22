- **2026-12-22 · A static of an interface runs in the browser**: `IShape.Of(2)`, a factory on the contract it builds,
  was a call of a name no module held, so the page threw and the build said nothing. An interface erases, and its
  statics went with it: only a constant read by the interface's name worked, since its value is written. An interface
  that declares statics is a module that holds them now, as a static class is, a generic one per closed type, and each
  is reached on the interface that declares it, a derived interface's name included. A default member that uses its
  interface's static is written where it was refused (EQ1008), except a generic interface's own, whose closed type the
  copy in the class does not know. The same measurement found a delegate held in a static and called by its bare name
  from an instance method, `Twice(n)`, written `this.twice(n)`: it is called on its type, and a static event
  is read there too, which each instance kept to itself. Writing the derived
  interface's name as the C# does was measured too, and it throws. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-interfaces`, `openspec/specs/transpiler-expressions`), under
  [#2655](https://github.com/eQuantic/equantic-ui/issues/2655) and
  [#2701](https://github.com/eQuantic/equantic-ui/issues/2701).
