# Tasks

## 1. A value declared with no value (#2652)

- [ ] 1.1 A local, a `for` variable and an `out` parameter of a mutable struct or of a tuple start as their type's zero. Verify: `AValueDeclaredWithNoValue_IsFilledAMemberAtATime`, in a module too, fails on main's transpiler
- [ ] 1.2 A local of any other type is written as before. Verify: `LocalTypeAnnotationTests`, and the component pins do not move

## 2. A deconstruction's target inside a value (#2653)

- [ ] 2.1 The target is written in its variable as it stands, and its copy is taken there. Verify: `ATargetInsideAValue_IsWrittenWhereItsVariableStands` fails on main's transpiler

- [ ] 2.2 A part of the place that has an effect is evaluated once and its value still copied. Verify: the rows with `cells[^1]`, an index that steps and a field of a call's answer, in `ATargetInsideAValue_IsWrittenWhereItsVariableStands` and in `APartWrittenIntoAMemberOfAValue_ChangesNoOtherNameThatHoldsIt`
- [ ] 2.3 A field named through `base` is this object's. Verify: the row over `Low`, which fails when `super` is handed to the arrow and when the field is read off it

- [ ] 2.4 A constructor's `ref` and `out` are the caller's variable. Verify: `AConstructorsRef_IsTheCallersValue` and `AConstructorsOut_FillsTheCallersVariable` fail when the constructor is handed the value, when the place is read again at each write, and when an `out` starts as what the variable held
- [ ] 2.5 A method's `ref` is a variable of its own. Verify: `AMethodsRef_IsAVariableOfItsOwn` fails when it is written in place, when a delegate's is read by name, and when an override hands it back by its own name alone
- [ ] 2.6 The receiver of an extension over `ref` is handed back. Verify: `TheReceiverOfAnExtensionOverRef_IsTheCallersVariable` fails when the call leaves it out, and a block's property that writes it is EQ2008
- [ ] 2.7 `this` is a target, an `out` and a `ref`, and leaves the member as a copy. Verify: `AStructsOwnValue_IsATarget`, whose module does not load on main, and `AStructsMethodThatWritesItWhole_ChangesNoOtherName`
- [ ] 2.8 A property the base keeps, a parameter a chain writes and a local two sections of a switch share. Verify: `AMemberOfTheBaseAndALocalOfASwitch_AreReached`, and the rows over `Rooted` and `Ranked`

## 3. An empty nullable's default (#408)

- [ ] 3.1 `GetValueOrDefault()` asks the one table. Verify: `AnEmptyNullablesDefault_IsItsTypesZero` fails on main's transpiler
- [ ] 3.2 The other three rows of #408 hold on main. Verify: each is run in a module, both sides

## 4. Proof

- [ ] 4.1 Every test project passes
- [ ] 4.2 The wiki's row of values and its row of nullables say it, in every language
- [ ] 4.3 The ledger entry under `docs/ledger/`, citing #2652, #2653 and #408
