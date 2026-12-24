- **2026-12-22 · A static of an interface runs in the browser**: `IShape.Of(2)`, a factory on the contract it builds,
  was a call of a name no module held, so the page threw and the build said nothing. An interface erases, and its
  statics went with it: only a constant read by the interface's name worked, since its value is written. An interface
  that declares statics is a module that holds them now, as a static class is, a generic one per closed type, and each
  is reached on the interface that declares it, a derived interface's name included. A default member that uses its
  interface's static is written where it was refused (EQ1008), except a generic interface's own, whose closed type the
  copy in the class does not know. The same measurement found a delegate held in a static and called by its bare name
  from an instance method, `Twice(n)`, written `this.twice(n)`: it is called on its type, and a static event
  is read there too, which each instance kept to itself. Writing the derived
  interface's name as the C# does was measured too, and it throws. The review of the change found four more: an operator
  of a generic interface changed statics no closed type reads, a default that read a constant of its generic interface
  read it off the instance and answered nothing, a field a case apart from its property was refused (EQ1007) where a
  class's has a slot of its own, and a static of an interface kept on the server built when a derived interface's name
  reached it. A second review found that a `static abstract` member reached through a type parameter (`T.Zero`, `a + b`)
  built and threw, which is refused now (EQ2018, EQ1008), that an interface declared in a generic type kept one set of
  statics for every closed type of its owner, and that `IResult` beside `IResult<T>` shared a file, so a generic
  interface's module says its arity (`IResult$1`). A third found that a partial static was read from the half with its
  code alone: a `[ServerOnly]` on the half that defines it was missed, and the code reached the browser, and an
  initializer there was lost, in a class and a record too, so the property read 0. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-interfaces`, `openspec/specs/transpiler-expressions`), under
  [#2655](https://github.com/eQuantic/equantic-ui/issues/2655) and
  [#2701](https://github.com/eQuantic/equantic-ui/issues/2701).
