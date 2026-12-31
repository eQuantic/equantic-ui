- **2026-12-29 · An app's collection answers `Contains` itself**: two Bugs under #3142
  ([#3315](https://github.com/eQuantic/equantic-ui/issues/3315), [#3322](https://github.com/eQuantic/equantic-ui/issues/3322)).
  `ICollection<T>.Contains` and LINQ's `Contains` walked a class of the app's in the browser and compared its elements, so the `Contains`
  the class writes was never asked, and a null sequence answered `false`. A value that says it is an `ICollection<T>` is asked now,
  however it is held, LINQ refuses a null source by its name, and a null array is the span of nothing C# makes of it. An array and a list
  the build can see keep `includes`. A collection asked as a sequence of a base is walked, as .NET walks it, since `ICollection<T>` is of
  one type alone: one whose class can't say what it holds, a sorted set or a generic class, keeps it where C# hands it on so
  (`$eq.sequenceOf`). And a queue, a stack and a linked list, which compared the members of any two objects, are told the element type's own
  equality, so a linked list no longer removes a row for another that holds the same. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
