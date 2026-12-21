# Tasks

## 1. The outs (#2561)

- [ ] 1.1 A record's own `Deconstruct` called by name reads the record's members. Verify: the cases of `DeconstructionConformanceTests` fail on main's transpiler
- [ ] 1.2 A call of a method of the SDK's with outs unwraps its twin's answer. Verify: `AMethodOfTheSdkWithOuts_CalledFromAnApp_HandsThemBack` fails on main's transpiler
- [ ] 1.3 A group of a record's own `Deconstruct` is EQ2004. Verify: `MethodGroupTests`

## 2. The groups (#2563)

- [ ] 2.1 A bare generic group goes where its plain name goes. Verify: the four cases of `MethodGroupConformanceTests` fail on main's transpiler

## 3. Proof

- [ ] 3.1 The component pins do not move, and every test project passes
- [ ] 3.2 The ledger entry under `docs/ledger/`, citing #2561 and #2563
