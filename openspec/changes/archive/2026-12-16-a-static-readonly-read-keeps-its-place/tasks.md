# Tasks

## 1. The rule

- [x] 1.1 A predicate on a field symbol says its read runs nothing: static, read-only, not a constant, and a type whose initialization shows nowhere, which is `TypeInitializer.Orders` being false for a type of source and `ConstructionsOnly` over the IL for a type read from an assembly. `BoundArguments.PassedAsWritten` passes such an argument where it is written, asked of the argument the bound tree passes. Verify: `AStaticReadonlyReadKeepsItsPlaceTests` fails on main on the temporary, and on the branch of the first round on the cases below; each is a case of the second round.
- [x] 1.2 A type whose initializer runs at the first read keeps its place: a static constructor, an initializer that is not a constant, a read inside the type's own initializers. Verify: conformance cases of an initializer that logs, in both orders, of one that throws inside a `try`, and of the read inside the type's own initializers, all failing before.
- [x] 1.3 Only the implicit identity, numeric, reference, boxing and nullable conversions are walked through, on the argument the call passes: a user-defined conversion C# inserts at the parameter, for a field and for a constant, a tuple conversion and an explicit one keep the temporary. Verify: conformance cases of `Pay(b: Steps.Small, a: ...)`, `Pay(b: 5, a: ...)` and a checked narrowing, failing before; a Compiler case of an implicit conversion written as a cast, which fails when the walk is deleted.
- [x] 1.4 A type read from an assembly is read for its `beforefieldinit` flag and its IL. Verify: `AStaticReadonlyReadKeepsItsPlaceTests` writes a library to a file and holds a constant, a built value, a declared static constructor, an initializer that calls a method and a constructor that calls a method; and the vocabulary's statics an app passes (`SizeValue.Fill`, `EdgeInsets.Zero`, `Color.Black` and their kind) are held by a theory that fails naming one that stops being built from values. The conformance harness holds one assembly, so the cases against a second one are the Compiler's, and the twin does not throw on an unboxing of the wrong type, so that one is the Compiler's too.

## 2. Both sides

- [x] 2.1 `WrittenArgumentOrderConformanceTests` holds a field of a type with no static constructor and one of a type with a static constructor, named out of order beside an argument that runs. Verify: every case answers as .NET does in the emitted JavaScript and TypeScript; the case with the static constructor fails with the wrong fix.

## 3. The pins

- [x] 3.1 The transpiled pins (`EQ_UPDATE_TRANSPILED=1`) were regenerated and none moved: no call the shipped sources write passes a `static readonly` field out of order today, since the spacing steps are still constants. Slice 5 of #2448 is the first to meet the rule in a pin. The IR migration baseline does not grow. Verify: the Compiler and Conformance suites pass in full.
- [x] 3.2 From the review of the pull request: a reference assembly, a constructed type with a static constructor, a constructor that reads or writes an object that may be null, and a conversion to a nullable tuple each keep the temporary. Verify: the four cases of `AStaticReadonlyReadKeepsItsPlaceTests` that name them fail before the fix.

## 4. The record

- [x] 4.1 A ledger entry citing #2470, and the change archived with `openspec archive`.
