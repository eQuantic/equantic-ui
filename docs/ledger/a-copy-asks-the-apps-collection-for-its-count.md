- **2026-12-27 · A copy asks the app's collection for its count, and a base's `ToString` answers its text**: two Bugs under #2901
  ([#3064](https://github.com/eQuantic/equantic-ui/issues/3064),
  [#2985](https://github.com/eQuantic/equantic-ui/issues/2985)). .NET asks an `ICollection<T>` its `Count` before it copies it, and
  in the browser `new List<T>(x)`, `AddRange`, `ToList`, `Count()` and `Any()` copied without asking, so a `Count` of the app's that
  does something never ran. They ask it once now, by the one place the sets and the queues do, and what a class is decides who is
  asked: a `Size` of the app's was taken for a count. `base.ToString()` with no base of the
  app's handed `super` on as a value and the bundle failed: it answers the name of what the object is, as `Object.ToString` does, and a
  record's prints the members of what the object is. A record over one that seals its `ToString` has that text, where the browser
  wrote it one of its own. In an exception, and in a generic type over a class whose text is its name, it fails the build
  with what to write (`runtime-collections`, `transpiler-records`).
