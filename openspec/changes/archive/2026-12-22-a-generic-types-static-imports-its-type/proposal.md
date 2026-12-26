# Proposal

Closes #2650, a Bug under #2498.

## Why

`return Cache<string>.Hold(5);`, a static method of the app's generic class called from another class, was written
`return Cache.hold(5);` in a module that imported no `Cache`. The page threw `ReferenceError: Cache is not defined`
when the call ran, and the build said nothing. A static field and a property did the same, and so did a generic record
and a generic struct.

Measured on main at `08c624092`, each spelling alone in a class of its own:

- **Threw.** A name with its type arguments, for a class, a record or a struct: a method, a field, a property, a write,
  a method group. Two more shapes had the wrong name as well as no import: `Math<int>` of the app's `Math<T>`, whose
  twin is `Math$`, and a generic type nested in another, named by its short name in its owner's own code or under
  `using static`, whose twin is `Owner$Kept`.
- **Built where it is refused by its bare name.** `Book<int>.Title()` of a `[ServerOnly]` generic class named a class
  nothing writes.
- **Worked.** A constant (its value is written), a name with its namespace, an alias, a type nested in a generic one
  named through it, and a static generic class by any of them.

A component's own module imported the type already, through the scan of the symbols its declaration names. The modules
of classes, records and a static class's functions take their imports from what the conversion writes and from the
shape of each receiver, and that shape knew a plain name alone.

## What Changes

- **A type named where an expression goes is written and imported in one place.** `TypeReceiver` answers how a type is
  written, by its twin's name, and registers its import by the symbol the model binds. A name with its namespace, a
  using alias and a name with its type arguments all ask it, where the first two each held a copy of the rule and the
  third held none.
- **A `[ServerOnly]` generic class is refused** where its name with its type arguments is written (EQ2010), as its bare
  name is.
- **A file compiled alone** binds no type of another file, so there the emitter's collector reads the name's shape, as
  it does for a plain name.

Reading the shape everywhere, by letting the collector take a generic name too, was tried and is wrong: it imports by
the name the C# writes, so `Math<int>` and a nested type named by its short name still throw.

Not changed: `Alias::Name` as a receiver, and `global::Name` of a type in no namespace, stay refused with EQ1001.

Nothing an app writes moves. A module gains an import it was missing. No public or developer surface moves.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen`: `TypeReceiver` (new), `GenericNameStrategy`, `NamespaceRemovalStrategy`,
  `IdentifierStrategy`, `TypeScriptEmitter`.
- `tests/eQuantic.UI.Conformance.Tests/GenericTypeStaticImportConformanceTests`,
  `tests/eQuantic.UI.Compiler.Tests/ReferencedProjects/AGenericTypesStaticImportsItsTypeTests`,
  `tests/eQuantic.UI.Compiler.Tests/ServerOnlyTypeOfTheAppTests`.
- `openspec/specs/transpiler-names` and `openspec/specs/client-boundary`: one requirement of each gains the spelling.
