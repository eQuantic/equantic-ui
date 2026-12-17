# Tasks

## 1. The rule

- [x] 1.1 A predicate on a field symbol says its read runs nothing (static, read-only, not a constant, no static constructor on its containing type), and `BoundArguments.PassedAsWritten` passes such an argument where it is written. Verify: `AStaticReadonlyReadKeepsItsPlaceTests` fails on main on the temporary, with the wrong fix (every `static readonly` read free) on the case with a static constructor, and passes with the fix.
- [x] 1.2 A type read from an assembly is asked through its `beforefieldinit` flag, and only an implicit conversion is walked through. Verify: `AStaticReadonlyReadKeepsItsPlaceTests` compiles a small library to an image and, before the fix, fails on the case with a declared static constructor, an unboxing and a checked narrowing; the conformance case of a checked narrowing throws before the argument written after it runs, as .NET does, and fails without the fix. The conformance harness holds one assembly, so a case against a second one is the Compiler test's, and the twin does not throw on an unboxing of the wrong type, so that one is the Compiler test's too.

## 2. Both sides

- [x] 2.1 `WrittenArgumentOrderConformanceTests` holds a field of a type with no static constructor and one of a type with a static constructor, named out of order beside an argument that runs. Verify: every case answers as .NET does in the emitted JavaScript and TypeScript; the case with the static constructor fails with the wrong fix.

## 3. The pins

- [x] 3.1 The transpiled pins (`EQ_UPDATE_TRANSPILED=1`) were regenerated and none moved: no call the shipped sources write passes a `static readonly` field out of order today, since the spacing steps are still constants. Slice 5 of #2448 is the first to meet the rule in a pin. The IR migration baseline does not grow. Verify: the Compiler and Conformance suites pass in full.

## 4. The record

- [x] 4.1 A ledger entry citing #2470, and the change archived with `openspec archive`.
