## Why

Closes #2025, a sub-issue of #1587.

A cast to a number of an enum value the twin types `any`, a BCL enum's such as `System.DayOfWeek`, which the runtime has no union type for, was written as an object literal indexed by that value: `(({ 'sunday': 0, … })[day] ?? day)`. The literal's type names its keys and nothing else, so the runtime's strict `tsc` refused it (TS7053), and the calendar's `(int)day` on #2019's branch did not build. The hash of such a value read the same table and was refused the same way. An app's own modules are not type-checked, so the runtime's components were where it showed, and #2019 read the day with a `switch` to go around it.

## What Changes

- Where the module is TypeScript, the table an enum's value is read from is written as an object any key indexes: `({ 'sunday': 0, … } as Record<string, number>)[day]`, its values `bigint` for a 64-bit enum, and the reverse table, a number to its member's key, `Record<string, string>`. The cast, the cast back and the hash all go through it.
- Where the module is JavaScript, the table is written as it always was. The JavaScript a TypeScript module becomes is the same as before: an `as` writes no code.
- The calendar's week start goes back to `(int)day`, which #2029 had written as a `switch` over the days to build.

Parts reached: eqc (`EnumShape`, `GetHashCodeStrategy`) and the runtime's transpiled components that read a table (`CodeEditor`, `CodeDiagnostics`, three sites, TypeScript only). Neither the public surface nor the developer surface moves. Nothing breaks.

## Principles

- 9, the structural fix: the table is typed where it is written, once, for every enum, rather than the calendar going around the cast with a `switch`.
- 4, written once, realized per target: the same `(int)day` reaches the browser from a component of the runtime as from an app.
