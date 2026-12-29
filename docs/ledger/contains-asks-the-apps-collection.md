- **2026-12-29 · An app's collection answers `Contains` itself**: a Bug under #3142
  ([#3315](https://github.com/eQuantic/equantic-ui/issues/3315)). `ICollection<T>.Contains` and LINQ's `Contains` walked a class of the
  app's in the browser and compared its elements, so the `Contains` the class writes was never asked, and a null sequence answered
  `false`. A value that says it is an `ICollection<T>` is asked now, however it is held, LINQ refuses a null source by its name, and a
  null array is the span of nothing C# makes of it. An array and a list the build can see keep `includes`. Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-bcl`).
