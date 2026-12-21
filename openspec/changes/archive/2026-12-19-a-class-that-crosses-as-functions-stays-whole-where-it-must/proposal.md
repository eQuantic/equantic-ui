# Proposal

Closes #2243, found by the review of #2242 (#2196, slice 1), under #2069 ("The transpiler's fences hold on every path,
part six").

## Why

A static class that holds no state crosses as functions: one module per method and per constant, named `Owner$member`
camel-cased, beside its nested types, named `Owner$Nested`. Two edges of that were open, and no class in the tree reached
either yet.

- **Two modules in one file.** A nested type `Net` beside a method `net`, which C# tells apart, wrote `Prices$Net.ts` and
  `Prices$net.ts`, one file on the case-insensitive disks of macOS and Windows. Measured through the build an app takes,
  the writer refuses the pair as one file (EQ1005), so a class C# accepts failed the build.
- **A type compared with such a class.** `x.GetType() == typeof(Prices)` named the class's twin, which no module writes
  any longer, so the bundle failed on the import.

## What Changes

- A class two of whose modules would differ only in case stays one class, whose module is its own name and its nested
  types' theirs, and builds. Every other class that qualifies still crosses as functions. The rule reads every member
  the class declares, the private ones too, from the assembly where an app reads the class from one, so the runtime,
  which writes the class from source, and the app answer alike (round 1 of the review).
- A runtime type compared with a class that crosses as functions fails the build with EQ2004, naming the class. No value
  is of a static class, and the browser has no class of it to name.

For a developer: nothing to write. A class with such names builds as one module, and a comparison that can never hold
says so at the build.

## Parts reached

- eqc: `StaticFunctions` decides the first, and `RuntimeTypeEqualityStrategy` refuses the second. `eQuantic.UI.Compiler`
  is a tool assembly, and no public member moves.

## Principles

- An instrument that fails: the comparison is refused at the build, never left to fail at the bundle.
