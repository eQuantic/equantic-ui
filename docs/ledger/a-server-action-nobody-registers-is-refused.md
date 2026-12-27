- **2026-12-27 · A Server Action nobody registers is refused**: a Bug under #2901
  ([#2817](https://github.com/eQuantic/equantic-ui/issues/2817)). C# takes `[ServerAction]` on any method, and the server
  registers a component's public instance method alone. The build said nothing of the rest: on another type's method the
  body crossed, and on a component's private or static one the page called an action nobody has. EQ2025 refuses it at the
  mark. Measuring the build beside the server's registry found two more where they read one mark apart: an override of a
  marked method, which the server runs since the attribute is inherited, crossed whole, and a `Name` written as a constant
  was taken as its text. eqc and the source generator read the mark in one place now (`ServerActionMark`), and
  `ServerActionMarkConformanceTests` asks the registry itself about each place C# takes the mark (`server-actions`).
