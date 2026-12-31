# Proposal

Closes #3099, a Bug under #2901.

## Why

A class of the app's over one of .NET's own was written over an import of a module nobody writes: `class Held : List<int>`
said `import { List } from "./List"`. eqc reported nothing, and the build stopped in the bundler, which named a generated file
and never the C#. `EventArgs` was one of them, so an event could not carry a class of its own, the way .NET writes one. The
rule that refuses a base the browser has nothing of asked whether the class is a package's or marked `[ServerOnly]`, and a
class of .NET's is neither.

## What Changes

- **A base of .NET's is refused where client code names the class that derives from it**, at the line of the C#, as a
  package's is: `EQ2004`, or the code of the API where only a server has one (`MemoryStream` is `EQ2112`). It says to keep a
  value of the base in a member, and `[ServerOnly]` where only the server uses the class.
- **A base that gives its heir nothing is no base in the browser.** `EventArgs` has no member of an instance, no interface and a
  constructor that takes nothing, so `class RowPicked : EventArgs` is a class of the app's own there, and an event carries it.
- **Neither is a list of names.** The first asks whether the runtime has a twin of the class, and the second reads the class.
  A test derives a class from every class of .NET's a class can derive from and holds each to one of the two.

An exception of .NET's stays as it was: its heir extends the runtime's own. Reaches eqc alone. No public surface and no
developer surface moves, and the only builds that change are ones the bundler stopped.
