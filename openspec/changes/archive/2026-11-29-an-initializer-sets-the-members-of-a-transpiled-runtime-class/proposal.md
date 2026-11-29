# Proposal

Closes #1993, a Bug under #1587.

## Why

An object initializer an app writes on a class of the vocabulary whose twin the runtime transpiles crossed as a
configuration argument its constructor drops. On #1897's branch, `new FocusScopeNode { TraversalEdgeBehavior = … }`
wrote `new FocusScopeNode({ traversalEdgeBehavior: 'parentScope' })`, and the edge was lost in the browser without a
word. On main, `new BuildOwner(build) { HoldsEveryArm = true }` writes `new BuildOwner(build, false, null,
{ holdsEveryArm: true })` the same way.

An app reaches these classes as metadata, in the vocabulary's namespace, where only `[TwinIsTranspiled]` tells a
transpiled twin from a hand-written one (#592). The runtime transpiles four folders of Primitives (Forms, Elements,
Sorting, Gestures), and only Forms carried the mark: the test that holds the mark read its own copy of the folder list,
which had stayed at Forms, so the three folders that followed transpiled unmarked, and a new one (Focus) would too.

## What Changes

- **One list.** `SharedComponentTranspilationTests.TranspiledPrimitivesFolders` is the list the runtime transpiles out
  of Primitives by, and `TwinIsTranspiledTests` reads it: a folder added to the transpilation without its marks fails.
- **The marks.** Every class, record and struct of Elements, Sorting and Gestures carries `[TwinIsTranspiled]`.
- **Where a base comes from.** A base the runtime transpiles is a sibling of the runtime's own modules only. An app's
  class that extends one (a recognizer over `GestureRecognizer`) imports it from the runtime, as before: the mark says
  how the twin is written, and the module that extends it says where it is imported from.

Nothing an app writes moves. An app's initializer on such a class reaches its members. The vocabulary's attributes are
no public surface; no other surface moves. The focus branch's `FocusNode` and `FocusScopeNode` need the mark, which
the guard now asks for when that branch takes main.

## Impact

- `src/eQuantic.UI.Primitives`: the mark on 19 types of Elements, Sorting and Gestures.
- `src/eQuantic.UI.Compiler`: `TypeScriptEmitter`'s base rule (`BaseComesThroughTheRuntime`).
- `tests/eQuantic.UI.Web.Tests`: `TwinIsTranspiledTests` and `SharedComponentTranspilationTests` read one list.
- `tests/eQuantic.UI.Compiler.Tests/ReferencedProjects/AnInitializerOnATranspiledRuntimeClassTests`.
- `openspec/specs/transpiler-classes`: "A transpiled vocabulary type is built as an app's type is".
