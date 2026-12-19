# Tasks

## 1. Measured

- [x] 1.1 A component over an abstract component of its own. Verify: `super()` drops `: base(controller)`, and the base is
  a concrete class with a build that throws

## 2. Fixed

- [x] 2.1 The component branch hands `super()` the base clause's arguments as the bound tree binds them
- [x] 2.2 An abstract component is an abstract class, and a `Build` it does not declare stays abstract

## 3. The spreadsheet's views

- [x] 3.1 `SheetView` holds the lifecycle the four views declared, and each keeps its `Adopts`
- [x] 3.2 The twins written again, and the repetition baseline down to what is left

## 4. Proof

- [x] 4.1 `AComponentDerivingFromAnAbstractComponentTests` both ways
- [x] 4.2 The runtime's `tsc` and vitest over the four views' twins, written by main's emitter and by this one
- [x] 4.3 A base's dependency is left out of `super`, a dependency a base clause reads is resolved before it, and a
  `Build` declared abstract again stays abstract. Verify: each fails with its fix undone
- [x] 4.4 The full suites: Compiler, Web, Server, Conformance and the runtime
- [x] 4.5 The runtime's delta, recorded: 4 bytes gzipped for SheetView

## 5. Documentation

- [x] 5.1 The wiki's Components page, in every language, marked Since 0.3.0-preview.2
- [x] 5.2 One ledger entry under `docs/ledger/` citing #2246
