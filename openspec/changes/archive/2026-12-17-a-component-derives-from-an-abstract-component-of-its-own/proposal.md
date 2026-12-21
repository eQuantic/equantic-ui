# Proposal

Closes #2246, a Bug under #2069 ("The transpiler's fences hold on every path, part six").

## Why

A component that derives from an abstract component of its own compiled and ran in .NET, and its twin broke twice.
Folding the spreadsheet bars' repeated lifecycle into one `SheetView : StatefulComponent` found it (#2239):

- the derived component's twin wrote `super()` whatever its `: base(controller)` handed, so the base's constructor never
  received the controller;
- the abstract base's twin was written as a concrete class with a `build` that threw, which `tsc` refused beside a
  member the base declared abstract (TS1244) and a subclass's `build` (TS2416).

Measured in a compiler case: `NameBox : SheetView` with `: base(controller)` wrote `super();`, and `SheetView` was
`export class SheetView` with `build(context) { throw new Error('Build method not implemented'); }`.

## What Changes

- eqc hands a component's `super()` the arguments of its `: base(…)`, or of a primary constructor's base clause, as the
  bound tree binds them, each in its parameter's place and evaluated in the order it is written, the constructor's
  parameters in scope.
- An abstract component is written as an abstract class, and a `Build` it does not declare stays abstract, for the
  subclass to implement, where a build that threw stood.
- The spreadsheet's four views, the grid and its bars, share `SheetView`, which holds what each declared itself: the
  controller, the build again at every refresh while mounted, and the adoption of a parent's next configuration. Each
  keeps only `Adopts`, which keeps a configuration of its own kind.

For a developer: a component may derive from an abstract component of its own, with a constructor that takes
arguments and members it leaves abstract, as any C# class may.

## Parts reached

- eqc: `TypeScriptEmitter`'s component branch. `eQuantic.UI.Compiler` is a tool assembly.
- `eQuantic.UI.Spreadsheets`, a contract assembly: `SheetView` is new and public, and `Controller` and `AdoptConfig`
  move from each of the four views to it. An app reads `Controller` as before, so this breaks only a binary built
  against the preview.
- The runtime's twins of the four views, written again, and `SheetView`'s.

## Principles

- PROVING: the compiler's cases fail with main's emitter. The runtime's `tsc` over the four views' twins, written by
  main's emitter, is refused, and passes with this one.
