# Tasks

## 1. The fix

- [x] 1.1 `InterfaceStatics`: which interfaces are written, and which of their members
- [x] 1.2 The parser, the dependency resolver and the emitter write such an interface as a static class's module
- [x] 1.3 `TypeReceiver` names the interface that declares the static, and `ClosedStatics` keeps a generic one's per closed type
- [x] 1.4 A default that uses its interface's static is written, and EQ1008 says which of its two reasons is left
- [x] 1.5 A static delegate called by its bare name is called on the type that declares it (#2701), and a static event's bare name is read there
- [x] 1.6 A module that only names the interface imports nothing, and what the interface inherits is not checked as its own
- [x] 1.7 A partial static is read from both its halves: the mark and the initializer of the one that defines it count

## 2. Proof

- [x] 2.1 Every kind of static by every spelling runs as .NET runs it, for a plain and a generic interface, with and without annotations
- [x] 2.2 A page, a class, a record and a static class's function import the interface's module, the app's and a referenced project's
- [x] 2.3 What the browser cannot hold is refused: two overloads, a server-only static, a type argument known only at run time, a compiled interface's static
- [x] 2.4 The tests fail on main's compiler, and on one that writes a derived interface's name as the C# does and calls a static property's delegate on `this`
- [x] 2.5 The whole suites, and the emission pins

## 3. Documentation

- [x] 3.1 EQ1008 and EQ2018 in `docs/DIAGNOSTICS.md`, and the wiki's pages in every language
- [x] 3.2 The ledger entry, under `docs/ledger/`
