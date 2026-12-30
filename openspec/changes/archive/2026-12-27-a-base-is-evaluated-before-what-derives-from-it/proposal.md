# Proposal

Closes #2915, a Bug under #2901.

## Why

A page that names a base class did not load where the base's own code makes a class that derives from it. `./Shape` imports
`./Circle` for the `new Circle()` in one of its methods, and `./Circle` imports `./Shape` for its `extends`. Entered by
`./Shape`, the browser evaluates `class Circle extends Shape` before there is a `Shape` and throws, and the whole page goes
with it. The build said nothing. A base that makes two such classes failed whichever of the three the page named first.

## What Changes

- **A class is evaluated after the one it extends, whichever module a page names first.** The build finds the modules that
  import each other and hold a class with its base, and writes them so that every way in goes by one file, which names them
  bases first. The developer writes nothing, and nothing is reported: it is C# that compiles and runs.
- **One place decides.** `ModuleFiles` reads the graph of the modules the build wrote. No writer of a module knows the order,
  and the harness of the conformance suite writes its modules through the same service.
- **Only those modules change.** One that stands in no such cycle is the file it was, and so is a cycle with no class and its
  base in it. What the group adds to a page is nothing: modules that import each other are loaded together or not at all.
- **The designer's preview defines a base first too.** It is one script, and it put the same class ahead of its base.

Reaches eqc and the design host. The runtime does not change. No developer surface moves, and an app upgrades by building
again. The tool's own surface gains `ModuleFiles`, `ModuleFile`, `CompilationResult.Base` and `ModuleBundler.ValueImports`.
The rules followed are the product principle (nothing to write, nothing to know) and "prefer the structural fix to the patch"
of `docs/PRINCIPLES.md`.
