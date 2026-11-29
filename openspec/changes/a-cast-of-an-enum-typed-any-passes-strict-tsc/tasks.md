## 1. The table typed where it is written

- [x] 1.1 `EnumShape.NumberOf` and `EnumShape.Held` write the table as `Record<string, …>` where the module is TypeScript, and `GetHashCodeStrategy` reads the value through `NumberOf`
- [x] 1.2 Check: `EmittedWeekday`, a shape transpiled into the runtime's fixtures, fails the runtime's strict `tsc` with TS7053 on main (the cast and the hash) and passes with 1.1; the runtime's tsc and vitest pass on the regenerated components

## 2. The calendar

- [ ] 2.1 Once #2019 is on main, `Calendar` (and `DatePicker`, where it reads the day the same way) goes back to `(int)day`, and the runtime's strict `tsc` passes

## 3. Documentation

- [x] 3.1 A ledger entry under `docs/ledger/`, citing #2025
