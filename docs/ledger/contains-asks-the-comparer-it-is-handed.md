- **2026-12-29 · `Contains` asks the comparer it is handed**: a Bug under #3142
  ([#3282](https://github.com/eQuantic/equantic-ui/issues/3282)). `Contains` with a comparer sought the value by the element
  type's own equality in the browser, and the build said nothing: `words.Contains("A", StringComparer.OrdinalIgnoreCase)` was
  false over an `"a"`. It walks its source and asks the comparer now, a `StringComparer`'s six, `EqualityComparer<T>.Create` or one
  the app writes, and its static form builds. A test reads every overload of .NET's LINQ that takes a comparer, and fails on one
  that leaves it out (`transpiler-sequences`). A comparer written with a public `Equals(T, T)` builds too: it was refused (EQ1007),
  because its name on the twin was the one a value answers its own equality by, and it holds one of its own now
  (`transpiler-classes`). The default comparer of a base, `EqualityComparer<object>.Default` over a class with an `IEquatable<T>` of its
  own, was taken for the element type's by every operator and constructor, and is refused (EQ2007).
