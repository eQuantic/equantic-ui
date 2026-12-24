# Tasks

## 1. The outs (#2561)

- [x] 1.1 A record's own `Deconstruct` called by name reads the record's members. Verify: the cases of `DeconstructionConformanceTests` fail on main's transpiler
- [x] 1.2 A call of a method of the SDK's with outs unwraps its twin's answer. Verify: `AMethodOfTheSdkWithOuts_CalledFromAnApp_HandsThemBack` fails on main's transpiler
- [x] 1.3 A group of a record's own `Deconstruct` is EQ2004. Verify: `MethodGroupTests`
- [x] 1.4 An out or a ref into a member of a value changes no other name that holds it. Verify: `APartWrittenIntoAMemberOfAValue_ChangesNoOtherNameThatHoldsIt` and the new cases of `ValueCopyConformanceTests` fail on main's transpiler

## 2. The groups (#2563)

- [x] 2.1 A bare generic group goes where its plain name goes. Verify: the four cases of `MethodGroupConformanceTests` fail on main's transpiler

## 3. Proof

- [x] 3.1 The component pins do not move, and every test project passes
- [x] 3.2 The ledger entry under `docs/ledger/`, citing #2561 and #2563
