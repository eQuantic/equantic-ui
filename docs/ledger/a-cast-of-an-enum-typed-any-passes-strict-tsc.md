- **2026-11-29 · A cast of an enum value typed `any` passes the runtime's strict tsc**: a BCL enum such as
  `DayOfWeek` has no union type in the runtime, so its value is typed `any`, and eqc read its number from an object
  literal indexed by that value, `(({ 'sunday': 0, … })[day] ?? day)`, which the strict `tsc` refused (TS7053): the
  calendar's `(int)day` on #2019's branch did not build, and neither did a hash of such a value. Where the module is
  TypeScript the table is now written as an object any key indexes (`as Record<string, number>`), and the JavaScript
  is the same as before. The calendar reads its week start as `(int)day` again, where #2029 went around the cast with a `switch`. A shape transpiled into the runtime's fixtures, and the calendar, fail the strict `tsc` without the change
  ([#2025](https://github.com/eQuantic/equantic-ui/issues/2025)).
