# Tasks

## 1. A value declared with no value (#2652)

- [x] 1.1 A local, a `for` variable and an `out` parameter of a mutable struct or of a tuple start as their type's zero. Verify: `AValueDeclaredWithNoValue_IsFilledAMemberAtATime`, in a module too, fails on main's transpiler
- [x] 1.2 A local of any other type is written as before. Verify: `LocalTypeAnnotationTests`, and the component pins do not move

## 2. A deconstruction's target inside a value (#2653)

- [x] 2.1 The target is written in its variable as it stands, and its copy is taken there. Verify: `ATargetInsideAValue_IsWrittenWhereItsVariableStands` fails on main's transpiler

- [x] 2.2 A part of the place that has an effect is evaluated once and its value still copied. Verify: the rows with `cells[^1]`, an index that steps and a field of a call's answer, in `ATargetInsideAValue_IsWrittenWhereItsVariableStands` and in `APartWrittenIntoAMemberOfAValue_ChangesNoOtherNameThatHoldsIt`
- [x] 2.3 A field named through `base` is this object's. Verify: the row over `Low`, which fails when `super` is handed to the arrow and when the field is read off it

- [x] 2.4 Every `ref` and `out` parameter is the caller's variable. Verify: `AConstructorsRef_IsTheCallersValue`, `AConstructorsOut_FillsTheCallersVariable` and `AMethodsRef_IsTheCallersVariable` fail when a body is handed the value and hands it back, when the place is read again at each write, when an `out` starts as what the variable held, and when an accessor reads `this` as its own
- [x] 2.5 A method group, a lambda and a delegate built from another, whose parameters are references. Verify: the rows over `Raised`, `Reading` and `new Handed(g)`, and `UntranslatedNameTests` for a method no call translates
- [x] 2.6 The receiver of an extension over `ref`, a block's property and indexer included. Verify: `TheReceiverOfAnExtensionOverRef_IsTheCallersVariable` fails when the call leaves it out, and when a block's static member takes one
- [x] 2.7 `this` is a target, an `out` and a `ref`, and leaves the member as a copy. Verify: `AStructsOwnValue_IsATarget`, whose module does not load on main, `AStructsMethodThatWritesItWhole_ChangesNoOtherName` and the rows over `Self`
- [x] 2.8 A struct a method runs on, `this` by reference and an `in` beside a `ref` of one variable are one variable. Verify: `HeldValueConformanceTests` fails when the reference gives the variable a new value, when it always writes the held object, when `this` is given back once the call returns, and when a generic body reads the object itself
- [x] 2.9 A property the base keeps, what a chain and its body share and what a switch's section declares. Verify: `AMemberOfTheBaseAndALocalOfASwitch_AreReached`, `AChainAndItsBody_HaveOneVariable`, and the rows over `Rooted` and `Ranked`
- [x] 2.10 The TypeScript of all of it passes the strict type check. Verify: the runtime's own `tsc` over the shapes `EmittedReferences` and `EmittedMeter` and over the transpiled engines

- [x] 2.11 An `in` and a `ref readonly` parameter read the caller's variable (#2960). Verify: `InParameterConformanceTests` fails when the parameter takes the value, when an argument that names no variable is read again, when a generic body keeps the variable itself, and when a collection's `Add` is handed the bare element
- [x] 2.12 A delegate held by reference is called, an argument left out before a named one is a reference, and a variable in a `checked` is the variable. Verify: the rows "a delegate it calls", "left out before one that is named" and "a variable in a checked" in `InParameterConformanceTests`
- [x] 2.13 A method that writes a value inside one that is only read runs on a copy, and so does a generic body over what no variable holds. Verify: `AValueInsideWhatIsOnlyRead_IsWrittenOnACopy`, and the rows "generic, what no variable holds" and "a method that writes a value inside it, on a copy"

## 3. An empty nullable's default (#408)

- [x] 3.1 `GetValueOrDefault()` asks the one table. Verify: `AnEmptyNullablesDefault_IsItsTypesZero` fails on main's transpiler
- [x] 3.2 The other three rows of #408 hold on main. Verify: each is run in a module, both sides

## 4. Proof

- [x] 4.1 Every test project passes
- [x] 4.2 The wiki's row of values and its row of nullables say it, in every language
- [x] 4.3 The ledger entry under `docs/ledger/`, citing #2652, #2653 and #408
