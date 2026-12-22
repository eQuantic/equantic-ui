# Proposal

Closes #2655 and #2701, two Bugs under #2498.

## Why

`IShape.Of(2)`, a static method an app's interface declares, was written `IShape.of(2)` in a module that imported no
`IShape`, and no module held it. The page threw where the call ran, and the build said nothing. An interface erases, and
its statics went with it.

Measured on main at `97b2f4258`, each read alone in a class of its own: a static method, a field, a property, an event,
a method group and a write all threw, by the interface's name, its namespace, an alias and `using static`, for a plain
interface and a generic one. Only a constant read by the interface's name worked, since its value is written; read bare
under `using static` it threw too. A default member that uses a static of its interface was the one case refused
(EQ1008).

The same measurement found #2701. A delegate held in a static, `Twice(n)` over `static Func<int, int> Twice`, called by
its bare name from an instance method, was written `this.twice(n)`. The static is on the class, so the call threw, in a
class, a record, a struct, a derived class and under `using static`. A static event had the same defect: read, raised
or subscribed to by its bare name in an instance method, it lived on that instance, so `Bell.Rang += h` heard nothing
of what `new Bell().Ring(3)` raised.

## What Changes

- **An interface that declares statics is a module that holds them**, as a static class is. The interface itself still
  erases: the module holds the static methods, fields, properties and events, and nothing of its instance members.
- **A static is reached on the interface that declares it.** `ISquare.Of(2)` for `IShape`'s `Of` is `IShape.of(2)`,
  since a derived interface's module does not extend its base's.
- **A generic interface keeps one set of statics per closed type**, as a static generic class does, and one reached
  through a type argument known only at run time is refused with EQ2018.
- **A default member that uses its interface's static runs**, where it was refused. EQ1008 stays for two cases: a
  generic interface's own static, since the default's copy in a class has no closed type in hand, and a static of an
  interface the build writes no module for.
- **A static delegate called by its bare name** is called on the type that declares it, as its bare read is written, and
  a static event's bare name is read there too.

Refusing every static of an interface was the other way, and #2655 allowed it. It is ordinary C#, a factory on the
contract it builds, and refusing it would cost an app a rewrite the browser does not need.

A module that only names the interface, a field or a parameter typed so, imports nothing: its statics are compiled for
the browser where code of the browser's reaches one.

`static abstract` and `static virtual` members are not held: C# reaches them through a type parameter, never through
the interface's name.

An app whose page reaches an interface's static that the browser cannot run, two overloads or a host's type in a body,
gets that error at build time now, where the page threw. An interface only server code reaches is written nowhere and
reported nowhere.

## Impact

- `src/eQuantic.UI.Compiler`: `InterfaceStatics` (new), which members an interface's module holds, and what asks it:
  the parser, the dependency resolver, the emitter, `TypeReceiver`, `ClosedStatics`, `DefaultInterfaceMembers`.
  `InvocationStrategy` for #2701.
- `TypeScriptEmitter.EmitStaticHelperModule` takes a `TypeDeclarationSyntax`, a surface of the tool class.
- `openspec/specs/transpiler-interfaces` and `openspec/specs/transpiler-expressions`.
