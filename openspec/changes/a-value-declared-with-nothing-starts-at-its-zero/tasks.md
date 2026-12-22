# Tasks

## 1. A value declared with no value (#2652)

- [ ] 1.1 A local, a `for` variable and an `out` parameter of a mutable struct or of a tuple start as their type's zero. Verify: `AValueDeclaredWithNoValue_IsFilledAMemberAtATime`, in a module too, fails on main's transpiler
- [ ] 1.2 A local of any other type is written as before. Verify: `LocalTypeAnnotationTests`, and the component pins do not move

## 2. A deconstruction's target inside a value (#2653)

- [ ] 2.1 The target is written in its variable as it stands, and its copy is taken there. Verify: `ATargetInsideAValue_IsWrittenWhereItsVariableStands` fails on main's transpiler

- [ ] 2.2 A part of the place that has an effect is evaluated once and its value still copied. Verify: the rows with `cells[^1]`, an index that steps and a field of a call's answer, in `ATargetInsideAValue_IsWrittenWhereItsVariableStands` and in `APartWrittenIntoAMemberOfAValue_ChangesNoOtherNameThatHoldsIt`
- [ ] 2.3 A field named through `base` is this object's. Verify: the row over `Low`, which fails when `super` is handed to the arrow and when the field is read off it

- [ ] 2.4 A `ref` parameter nothing hands back is written in the caller's value. Verify: `AConstructorsRefParameter_IsWrittenIntoTheCallersValue` and `TheReceiverOfAnExtensionOverRef_IsWrittenIntoTheCallersValue` fail when the parameter is given a copy as a method's is, when it is assigned where it is written whole, and when the answer of a call is assigned to it
- [ ] 2.5 `this` is a target and an `out`. Verify: `AStructsOwnValue_IsATarget`, whose module does not load on main

## 3. An empty nullable's default (#408)

- [ ] 3.1 `GetValueOrDefault()` asks the one table. Verify: `AnEmptyNullablesDefault_IsItsTypesZero` fails on main's transpiler
- [ ] 3.2 The other three rows of #408 hold on main. Verify: each is run in a module, both sides

## 4. Proof

- [ ] 4.1 Every test project passes
- [ ] 4.2 The wiki's row of values and its row of nullables say it, in every language
- [ ] 4.3 The ledger entry under `docs/ledger/`, citing #2652, #2653 and #408
