## 1. The table typed where it is written

- [x] 1.1 `EnumShape.NumberOf` and `EnumShape.Held` write the table as `Record<string, …>` where the module is TypeScript, and `GetHashCodeStrategy` reads the value through `NumberOf`
- [x] 1.2 Check: `EmittedWeekday`, a shape transpiled into the runtime's fixtures, fails the runtime's strict `tsc` with TS7053 on main (the cast and the hash) and passes with 1.1; the runtime's tsc and vitest pass on the regenerated components

## 2. The calendar

- [x] 2.1 With #2029 on main, `Calendar`'s week start goes back to `(int)day` (the pickers hand the day to the calendar and read it no other way), and the runtime's strict `tsc` passes; with eqc as on main, `Calendar.ts` fails it with TS7053, the issue's own error

## 3. Documentation

- [x] 3.1 A ledger entry under `docs/ledger/`, citing #2025
